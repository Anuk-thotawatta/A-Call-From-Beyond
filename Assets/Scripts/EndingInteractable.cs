using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EndingInteractable : MonoBehaviour, IInteractable
{
    [Header("Interaction")]
    [SerializeField] string prompt = "Call for rescue";
    public string Prompt => prompt;

    [Header("Scene")]
    [SerializeField] string creditsScene = "Credits";

    [Header("Fade")]
    [Tooltip("CanvasGroup on a full-screen black Image. Alpha should start at 0.")]
    [SerializeField] CanvasGroup fadeGroup;
    [SerializeField] float fadeDuration = 3f;
    [SerializeField] float holdBlackSeconds = 1f;

    [Header("Optional")]
    [SerializeField] bool fadeAudio = true;
    [Tooltip("Monsters, the object holding InsanityDeathSequence, PauseMenu. NOT the Player, camera or HUD.")]
    [SerializeField] GameObject[] disableOnInteract;

    [Header("Lock Player")]
    [Tooltip("Drag the Player object (the one with PlayerSanity).")]
    [SerializeField] PlayerSanity player;

    bool triggered;

    public void Interact()
    {
        if (triggered) return;
        triggered = true;
        StartCoroutine(EndSequence());
    }

    IEnumerator EndSequence()
    {
        // 1. Lock player controls. The input script and PlayerMotor keep running
        //    so gravity and ground-stick still apply (no sudden jump).
        if (player)
        {
            var input = player.GetComponent<NewMonoBehaviourScript>();
            if (input) input.LockControls();

            foreach (var b in player.GetComponents<MonoBehaviour>())
            {
                if (b == null || b == player || b is InsanityEffectDriver) continue;
                if (b is NewMonoBehaviourScript || b is PlayerMotor) continue;
                b.enabled = false;
            }
        }

        // 2. Switch off anything that could interrupt the ending
        foreach (var go in disableOnInteract)
            if (go) go.SetActive(false);

        // 3. Fade to black
        if (fadeGroup)
        {
            fadeGroup.gameObject.SetActive(true);
            fadeGroup.blocksRaycasts = true;
        }

        float startVolume = AudioListener.volume;
        float t = 0f;

        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / fadeDuration);

            if (fadeGroup) fadeGroup.alpha = p;
            if (fadeAudio) AudioListener.volume = Mathf.Lerp(startVolume, 0f, p);

            yield return null;
        }

        if (fadeGroup) fadeGroup.alpha = 1f;

        yield return new WaitForSecondsRealtime(holdBlackSeconds);

        // 4. Restore audio and time, then load the credits
        AudioListener.volume = startVolume;
        Time.timeScale = 1f;

        SceneManager.LoadScene(creditsScene);
    }
}