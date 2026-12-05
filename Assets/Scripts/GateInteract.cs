using UnityEngine;

public class GateInteract : MonoBehaviour, IInteractable
{
    public GateId gate = GateId.Gate1;

    [Header("Animation")]
    [Tooltip("Leave empty to search the parents (e.g. the Gate root).")]
    public Animator animator;
    public string openTrigger = "Open";     // trigger parameter in GateAnimator
    public string openState = "gateOpen";   // name of the open state, used to snap it open at scene start

    [Header("Audio")]
    public AudioClip openSound;             // plays when the gate opens
    public AudioClip lockedSound;           // optional: pressed E without the key

    AudioSource source;
    static AudioClip dummy;

    public string Prompt
    {
        get
        {
            var gs = GameState.Instance;
            if (gs == null || gs.IsGateOpen(gate)) return null;     // hides prompt and outline
            return gs.HasGateKey(gate) ? "Open gate" : "Locked";
        }
    }

    void Awake()
    {
        // Own AudioSource, so nothing else's audio is touched
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 1f;

        if (animator == null) animator = GetComponentInParent<Animator>();
    }

    void Start()
    {
        // Already open (e.g. ticked in GameState for testing): show it open with no animation
        if (animator != null && GameState.Instance != null && GameState.Instance.IsGateOpen(gate))
            animator.Play(openState, 0, 1f);
    }

    public void Interact()
    {
        var gs = GameState.Instance;
        if (gs == null || gs.IsGateOpen(gate)) return;

        if (gs.TryOpenGate(gate))
        {
            if (animator != null) animator.SetTrigger(openTrigger);
            Play(openSound, true);
        }
        else
        {
            Play(lockedSound, false);   // ignored while it is already playing, so mashing E doesn't stack
        }
    }

    void Play(AudioClip clip, bool interrupt)
    {
        if (clip == null) return;
        if (source.isPlaying && !interrupt) return;
        source.Stop();
        source.clip = clip;
        source.Play();
    }
}