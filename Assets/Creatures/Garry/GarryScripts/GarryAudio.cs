using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(GarryAI))]
public class MonsterAudio : MonoBehaviour
{
    [Header("Clips")]
    [SerializeField] AudioClip idleClip;
    [SerializeField] AudioClip moveClip;
    [SerializeField] AudioClip detectClip;
    [SerializeField] AudioClip deathClip;

    [Header("Idle (random, Roam + Search only)")]
    [SerializeField] float idleMinInterval = 5f;
    [SerializeField] float idleMaxInterval = 15f;

    [Header("3D Sound")]
    [SerializeField] float minDistance = 3f;
    [SerializeField] float maxDistance = 30f;

    NavMeshAgent agent;
    GarryAI ai;
    AudioSource moveSource;   // looping footsteps
    AudioSource voiceSource;  // idle / detect / death

    GarryAI.State prevState;
    float idleTimer;
    bool caught;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        ai = GetComponent<GarryAI>();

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

    void OnEnable() => ai.OnCaughtPlayer += HandleCaught;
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

        // Detect: only when we newly enter Chase
        if (state == GarryAI.State.Chase && prevState != GarryAI.State.Chase)
            PlayVoice(detectClip);
        prevState = state;

        UpdateIdle(state);
    }

    void UpdateIdle(GarryAI.State state)
    {
        if (!idleClip) return;
        if (state != GarryAI.State.Roam && state != GarryAI.State.Search) return;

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