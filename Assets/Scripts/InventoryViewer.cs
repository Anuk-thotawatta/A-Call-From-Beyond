using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

[System.Serializable]
public class InventoryEntry
{
    [Tooltip("Pick exactly ONE item. This is a flags dropdown, so don't tick several.")]
    public ItemId item;
    public string displayName;
    [TextArea] public string description;
    [Tooltip("Drag the PREFAB from the Project window. Scripts and colliders are stripped from the preview copy only.")]
    public GameObject model;
    [Tooltip("Rotate the model so it looks right in the preview.")]
    public Vector3 previewEuler;
}

public class InventoryViewer : MonoBehaviour
{
    public static InventoryViewer Instance { get; private set; }

    [Header("References")]
    public GameObject panel;          // HUD > InventoryViewer > BackDrop
    public RawImage preview;          // BackDrop > Preview (shows the 3D model)
    public TMP_Text title;            // item name
    public TMP_Text description;      // item description
    [Tooltip("Optional. Shows '2/5   A/D - Browse   Drag - Rotate   I - Close'.")]
    public TMP_Text hint;
    [Tooltip("The player's InputManager. Disabled while open so you can't walk or look around.")]
    public Behaviour[] disableWhileOpen;

    [Header("Items")]
    [Tooltip("One entry per item. Order here = order in the inventory.")]
    public InventoryEntry[] entries;

    [Header("Preview")]
    [Tooltip("Create this layer in Project Settings > Tags and Layers.")]
    public string previewLayerName = "InventoryPreview";
    public int textureSize = 1024;
    [Tooltip("Every model is scaled so its longest side is this big.")]
    public float fitSize = 1.2f;
    public float autoSpin = 30f;
    public float dragSpeed = 0.4f;
    public float lightIntensity = 3f;
    [Tooltip("Where the hidden stage lives. Keep it far from the map.")]
    public Vector3 stageOrigin = new Vector3(0f, 3000f, 0f);
    public Color previewBackground = new Color(0f, 0f, 0f, 0f);

    readonly List<InventoryEntry> owned = new List<InventoryEntry>();
    readonly Dictionary<ItemId, GameObject> models = new Dictionary<ItemId, GameObject>();
    int index;
    float lastX;

    GameObject stageRoot;
    Transform pivot;
    Camera cam;
    RenderTexture rt;

    // Own copy of the input asset: stays alive while the player's InputManager is disabled
    PlayerInput playerInput;
    PlayerInput.OnFootActions onFoot;

    public bool IsOpen => panel != null && panel.activeSelf;

    void Awake()
    {
        panel.SetActive(false);

        int layer = LayerMask.NameToLayer(previewLayerName);
        if (layer < 0)
        {
            Debug.LogError($"Layer '{previewLayerName}' doesn't exist. Add it in Project Settings > Tags and Layers.", this);
            enabled = false;
            return;
        }

        playerInput = new PlayerInput();
        onFoot = playerInput.OnFoot;
        onFoot.Inventory.performed += ctx => Toggle();
        onFoot.Interact.performed += ctx => { if (IsOpen) Close(); };
        onFoot.Movement.performed += ctx => Browse(ctx.ReadValue<Vector2>().x);
        onFoot.Movement.canceled += ctx => lastX = 0f;

        BuildStage(layer);
    }

    void OnEnable()
    {
        Instance = this;
        onFoot.Inventory.Enable();
        onFoot.Interact.Enable();
        onFoot.Movement.Enable();
    }

    void OnDisable()
    {
        onFoot.Inventory.Disable();
        onFoot.Interact.Disable();
        onFoot.Movement.Disable();
        if (Instance == this) Instance = null;
    }

    void OnDestroy()
    {
        playerInput?.Dispose();
        if (rt != null) rt.Release();
        if (stageRoot != null) Destroy(stageRoot);
    }

    // ---------- Hidden 3D stage ----------

    void BuildStage(int layer)
    {
        stageRoot = new GameObject("InventoryStage");
        stageRoot.transform.position = stageOrigin;

        pivot = new GameObject("Pivot").transform;
        pivot.SetParent(stageRoot.transform, false);

        // Inactive holder: models are cleaned here before any of their scripts can run Awake
        var holder = new GameObject("InactiveHolder");
        holder.SetActive(false);
        holder.transform.SetParent(stageRoot.transform, false);

        rt = new RenderTexture(textureSize, textureSize, 24) { antiAliasing = 4 };
        preview.texture = rt;

        var camGO = new GameObject("PreviewCamera");
        camGO.transform.SetParent(stageRoot.transform, false);
        camGO.transform.localPosition = new Vector3(0f, 0f, -3f);
        cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = previewBackground;
        cam.cullingMask = 1 << layer;
        cam.fieldOfView = 30f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 10f;
        cam.targetTexture = rt;
        cam.enabled = false;            // only renders while the inventory is open

        AddLight(new Vector3(2f, 2f, -2f), lightIntensity);
        AddLight(new Vector3(-2f, 0.5f, -1.5f), lightIntensity * 0.5f);

        foreach (var e in entries)
            if (e.model != null) models[e.item] = BuildModel(e, holder.transform, layer);
    }

