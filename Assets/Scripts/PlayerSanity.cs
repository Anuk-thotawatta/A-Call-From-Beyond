using System;
using UnityEngine;

public class PlayerSanity : MonoBehaviour
{
    [Header("Sanity (0 = calm, Max = full -> Player Dies)")]
    [SerializeField] private float maxSanity = 100f;
    [SerializeField] private float currentSanity = 0f;

    [Header("Restore Over Time")]
    [SerializeField] private float restorePerSecond = 8f;
    [SerializeField] private float restoreDelay = 2f;

    [Header("Heartbeat")]
    [SerializeField] private AudioClip heartbeatClip;
    [SerializeField, Range(0f, 1f)] private float heartbeatStartThreshold = 0.15f; // silent below this sanity level
    [SerializeField] private float heartbeatMinVolume = 0.1f;
    [SerializeField] private float heartbeatMaxVolume = 1f;
    [SerializeField] private float heartbeatMinPitch = 0.9f;   // pitch is what makes the beat faster
    [SerializeField] private float heartbeatMaxPitch = 1.6f;
    [SerializeField] private float heartbeatSmoothing = 3f;

    public float MaxSanity => maxSanity;
    public float CurrentSanity => currentSanity;
    public float SanityNormalized => maxSanity > 0f ? currentSanity / maxSanity : 0f;
    public bool IsDead { get; private set; }

    // Subscribe to these from your custom UI or death handler
    public event Action<float, float> OnSanityChanged; // (currentSanity, maxSanity)
    public event Action OnPlayerDied;

    private float lastGainTime;

    private AudioSource heartbeatSource;
    private float heartbeatIntensity; // smoothed 0..1

    private void Awake()
    {
        currentSanity = Mathf.Clamp(currentSanity, 0f, maxSanity);
        IsDead = currentSanity >= maxSanity && maxSanity > 0f;

        heartbeatSource = gameObject.AddComponent<AudioSource>();
        heartbeatSource.clip = heartbeatClip;
        heartbeatSource.loop = true;
        heartbeatSource.playOnAwake = false;
        heartbeatSource.spatialBlend = 0f;   // 2D, always heard in the player's head
        heartbeatSource.volume = 0f;
    }

    private void Start()
    {
        OnSanityChanged?.Invoke(currentSanity, maxSanity);
    }

    private void Update()
    {
        UpdateHeartbeat();

        if (IsDead || currentSanity <= 0f || restorePerSecond <= 0f) return;
        if (Time.time - lastGainTime < restoreDelay) return;

        ReduceSanity(restorePerSecond * Time.deltaTime);
    }

    private void UpdateHeartbeat()
    {
        if (!heartbeatClip) return;

        // Dead = fade the heartbeat out. Otherwise map sanity (threshold..max) to 0..1.
        float target = IsDead
            ? 0f
            : Mathf.Clamp01(Mathf.InverseLerp(heartbeatStartThreshold, 1f, SanityNormalized));

        heartbeatIntensity = Mathf.Lerp(heartbeatIntensity, target, heartbeatSmoothing * Time.deltaTime);

        if (heartbeatIntensity <= 0.001f)
        {
            if (heartbeatSource.isPlaying) heartbeatSource.Stop();
            return;
        }

        if (!heartbeatSource.isPlaying) heartbeatSource.Play();

        heartbeatSource.volume = Mathf.Lerp(heartbeatMinVolume, heartbeatMaxVolume, heartbeatIntensity)
                                 * Mathf.Clamp01(heartbeatIntensity * 4f); // quick fade-in from silence
        heartbeatSource.pitch = Mathf.Lerp(heartbeatMinPitch, heartbeatMaxPitch, heartbeatIntensity);
    }

    public void AddSanity(float amount)
    {
        if (IsDead || amount <= 0f) return;

        lastGainTime = Time.time;

        float previous = currentSanity;
        currentSanity = Mathf.Clamp(currentSanity + amount, 0f, maxSanity);

        if (!Mathf.Approximately(previous, currentSanity))
        {
            OnSanityChanged?.Invoke(currentSanity, maxSanity);
        }

        if (currentSanity >= maxSanity && !IsDead)
        {
            IsDead = true;
            OnPlayerDied?.Invoke();
        }
    }

    public void ReduceSanity(float amount)
    {
        if (IsDead || amount <= 0f) return;

        float previous = currentSanity;
        currentSanity = Mathf.Clamp(currentSanity - amount, 0f, maxSanity);

        if (!Mathf.Approximately(previous, currentSanity))
        {
            OnSanityChanged?.Invoke(currentSanity, maxSanity);
        }
    }

    public void ResetSanity()
    {
        IsDead = false;
        currentSanity = 0f;
        OnSanityChanged?.Invoke(currentSanity, maxSanity);
    }

    public void Kill()
    {
        if (IsDead) return;

        currentSanity = maxSanity;
        IsDead = true;
        OnSanityChanged?.Invoke(currentSanity, maxSanity);
        OnPlayerDied?.Invoke();   // death screen, input lock, etc. already listen to this
    }
}