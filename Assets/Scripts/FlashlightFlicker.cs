using System.Collections;
using UnityEngine;

public class FlashlightFlicker : MonoBehaviour
{
    [Header("References")]
    public PlayerSanity sanity;
    public PlayerFlashlight flashlight;
    [Tooltip("Leave empty to auto-find the Light under PlayerFlashlight > Flashlight.")]
    public Light beamLight;
    [Tooltip("Optional: other beam visuals that should blink with the light (e.g. a beam cone mesh).")]
    public GameObject[] alsoFlicker;

    [Header("Trigger")]
    [Tooltip("Sanity (0 calm - 1 dead) at which flickering starts. 0.5 = the third eye stage.")]
    [Range(0f, 1f)] public float startThreshold = 0.5f;

    [Header("Timing (seconds between bursts)")]
    public float maxInterval = 8f;       // just past the threshold
    public float minInterval = 1.5f;     // near death

    [Header("Burst")]
    public int minBlinks = 2;            // just past the threshold
    public int maxBlinks = 6;            // near death
    public Vector2 offTime = new Vector2(0.03f, 0.12f);
    public Vector2 onTime = new Vector2(0.03f, 0.15f);

    [Header("Blackout (after each burst)")]
    public bool blackoutAfterBurst = true;
    [Tooltip("Random length of the blackout in seconds.")]
    public Vector2 blackoutTime = new Vector2(1.5f, 2.5f);

    [Header("Audio")]
    public AudioClip[] flickerSounds;    // one is picked at random per burst
    public AudioClip blackoutSound;      // optional: power-down thunk when the light dies
    public AudioClip powerBackOnSound;   // optional: click when it comes back
    [Range(0f, 1f)] public float volume = 0.8f;
    public Vector2 pitchRange = new Vector2(0.9f, 1.1f);

    AudioSource source;
    Coroutine routine;
    bool flickering;                     // true for the whole sequence: burst + blackout
    bool blackedOut;                     // true only during the dark period
    float timer = -1f;

    bool lightWasEnabled;
    bool[] extrasWereActive;

    void Awake()
    {
        // Own sources, so we never touch the footstep AudioSource
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;        // 2D: it's the player's own flashlight

        if (sanity == null) sanity = GetComponent<PlayerSanity>();
        if (flashlight == null) flashlight = GetComponent<PlayerFlashlight>();
        if (beamLight == null && flashlight != null && flashlight.flashlight != null)
            beamLight = flashlight.flashlight.GetComponentInChildren<Light>(true);
    }

    void Update()
    {
        if (!ShouldFlicker())
        {
            if (flickering) StopFlicker();
            timer = -1f;
            return;
        }

        if (flickering) return;

        if (timer < 0f) timer = RandomInterval();
        timer -= Time.deltaTime;
        if (timer <= 0f)
            routine = StartCoroutine(Burst());
    }

    // Runs after the Animator, so the beam stays dark during a blackout
    // even if the flashlight animation touches the Light every frame.
    void LateUpdate()
    {
        if (blackedOut) SetBeam(false);
    }

    bool ShouldFlicker()
    {
        return sanity != null && flashlight != null && beamLight != null
            && flashlight.IsOn
            && !sanity.IsDead
            && sanity.SanityNormalized >= startThreshold;
    }

    // 0 right at the threshold, 1 at maximum sanity loss
    float Severity() => Mathf.InverseLerp(startThreshold, 1f, sanity.SanityNormalized);

    float RandomInterval()
    {
        float baseInterval = Mathf.Lerp(maxInterval, minInterval, Severity());
        return baseInterval * Random.Range(0.6f, 1.4f);
    }

    IEnumerator Burst()
    {
        flickering = true;
        RememberState();
        PlayClip(flickerSounds.Length > 0 ? flickerSounds[Random.Range(0, flickerSounds.Length)] : null, false);

        int blinks = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(minBlinks, maxBlinks, Severity())));

        for (int i = 0; i < blinks; i++)
        {
            SetBeam(false);
            yield return new WaitForSeconds(Random.Range(offTime.x, offTime.y));
            SetBeam(true);
            yield return new WaitForSeconds(Random.Range(onTime.x, onTime.y));
        }

        if (blackoutAfterBurst)
        {
            blackedOut = true;
            SetBeam(false);
            PlayClip(blackoutSound, true);

            yield return new WaitForSeconds(Random.Range(blackoutTime.x, blackoutTime.y));

            blackedOut = false;
            PlayClip(powerBackOnSound, true);
        }

        RestoreState();
        flickering = false;
        timer = RandomInterval();        // next burst is counted from when the light returns
        routine = null;
    }

    void StopFlicker()
    {
        if (routine != null) { StopCoroutine(routine); routine = null; }
        blackedOut = false;
        if (flickering) RestoreState();
        flickering = false;
        if (source != null) source.Stop();
    }

    void RememberState()
    {
        lightWasEnabled = beamLight.enabled;
        if (extrasWereActive == null || extrasWereActive.Length != alsoFlicker.Length)
            extrasWereActive = new bool[alsoFlicker.Length];
        for (int i = 0; i < alsoFlicker.Length; i++)
            extrasWereActive[i] = alsoFlicker[i] != null && alsoFlicker[i].activeSelf;
    }

    void RestoreState()
    {
        if (beamLight != null) beamLight.enabled = lightWasEnabled;
        for (int i = 0; i < alsoFlicker.Length; i++)
            if (alsoFlicker[i] != null) alsoFlicker[i].SetActive(extrasWereActive[i]);
    }

    void SetBeam(bool on)
    {
        beamLight.enabled = on && lightWasEnabled;
        for (int i = 0; i < alsoFlicker.Length; i++)
            if (alsoFlicker[i] != null) alsoFlicker[i].SetActive(on && extrasWereActive[i]);
    }

    // interrupt = true replaces whatever is playing; false is skipped while a clip is playing (no stacking)
    void PlayClip(AudioClip clip, bool interrupt)
    {
        if (clip == null) return;
        if (source.isPlaying && !interrupt) return;

        source.Stop();
        source.clip = clip;
        source.volume = volume;
        source.pitch = Random.Range(pitchRange.x, pitchRange.y);
        source.Play();
    }

    void OnDisable()
    {
        // Also runs when the death sequence disables the player's scripts.
        StopFlicker();
    }
}