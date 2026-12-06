using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(HarryAI))]
public class HarryAudio : MonoBehaviour
{
    [Header("Clips")]
    [SerializeField] AudioClip idleClip;     // random screech or croak while calm
    [SerializeField] AudioClip moveClip;     // looping wing flaps
    [SerializeField] AudioClip alertClip;    // when he reacts to a noise
    [SerializeField] AudioClip deathClip;    // when he grabs the player

    [Header("Idle (random, Patrol + Search only)")]
    [SerializeField] float idleMinInterval = 5f;
    [SerializeField] float idleMaxInterval = 15f;

    [Header("Wing flaps")]
    [SerializeField] float minPitch = 0.9f;
    [SerializeField] float maxPitch = 1.4f;
    [SerializeField] float maxSpeed = 7f;    // match his Hunt Speed

    [Header("3D Sound")]
    [SerializeField] float minDistance = 5f;
    [SerializeField] float maxDistance = 60f;   // he hears far, so make him audible far

    NavMeshAgent agent;
    HarryAI ai;
    AudioSource moveSource;   // looping wing flaps
    AudioSource voiceSource;  // idle / alert / death

    HarryAI.State prevState;
    float idleTimer;
    bool caught;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        ai = GetComponent<HarryAI>();

        moveSource = CreateSource(loop: true);
        moveSource.clip = moveClip;
        voiceSource = CreateSource(loop: false);
    }

    void Start()
    {
        prevState = ai.CurrentState;
        ResetIdleTimer();

        if (moveClip) moveSource.Play();
    }

    void OnEnable()  => ai.OnCaughtPlayer += HandleCaught;
    void OnDisable() => ai.OnCaughtPlayer -= HandleCaught;

    AudioSource CreateSource(bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 1f;                       // fully 3D
        s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = minDistance;
        s.maxDistance = maxDistance;
        return s;
    }

    void Update()
    {
        if (caught) return;

        var state = ai.CurrentState;

        // Alert: once, when he starts reacting to a noise from a calm state
        bool reacting = state == HarryAI.State.Hunt || state == HarryAI.State.Investigate;
        bool wasCalm  = prevState == HarryAI.State.Patrol || prevState == HarryAI.State.Search;
        if (reacting && wasCalm) PlayVoice(alertClip);
        prevState = state;

        // Wing flaps get faster as he speeds up
        if (moveClip)
        {
            float speed01 = Mathf.Clamp01(agent.velocity.magnitude / Mathf.Max(0.01f, maxSpeed));
            moveSource.pitch = Mathf.Lerp(minPitch, maxPitch, speed01);
        }

        UpdateIdle(state);
    }

    void UpdateIdle(HarryAI.State state)
    {
        if (!idleClip) return;
        if (state != HarryAI.State.Patrol && state != HarryAI.State.Search) return;

        idleTimer -= Time.deltaTime;
        if (idleTimer > 0f) return;

        if (!voiceSource.isPlaying) PlayVoice(idleClip);
        ResetIdleTimer();
    }

    void HandleCaught()
    {
        caught = true;
        moveSource.Stop();
        PlayVoice(deathClip);
    }

    void PlayVoice(AudioClip clip)
    {
        if (!clip) return;
        voiceSource.Stop();
        voiceSource.clip = clip;
        voiceSource.Play();
    }

    void ResetIdleTimer() => idleTimer = Random.Range(idleMinInterval, idleMaxInterval);
}