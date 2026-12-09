using UnityEngine;

// Put on any always-active object in the Game scene (e.g. GameState or a new empty "CursorManager").
// Cursor is hidden and locked during play, and free whenever a menu or viewer is open.
public class GameCursor : MonoBehaviour
{
    [Tooltip("Optional. Drag your death screen object here to keep the cursor hidden during death.")]
    public GameObject[] alsoFreeWhileActive;

    void Start() => Apply(false);

    // LateUpdate so this runs after the pause menu and viewers have changed their state
    void LateUpdate()
    {
        bool needsCursor =
            PauseMenu.IsPaused ||
            (DocumentViewer.Instance != null && DocumentViewer.Instance.IsOpen) ||
            (InventoryViewer.Instance != null && InventoryViewer.Instance.IsOpen);

        if (!needsCursor && alsoFreeWhileActive != null)
            foreach (var g in alsoFreeWhileActive)
                if (g != null && g.activeInHierarchy) { needsCursor = true; break; }

        Apply(needsCursor);
    }

    static void Apply(bool showCursor)
    {
        var mode = showCursor ? CursorLockMode.None : CursorLockMode.Locked;
        if (Cursor.lockState != mode) Cursor.lockState = mode;
        if (Cursor.visible != showCursor) Cursor.visible = showCursor;
    }
}