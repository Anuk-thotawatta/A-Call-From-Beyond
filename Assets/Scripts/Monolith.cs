using UnityEngine;
using UnityEngine.Events;

// Not interactable: wakes automatically once all four rune disks are placed,
// then spins forever.
public class Monolith : MonoBehaviour
{
    [Header("Spin")]
    public Transform spinTarget;             // leave empty to spin this object
    public float spinSpeed = 30f;            // degrees per second, turning left
    public float rampUpTime = 5f;            // seconds to ease from stopped to full speed

    [Header("Effects")]
    public AudioClip awakenSound;
    public UnityEvent onAwakened;            // e.g. open the whirlpool portal

    bool handledAwake;
    bool spinning;
    float spinTime;

    void Awake()
    {
        if (spinTarget == null) spinTarget = transform;
    }

    void Update()
    {
        var gs = GameState.Instance;
        if (gs == null) return;

        if (!handledAwake)
        {
            // Loaded a save where it's already awake: spin at full speed straight away.
            if (gs.MonolithAwake)
            {
                handledAwake = true;
                spinning = true;
                spinTime = rampUpTime;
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
                if (awakenSound != null) AudioSource.PlayClipAtPoint(awakenSound, spinTarget.position);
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
        }
    }
}