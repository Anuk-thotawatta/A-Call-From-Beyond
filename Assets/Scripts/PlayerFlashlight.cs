using System.Collections;
using UnityEngine;

public class PlayerFlashlight : MonoBehaviour
{
    [Header("References")]
    public Animator animator;            // Animator on FlashLightHolder
    public GameObject flashlight;        // only used to read state, animation controls it

    [Header("Audio (optional)")]
    public AudioClip clickSound;

    [Header("State")]
    [SerializeField] private bool hasFlashlight = false;

    [Header("Timing")]
    public float lowerTime = 0.2f;       // length of HideFlashlight in seconds

    public bool HasFlashlight => hasFlashlight;
    public bool IsOn { get; private set; }

    static readonly int OnParam = Animator.StringToHash("On");
    Coroutine clickRoutine;

    void Start()
    {
        // GameState is the single source of truth for what the player owns
        hasFlashlight = GameState.Instance != null && GameState.Instance.Has(ItemId.Flashlight);
        SetOnInstant(false);
    }

    // Called from InputManager
    public void Toggle()
    {
        if (!hasFlashlight) return;

        IsOn = !IsOn;
        animator.SetBool(OnParam, IsOn);

        if (clickRoutine != null)
        {
            StopCoroutine(clickRoutine);
            clickRoutine = null;
        }

        if (IsOn) PlayClick();
        else clickRoutine = StartCoroutine(ClickAfterLower());
    }

    IEnumerator ClickAfterLower()
    {
        yield return new WaitForSeconds(lowerTime);
        PlayClick();
        clickRoutine = null;
    }

    void PlayClick()
    {
        if (clickSound != null)
            AudioSource.PlayClipAtPoint(clickSound, transform.position);
    }

    // Instant, no animation (game start, losing the flashlight, loading a save)
    public void SetOnInstant(bool on)
    {
        if (clickRoutine != null) { StopCoroutine(clickRoutine); clickRoutine = null; }

        IsOn = on && hasFlashlight;
        animator.SetBool(OnParam, IsOn);
        // jump to the END of the clip so it doesn't animate
        animator.Play(IsOn ? "ShowFlashLightanim" : "HideFlashlight", 0, 1f);
    }

    public void GiveFlashlight()
    {
        hasFlashlight = true;
    }

    public void RemoveFlashlight()
    {
        hasFlashlight = false;
        SetOnInstant(false);
    }
}