using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

public class IntroText : MonoBehaviour
{
    // Set to true only when the intro finishes and hands over to Game.
    // WakeUpEffect reads it (and resets it) when the Game scene starts.
    public static bool PlayWakeUp;

    public TMP_Text text;
    public string gameSceneName = "Game";
    public float fadeTime = 1.2f;
    public float holdTime = 3.5f;

    [Header("Audio")]
    [Tooltip("Optional. Plays on this object. If empty, the Audio Source already on this object is used.")]
    public AudioSource musicSource;
    [Tooltip("Optional. Loops for the whole intro and fades out at the end.")]
    public AudioClip music;
    [Range(0f, 1f)] public float musicVolume = 0.6f;
    [Tooltip("Optional. One clip per line, same order as Lines. Leave an entry empty for no sound on that line.")]
    public AudioClip[] lineClips;
    [Range(0f, 1f)] public float lineVolume = 1f;

    [TextArea(2, 5)]
    public string[] lines =
    {
        "You were a fisherman, out on a sea that had gone strangely quiet.",
        "Then the water began to turn.",
        "The whirlpool pulled you under.",
        "You wake on the shore of an island that should not exist."
    };

    bool skip;
    AudioSource lineSource;

    void Awake()
    {
        if (musicSource == null) musicSource = GetComponent<AudioSource>();
        if (musicSource == null) musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;   // 2D sound

        lineSource = gameObject.AddComponent<AudioSource>();
        lineSource.playOnAwake = false;
        lineSource.spatialBlend = 0f;
    }

    IEnumerator Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SetAlpha(0f);

        if (music != null)
        {
            musicSource.clip = music;
            musicSource.loop = true;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }

        var load = SceneManager.LoadSceneAsync(gameSceneName);
        load.allowSceneActivation = false;

        for (int i = 0; i < lines.Length; i++)
        {
            if (skip) break;
            text.text = lines[i];

            if (lineClips != null && i < lineClips.Length && lineClips[i] != null)
                lineSource.PlayOneShot(lineClips[i], lineVolume);

            yield return Fade(0f, 1f);

            float t = 0f;
            while (t < holdTime && !skip)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            yield return Fade(1f, 0f);
        }

        // Text has faded out, screen is black. Fade the sound out too.
        lineSource.Stop();
        yield return FadeMusicOut();

        // Wait for Game to finish loading in the background.
        while (load.progress < 0.9f) yield return null;

        PlayWakeUp = true;                 // Game will play the wake up effect
        load.allowSceneActivation = true;
    }

    void Update()
    {
        bool keyPressed = Keyboard.current != null &&
            (Keyboard.current.spaceKey.wasPressedThisFrame ||
             Keyboard.current.escapeKey.wasPressedThisFrame);
        bool clicked = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        if (keyPressed || clicked) skip = true;
    }

    IEnumerator FadeMusicOut()
    {
        if (music == null || !musicSource.isPlaying) yield break;

        float duration = skip ? 0.4f : fadeTime;   // quicker fade if the player skipped
        float start = musicSource.volume;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(start, 0f, t / duration);
            yield return null;
        }
        musicSource.Stop();
    }

    IEnumerator Fade(float from, float to)
    {
        float t = 0f;
        while (t < fadeTime && !skip)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(from, to, t / fadeTime));
            yield return null;
        }
        SetAlpha(to);
    }

    void SetAlpha(float a)
    {
        var c = text.color;
        c.a = a;
        text.color = c;
    }
}