    void AddLight(Vector3 localPos, float intensity)
    {
        var go = new GameObject("PreviewLight");
        go.transform.SetParent(stageRoot.transform, false);
        go.transform.localPosition = localPos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 8f;                   // small range: can't touch the real map
        l.intensity = intensity;
        l.shadows = LightShadows.None;
    }

    GameObject BuildModel(InventoryEntry e, Transform holder, int layer)
    {
        var go = Instantiate(e.model, holder);

        // Strip gameplay parts so the preview copy is just a mesh
        // (e.g. ItemPickup would otherwise hide itself because you already own the item)
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(mb);
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
        foreach (var r in go.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(r);
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;

        go.transform.SetParent(pivot, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.Euler(e.previewEuler);

        // Scale to a common size and centre on the pivot
        var renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);

            float size = Mathf.Max(b.size.x, b.size.y, b.size.z);
            float s = size > 0f ? fitSize / size : 1f;
            go.transform.localScale *= s;

            Vector3 origin = go.transform.position;
            Vector3 newCenter = origin + (b.center - origin) * s;
            go.transform.position += pivot.position - newCenter;
        }

        go.SetActive(false);
        return go;
    }

    // ---------- Open / close / browse ----------

    void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    public void Open()
    {
        if (IsOpen) return;
        if (PauseMenu.IsPaused) return;
        if (DocumentViewer.Instance != null && DocumentViewer.Instance.IsOpen) return;   // one screen at a time

        Rebuild();
        if (owned.Count == 0) return;

        index = 0;
        ShowCurrent();
        panel.SetActive(true);
        cam.enabled = true;
        foreach (var b in disableWhileOpen) if (b != null) b.enabled = false;
    }

    public void Close()
    {
        panel.SetActive(false);
        if (cam != null) cam.enabled = false;
        foreach (var b in disableWhileOpen) if (b != null) b.enabled = true;
    }

    void Rebuild()
    {
        owned.Clear();
        var gs = GameState.Instance;
        if (gs == null) return;
        foreach (var e in entries)
            if (gs.Has(e.item) && !gs.IsDiskPlaced(e.item)) owned.Add(e);
    }

    void Browse(float x)
    {
        // Only react when the key goes down, not on every other key pressed meanwhile
        bool fresh = Mathf.Abs(lastX) <= 0.5f;
        lastX = x;
        if (!IsOpen || owned.Count < 2 || !fresh) return;

        if (x > 0.5f) index = (index + 1) % owned.Count;
        else if (x < -0.5f) index = (index - 1 + owned.Count) % owned.Count;
        else return;
        ShowCurrent();
    }

    void ShowCurrent()
    {
        foreach (var m in models.Values) m.SetActive(false);

        var e = owned[index];
        if (models.TryGetValue(e.item, out GameObject go)) go.SetActive(true);
        pivot.rotation = Quaternion.identity;

        if (title != null) title.text = e.displayName;
        if (description != null) description.text = e.description;
        if (hint != null)
            hint.text = owned.Count > 1
                ? $"{index + 1}/{owned.Count}   A/D - Browse   Drag - Rotate   I - Close"
                : "Drag - Rotate   I - Close";
    }

    void Update()
    {
        if (!IsOpen) return;

        // Esc isn't in your Input Actions asset, so it's read directly
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) { Close(); return; }

        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.isPressed)
        {
            Vector2 d = mouse.delta.ReadValue();
            pivot.Rotate(Vector3.up, -d.x * dragSpeed, Space.World);
            pivot.Rotate(Vector3.right, d.y * dragSpeed, Space.World);
        }
        else
        {
            pivot.Rotate(Vector3.up, autoSpin * Time.deltaTime, Space.World);
        }
    }

    void OnValidate()
    {
        if (entries == null) return;
        foreach (var e in entries)
        {
            int v = (int)e.item;
            if (v == 0 || (v & (v - 1)) != 0)
                Debug.LogWarning($"{name}: inventory entry '{e.displayName}' must have exactly one item selected.", this);
        }
    }
}