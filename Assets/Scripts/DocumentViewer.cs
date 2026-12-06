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
            hint.text = collected.Count > 1
                ? $"{index + 1}/{collected.Count}   A/D - Browse   E - Close"
                : "E - Close";
    }

    void Update()
    {
        // Esc isn't in your Input Actions asset, so it's read directly
        if (IsOpen && Time.frameCount != openedFrame
            && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    public void Close()
    {
        panel.SetActive(false);
        foreach (var b in disableWhileOpen) if (b != null) b.enabled = true;
    }
}