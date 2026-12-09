using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class DocumentViewer : MonoBehaviour
{
    public static DocumentViewer Instance { get; private set; }

    [Header("References")]
    public GameObject panel;          // HUD > DocumentViewer > BackDrop
    public Image image;               // BackDrop > Page
    [Tooltip("Optional. Shows '2/10   A/D - Browse   E - Close'.")]
    public TMP_Text hint;
    [Tooltip("The player's InputManager. Disabled while reading so you can't walk or look around.")]
    public Behaviour[] disableWhileOpen;

    [Header("Zoom / Scroll")]
    public float minZoom = 1f;
    public float maxZoom = 4f;
    public float wheelZoomStep = 0.2f;     // 20% per wheel notch
    public float keyZoomSpeed = 1.5f;      // zoom rate per second with + / -
    public float keyScrollSpeed = 900f;    // canvas units per second with W / S

    float zoom = 1f;
    Vector2 pan;

    readonly List<string> collected = new List<string>();
    int index;
    int openedFrame;

    // Own copy of the input asset: stays alive while the player's InputManager is disabled
    PlayerInput playerInput;
    PlayerInput.OnFootActions onFoot;

    public bool IsOpen => panel != null && panel.activeSelf;

    void Awake()
    {
        panel.SetActive(false);

        playerInput = new PlayerInput();
        onFoot = playerInput.OnFoot;
        onFoot.Journal.performed += ctx => Toggle();
        onFoot.Interact.performed += ctx => CloseFromKey();
        onFoot.Movement.performed += ctx => Browse(ctx.ReadValue<Vector2>().x);
    }

    void OnEnable()
    {
        Instance = this;
        onFoot.Journal.Enable();
        onFoot.Interact.Enable();
        onFoot.Movement.Enable();
    }

    void OnDisable()
    {
        onFoot.Journal.Disable();
        onFoot.Interact.Disable();
        onFoot.Movement.Disable();
        if (Instance == this) Instance = null;
    }

    void OnDestroy()
    {
        playerInput?.Dispose();
    }

    void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    void CloseFromKey()
    {
        if (!IsOpen) return;
        if (Time.frameCount == openedFrame) return;   // the E that picked it up must not close it
        Close();
    }

    void Browse(float x)
    {
        if (!IsOpen || collected.Count < 2) return;
        if (x > 0.5f) index = (index + 1) % collected.Count;
        else if (x < -0.5f) index = (index - 1 + collected.Count) % collected.Count;
        else return;
        ShowCurrent();
    }

    // Pass an id to jump to that page (used on pickup), or null for the first one.
    public void Open(string id = null)
    {
        if (PauseMenu.IsPaused) return;
        if (InventoryViewer.Instance != null && InventoryViewer.Instance.IsOpen) return;
        Rebuild();
        if (collected.Count == 0) return;

        index = 0;
        if (id != null)
        {
            int found = collected.IndexOf(id);
            if (found >= 0) index = found;
        }

        ShowCurrent();
        if (!IsOpen)
        {
            panel.SetActive(true);
            foreach (var b in disableWhileOpen) if (b != null) b.enabled = false;
        }
        openedFrame = Time.frameCount;
        ResetView();
    }

    void Rebuild()
    {
        collected.Clear();
        var gs = GameState.Instance;
        if (gs == null) return;
        foreach (var id in DocumentLibrary.Ids)
            if (gs.HasReadDocument(id)) collected.Add(id);
        collected.Sort(string.CompareOrdinal);      // doc_01, doc_02, ... in order
    }

    void ShowCurrent()
    {
        if (DocumentLibrary.TryGet(collected[index], out Sprite page))
        {
            image.sprite = page;
            image.preserveAspect = true;
        }
        if (hint != null)
            hint.text = (collected.Count > 1 ? $"{index + 1}/{collected.Count}   A/D - Browse   " : "")
                      + "Wheel - Zoom   Drag/W/S - Scroll   R - Reset   E - Close";
    }

    void ResetView()
    {
        zoom = 1f;
        pan = Vector2.zero;
        ApplyView();
    }

    // Scales/moves the page and stops you from dragging it off screen
    void ApplyView()
    {
        var rt = image.rectTransform;
        Vector2 viewport = ((RectTransform)rt.parent).rect.size;

        // Size the sprite is actually drawn at (preserveAspect letterboxing included)
        Vector2 shown = rt.rect.size;
        if (image.sprite != null)
        {
            Vector2 spr = image.sprite.rect.size;
            float fit = Mathf.Min(rt.rect.width / spr.x, rt.rect.height / spr.y);
            shown = spr * fit;
        }
        shown *= zoom;

        Vector2 max = Vector2.Max((shown - viewport) * 0.5f, Vector2.zero);
        pan.x = Mathf.Clamp(pan.x, -max.x, max.x);
        pan.y = Mathf.Clamp(pan.y, -max.y, max.y);

        rt.localScale = new Vector3(zoom, zoom, 1f);
        rt.anchoredPosition = pan;
    }

    void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame) return;

        var kb = Keyboard.current;
        var mouse = Mouse.current;

        // Esc isn't in your Input Actions asset, so it's read directly
        if (kb != null && kb.escapeKey.wasPressedThisFrame) { Close(); return; }

        float dt = Time.unscaledDeltaTime;

        // ---- Zoom (toward the centre of the view) ----
        float newZoom = zoom;

        if (mouse != null)
        {
            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f)
                newZoom *= wheel > 0f ? 1f + wheelZoomStep : 1f / (1f + wheelZoomStep);
        }

        if (kb != null)
        {
            if (kb.equalsKey.isPressed || kb.numpadPlusKey.isPressed) newZoom *= 1f + keyZoomSpeed * dt;
            if (kb.minusKey.isPressed || kb.numpadMinusKey.isPressed) newZoom /= 1f + keyZoomSpeed * dt;
        }

        newZoom = Mathf.Clamp(newZoom, minZoom, maxZoom);
        if (!Mathf.Approximately(newZoom, zoom))
        {
            pan *= newZoom / zoom;      // keeps the centre of the view fixed
            zoom = newZoom;
        }

        // ---- Pan ----
        float scaleFactor = image.canvas != null ? image.canvas.scaleFactor : 1f;

        if (mouse != null && mouse.leftButton.isPressed)
            pan += mouse.delta.ReadValue() / scaleFactor;   // page follows the mouse

        if (kb != null)
        {
            float v = 0f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
            pan.y += v * keyScrollSpeed * dt;                   // W reveals the top of the page

            if (kb.rKey.wasPressedThisFrame) ResetView();
        }

        ApplyView();
    }

    public void Close()
    {
        panel.SetActive(false);
        ResetView();
        foreach (var b in disableWhileOpen) if (b != null) b.enabled = true;
    }
}