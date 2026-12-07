using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public static PauseMenu Instance { get; private set; }
    public static bool IsPaused => Instance != null && Instance.panel != null && Instance.panel.activeSelf;

    [Header("References")]
    public GameObject panel;          // HUD > PauseMenu > BackDrop
    [Tooltip("The player's InputManager. Disabled while paused so you can't walk or look around.")]
    public Behaviour[] disableWhileOpen;
    [Tooltip("Optional. Pausing is blocked while this is active (drag in your DeathScreen).")]
    public GameObject blockWhileActive;

    CursorLockMode previousLock;
    bool previousVisible;

    // Own copy of the input asset: stays alive while the player's InputManager is disabled
    PlayerInput playerInput;
    PlayerInput.OnFootActions onFoot;

    void Awake()
    {
        panel.SetActive(false);
        Time.timeScale = 1f;          // in case a previous session left it frozen
        AudioListener.pause = false;

        playerInput = new PlayerInput();
        onFoot = playerInput.OnFoot;
        onFoot.Pause.performed += ctx => TogglePause();
    }

    void OnEnable()
    {
        Instance = this;
        onFoot.Pause.Enable();
    }

    void OnDisable()
    {
        onFoot.Pause.Disable();
        if (Instance == this) Instance = null;
        // Never leave the game frozen if this object is disabled or destroyed
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    void OnDestroy()
    {
        playerInput?.Dispose();
    }

    void TogglePause()
    {
        if (IsPaused) { Resume(); return; }

        if (blockWhileActive != null && blockWhileActive.activeInHierarchy) return;
        // Esc closes the journal or inventory first (they close in their own Update, after this)
        if (DocumentViewer.Instance != null && DocumentViewer.Instance.IsOpen) return;
        if (InventoryViewer.Instance != null && InventoryViewer.Instance.IsOpen) return;

        Pause();
    }

    public void Pause()
    {
        if (IsPaused) return;

        previousLock = Cursor.lockState;
        previousVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        panel.SetActive(true);
        foreach (var b in disableWhileOpen) if (b != null) b.enabled = false;
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    // Wire to the Resume button
    public void Resume()
    {
        if (!IsPaused) return;

        panel.SetActive(false);
        Time.timeScale = 1f;
        AudioListener.pause = false;
        foreach (var b in disableWhileOpen) if (b != null) b.enabled = true;

        Cursor.lockState = previousLock;
        Cursor.visible = previousVisible;
    }

    // Wire to the Restart button: new game, same as "New Game" in GameState
    public void Restart()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (SaveManager.Instance != null) SaveManager.Instance.SuspendSaving();

        if (SaveSystem.TryRead(out var data))
            SaveSystem.Pending = data;                  // reload at the last save
        else if (GameState.Instance != null)
            GameState.Instance.ResetState();            // no save exists yet: start fresh

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    // Wire to the Main menu button
    public void MainMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (SaveManager.Instance != null) SaveManager.Instance.SaveNow();       // keep exact position when leaving
        SceneManager.LoadScene("MainMenu");
    }

    // Wire to the Quit button
    public void Quit()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (SaveManager.Instance != null) SaveManager.Instance.SaveNow();       // add this line
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
    Application.Quit();
#endif
    }
}