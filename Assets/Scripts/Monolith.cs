using UnityEngine;
using UnityEngine.Events;

// Not interactable: wakes automatically once all four rune disks are placed,
// then spins forever.
[RequireComponent(typeof(AudioSource))]
public class Monolith : MonoBehaviour
{
    [Header("Spin")]
    public Transform spinTarget;             // leave empty to spin this object
    public float spinSpeed = 30f;            // degrees per second, turning left
    public float rampUpTime = 5f;            // seconds to ease from stopped to full speed

    [Header("Audio")]
    public AudioClip awakenSound;            // one-shot when it wakes
    [Range(0f, 1f)] public float awakenVolume = 1f;
    public AudioClip humLoop;                // optional: loops while spinning, fades in with the spin
    [Range(0f, 1f)] public float humVolume = 0.6f;
    public float humMinPitch = 0.6f;         // pitch rises as it speeds up
    public float humMaxPitch = 1f;

    [Header("Effects")]
    public UnityEvent onAwakened;            // e.g. open the whirlpool portal

    AudioSource source;
    bool handledAwake;
    bool spinning;
    float spinTime;

    void Awake()
    {
        if (spinTarget == null) spinTarget = transform;

        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 1f;            // 3D: louder as the player gets close
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 5f;
        source.maxDistance = 80f;
    }

    void Update()
    {
        var gs = GameState.Instance;
        if (gs == null) return;

        if (!handledAwake)
        {
            // Loaded a save where it's already awake: spin at full speed straight away, no wake sound.
            if (gs.MonolithAwake)
            {
                handledAwake = true;
                spinning = true;
                spinTime = rampUpTime;
                StartHum();
                onAwakened?.Invoke();
            }
            else if (gs.HasPlacedAllDisks)
            {
                handledAwake = true;
                if (!gs.TryAwakenMonolith())
                {
                    Debug.LogWarning("Monolith: TryAwakenMonolith refused (missing disks in inventory?)");
                    handledAwake = false;
                    return;
                }
                if (awakenSound != null) source.PlayOneShot(awakenSound, awakenVolume);
                StartHum();
                onAwakened?.Invoke();
                spinning = true;
                spinTime = 0f;
            }
        }

        if (spinning)
        {
            spinTime += Time.deltaTime;
            float ramp = rampUpTime > 0f ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(spinTime / rampUpTime)) : 1f;
            spinTarget.Rotate(Vector3.up, -spinSpeed * ramp * Time.deltaTime, Space.World);   // negative = left

            UpdateHum(ramp);
        }
    }

    // The hum needs its own source: the main one plays the one-shot and can't also loop.
    AudioSource humSource;

    void StartHum()
    {
        if (humLoop == null) return;

        humSource = gameObject.AddComponent<AudioSource>();
        humSource.clip = humLoop;
        humSource.loop = true;
        humSource.playOnAwake = false;
        humSource.spatialBlend = source.spatialBlend;
        humSource.rolloffMode = source.rolloffMode;
        humSource.minDistance = source.minDistance;
        humSource.maxDistance = source.maxDistance;
        humSource.volume = 0f;
        humSource.Play();
    }

    void UpdateHum(float ramp)
    {
        if (humSource == null) return;
        humSource.volume = humVolume * ramp;
        humSource.pitch = Mathf.Lerp(humMinPitch, humMaxPitch, ramp);
    }
}