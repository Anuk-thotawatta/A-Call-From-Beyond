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

    public float MaxSanity => maxSanity;
    public float CurrentSanity => currentSanity;
    public float SanityNormalized => maxSanity > 0f ? currentSanity / maxSanity : 0f;
    public bool IsDead { get; private set; }

    // Subscribe to these from your custom UI or death handler
    public event Action<float, float> OnSanityChanged; // (currentSanity, maxSanity)
    public event Action OnPlayerDied;

    private float lastGainTime;

    private void Awake()
    {
        currentSanity = Mathf.Clamp(currentSanity, 0f, maxSanity);
        IsDead = currentSanity >= maxSanity && maxSanity > 0f;
    }

    private void Start()
    {
        OnSanityChanged?.Invoke(currentSanity, maxSanity);
    }

    private void Update()
    {
        if (IsDead || currentSanity <= 0f || restorePerSecond <= 0f) return;
        if (Time.time - lastGainTime < restoreDelay) return;

        ReduceSanity(restorePerSecond * Time.deltaTime);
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
}