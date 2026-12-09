using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class InsanityDeathSequence : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerSanity sanity;
    [SerializeField] private Animator deathAnimator;        // optional
    [SerializeField] private string deathTrigger = "Die";
    [SerializeField] private Image deathScreen;             // HUD > DeathScreen
    [SerializeField] private GameObject deathText;          // HUD > DeathScreen > DeathText

    [SerializeField] private GarryAI garry; //for garry
    [SerializeField] private HarryAI harry; //for harry


    [Header("Timing (seconds)")]
    [SerializeField] private float animationLeadTime = 1.5f; // animation plays alone before the fade starts
    [SerializeField] private float fadeDuration = 2f;
    [SerializeField] private float holdDuration = 4f;

    private bool sequenceStarted;
    public bool SequenceStarted => sequenceStarted;
    private bool instantDeath;

    private void Start()
    {
        deathScreen.gameObject.SetActive(true);
        SetAlpha(0f);
        deathText.SetActive(false);
    }

    private void OnEnable()
    {
        if (sanity != null) sanity.OnPlayerDied += HandlePlayerDied;
        if (garry != null) garry.OnCaughtPlayer += HandlePlayerDied;
        if (harry != null) harry.OnCaughtPlayer += HandlePlayerDied;
    }

    private void OnDisable()
    {
        if (sanity != null) sanity.OnPlayerDied -= HandlePlayerDied;
        if (garry != null) garry.OnCaughtPlayer -= HandlePlayerDied;
        if (harry != null) harry.OnCaughtPlayer -= HandlePlayerDied;
    }

    private void HandlePlayerDied()
    {
        if (sequenceStarted) return;
        sequenceStarted = true;
        StartCoroutine(DeathRoutine());
    }

    public void TriggerDeath() => HandlePlayerDied();

    public void TriggerInstantDeath()
    {
        if (sequenceStarted) return;
        instantDeath = true;
        HandlePlayerDied();
    }

    private IEnumerator DeathRoutine()
    {
        // 1. Take control away from the player
        foreach (var b in sanity.GetComponents<MonoBehaviour>())
        {
            if (b == null || b == sanity || b is InsanityEffectDriver) continue;
            b.enabled = false;
        }

        if (instantDeath)
        {
            // Skip animation, lead time and fade: snap straight to the death screen
            SetAlpha(1f);
        }
        else
        {
            // 2. Play the animation
            if (deathAnimator != null)
                deathAnimator.SetTrigger(deathTrigger);

            yield return new WaitForSeconds(animationLeadTime);

            // 3. Fade to black
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.deltaTime;
                SetAlpha(Mathf.Clamp01(t / fadeDuration));
                yield return null;
            }
            SetAlpha(1f);
        }

        // 4. Show text and hold
        deathText.SetActive(true);
        yield return new WaitForSeconds(holdDuration);

        // 5. Restart
        if (SaveSystem.TryRead(out var data)) SaveSystem.Pending = data;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void SetAlpha(float a)
    {
        Color c = deathScreen.color;
        c.a = a;
        deathScreen.color = c;
    }

    // Right-click the component header while in Play mode to test
    [ContextMenu("Test Death")]
    private void TestDeath()
    {
        if (sanity != null) sanity.AddSanity(sanity.MaxSanity);
    }
}