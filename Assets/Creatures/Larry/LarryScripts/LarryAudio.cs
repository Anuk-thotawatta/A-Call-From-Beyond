using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(LarryAI))]
public class LarryAudio : MonoBehaviour
{
    [Header("Clips")]
    [SerializeField] AudioClip detectClip;
    [SerializeField] AudioClip deathClip;
    [Tooltip("Loops the whole time he's writhing.")]
    [SerializeField] AudioClip writheClip;
    [Tooltip("Loops the whole time he's fleeing.")]
    [SerializeField] AudioClip fleeClip;
    [Tooltip("Seamless loop that plays from his body while he roams or charges, so you can locate him by sound.")]
    [SerializeField] AudioClip ambientClip;
    [Tooltip("Short one-shot footfalls. One is picked at random per step.")]
    [SerializeField] AudioClip[] stepClips;

    [Header("Volume / Pitch")]
    [SerializeField, Range(0f, 1f)] float stepVolume = 0.6f;
    [SerializeField, Range(0f, 1f)] float loopVolume = 1f;
    [SerializeField, Range(0f, 1f)] float ambientVolume = 0.7f;
    [SerializeField, Range(0f, 1f)] float voiceVolume = 1f;
    [SerializeField] Vector2 stepPitchRange = new Vector2(0.9f, 1.1f);
    [SerializeField] float ambientPitchDash = 1.25f;

    [Header("3D Sound")]
    [SerializeField] float minDistance = 2f;
    [Tooltip("Footsteps, writhe and flee loops.")]
    [SerializeField] float maxDistance = 15f;
    [Tooltip("Detect screech and death sound.")]
    [SerializeField] float voiceMaxDistance = 30f;
    [Tooltip("Keep this larger than Max Distance so you hear him before his steps.")]
    [SerializeField] float ambientMaxDistance = 30f;

    NavMeshAgent agent;
    LarryAI ai;
    LarryLegAnimator legs;

    AudioSource stepSource;     // footsteps (one-shots)
    AudioSource loopSource;     // writhe / flee loops
    AudioSource voiceSource;    // detect / death
    AudioSource ambientSource;  // constant presence

    LarryAI.State prevState;
    int lastStep;
    float ambientLevel;
    bool caught;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        ai = GetComponent<LarryAI>();
        legs = GetComponent<LarryLegAnimator>();

        stepSource = CreateSource(false, maxDistance);
        loopSource = CreateSource(true, maxDistance);
        voiceSource = CreateSource(false, voiceMaxDistance);

        if (ambientClip)
        {
            ambientSource = CreateSource(true, ambientMaxDistance);
            ambientSource.clip = ambientClip;
            ambientSource.volume = 0f;
        }
    }

    void Start()
    {
        prevState = ai.CurrentState;
        if (legs != null) lastStep = Mathf.FloorToInt(legs.CyclePhase / Mathf.PI);

        if (ambientSource)
        {
            ambientSource.time = Random.Range(0f, ambientClip.length);   // random start point
            ambientSource.Play();
        }
    }

    void OnEnable() => ai.OnCaughtPlayer += HandleCaught;
    void OnDisable() => ai.OnCaughtPlayer -= HandleCaught;

    AudioSource CreateSource(bool loop, float maxDist)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 1f;                       // fully 3D
        s.dopplerLevel = 0f;                       // no pitch warping when he runs past
        s.rolloffMode = AudioRolloffMode.Linear;   // fades to silence at max distance
        s.minDistance = minDistance;
        s.maxDistance = maxDist;
        return s;
    }

    void Update()
    {
        if (caught) return;

        var state = ai.CurrentState;

        if (state != prevState)
        {
            // Detect: only when we newly enter Dash
            if (state == LarryAI.State.Dash) PlayVoice(detectClip);

            switch (state)
            {
                case LarryAI.State.Stunned: SetLoop(writheClip); break;
                case LarryAI.State.Flee:    SetLoop(fleeClip);   break;
                default:                    SetLoop(null);       break;
            }
            prevState = state;
        }

        UpdateFootsteps();
        UpdateAmbient(state);
    }

    // One step per half leg-cycle, so the sound matches the diagonal gait
    void UpdateFootsteps()
    {
        if (legs == null || stepClips == null || stepClips.Length == 0) return;

        int step = Mathf.FloorToInt(legs.CyclePhase / Mathf.PI);
        if (step == lastStep) return;
        lastStep = step;

        float speed = agent.velocity.magnitude;
        if (speed < 0.5f) return;   // legs idle-sway while standing, so no steps

        float speed01 = Mathf.Clamp01(speed / Mathf.Max(0.01f, ai.dashSpeed));
        stepSource.pitch = Random.Range(stepPitchRange.x, stepPitchRange.y);
        stepSource.PlayOneShot(stepClips[Random.Range(0, stepClips.Length)],
                               stepVolume * Mathf.Lerp(0.6f, 1f, speed01));
    }

    // Ambient is audible while roaming / charging, and fades out while the writhe and flee loops play
    void UpdateAmbient(LarryAI.State state)
    {
        if (!ambientSource) return;

        bool audible = state == LarryAI.State.Roam || state == LarryAI.State.Dash;
        ambientLevel = Mathf.MoveTowards(ambientLevel, audible ? ambientVolume : 0f, 2f * Time.deltaTime);
        ambientSource.volume = ambientLevel;

        float pitchTarget = state == LarryAI.State.Dash ? ambientPitchDash : 1f;
        ambientSource.pitch = Mathf.Lerp(ambientSource.pitch, pitchTarget, 4f * Time.deltaTime);
    }

    void HandleCaught()
    {
        caught = true;
        SetLoop(null);
        if (ambientSource) ambientSource.Stop();
        PlayVoice(deathClip);
    }

    void SetLoop(AudioClip clip)
    {
        if (!clip) { loopSource.Stop(); loopSource.clip = null; return; }
        if (loopSource.clip == clip && loopSource.isPlaying) return;
        loopSource.clip = clip;
        loopSource.volume = loopVolume;
        loopSource.Play();
    }

    void PlayVoice(AudioClip clip)
    {
        if (!clip) return;
        voiceSource.Stop();
        voiceSource.clip = clip;
        voiceSource.volume = voiceVolume;
        voiceSource.Play();
    }
}