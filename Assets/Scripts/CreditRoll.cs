using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class CreditsScroll : MonoBehaviour
{
    public RectTransform text;
    public float speed = 60f;
    public float endY = 2200f;
    public string nextScene = "MainMenu";

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;
    }

    void Update()
    {
        text.anchoredPosition += Vector2.up * speed * Time.deltaTime;

        bool skip = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        if (text.anchoredPosition.y > endY || skip)
            SceneManager.LoadScene(nextScene);
    }
}