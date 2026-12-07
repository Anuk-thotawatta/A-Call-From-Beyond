using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Scenes")]
    [Tooltip("Exact scene name, must be in Build Profiles > Scenes In Build.")]
    public string gameScene = "Game";

    [Tooltip("Exact scene name of the credits scene, must also be in Scenes In Build.")]
    public string creditsScene = "Credits";

    [Header("References")]
    [Tooltip("Optional. A panel listing the controls, hidden until the Controls button is pressed.")]

    [SerializeField] GameObject continueButton;

    public GameObject controlsPanel;

    PlayerInput playerInput;

    void Awake()
    {
        playerInput = new PlayerInput();
        playerInput.OnFoot.Pause.performed += ctx => HideControls();   // Esc closes the panel
    }

    void OnEnable() { playerInput.OnFoot.Pause.Enable(); }
    void OnDisable() { playerInput.OnFoot.Pause.Disable(); }
    void OnDestroy() { playerInput?.Dispose(); }

    void Start()
    {
        if (continueButton) continueButton.SetActive(SaveSystem.HasSave);
        // Coming back from the pause menu can leave these in a bad state
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (controlsPanel != null) controlsPanel.SetActive(false);
    }

    // Wire to the Play button
    public void Play()
    {
        SaveSystem.Delete();// GameState survives scene changes (DontDestroyOnLoad), so wipe it for a new game.
        if (GameState.Instance != null) GameState.Instance.ResetState();
        SceneManager.LoadScene(gameScene);
    }

    // Wire to the Credits button
    public void ShowCredits()
    {
        SceneManager.LoadScene(creditsScene);
    }

    // Wire to the Controls button
    public void ShowControls()
    {
        if (controlsPanel != null) controlsPanel.SetActive(true);
    }

    // Wire to the Back button inside the controls panel
    public void HideControls()
    {
        if (controlsPanel != null) controlsPanel.SetActive(false);
    }

    public void Continue()
    {
        if (!SaveSystem.TryRead(out var data)) return;
        SaveSystem.Pending = data;
        SceneManager.LoadScene(gameScene);
    }

    // Wire to the Quit button
    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}