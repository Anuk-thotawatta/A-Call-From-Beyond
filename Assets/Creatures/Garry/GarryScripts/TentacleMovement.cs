using UnityEngine;

public class TentacleMovement : MonoBehaviour
{
    [Header("Wave")]
    public float strength = 25f;          // angular acceleration (rad/s^2), ignores mass
    public float frequency = 1.2f;        // waves per second
    public float phasePerBone = 0.7f;     // delay down the chain, creates a travelling wave
    public AnimationCurve strengthAlongChain = AnimationCurve.Linear(0f, 0.5f, 1f, 1f);   // base -> tip

    [Header("Axes (bone-local, perpendicular to the bone's length)")]
    public Vector3 axisA = Vector3.right;
    public Vector3 axisB = Vector3.forward;

    [Header("Organic variation")]
    [Range(0f, 1f)] public float noiseAmount = 0.35f;
    public float noiseSpeed = 0.6f;
    [Range(0f, 0.5f)] public float frequencyJitter = 0.15f;

    [Header("Activity")]
    [Range(0f, 2f)] public float targetIntensity = 1f;
    public float intensitySmoothing = 3f;

    Rigidbody[] bones;
    float currentIntensity;
    float phaseOffset;
    float noiseSeed;
    float myFrequency;

    void Awake()
    {
        bones = GetComponentsInChildren<Rigidbody>();
        phaseOffset = Random.value * Mathf.PI * 2f;
        noiseSeed = Random.value * 100f;
        myFrequency = frequency * (1f + Random.Range(-frequencyJitter, frequencyJitter));
        currentIntensity = targetIntensity;
    }

    // Call this from the monster AI: Idle low, Roam medium, Chase high, and so on
    public void SetIntensity(float value)
    {
        targetIntensity = Mathf.Max(0f, value);
    }

    void FixedUpdate()
    {
        currentIntensity = Mathf.MoveTowards(currentIntensity, targetIntensity, intensitySmoothing * Time.fixedDeltaTime);
        if (currentIntensity <= 0.001f) return;

        float t = Time.time;
        int count = bones.Length;
        Vector3 a = axisA.normalized;
        Vector3 b = axisB.normalized;

        for (int i = 0; i < count; i++)
        {
            Rigidbody rb = bones[i];
            if (rb == null || rb.isKinematic) continue;

            float along = count > 1 ? (float)i / (count - 1) : 0f;
            float amp = strength * currentIntensity * strengthAlongChain.Evaluate(along);

            float phase = t * myFrequency * Mathf.PI * 2f + i * phasePerBone + phaseOffset;
            float noiseA = (Mathf.PerlinNoise(noiseSeed + t * noiseSpeed, i * 0.37f) - 0.5f) * 2f * noiseAmount;
            float noiseB = (Mathf.PerlinNoise(noiseSeed + 50f + t * noiseSpeed, i * 0.37f) - 0.5f) * 2f * noiseAmount;

            float waveA = Mathf.Sin(phase) + noiseA;
            float waveB = Mathf.Sin(phase + Mathf.PI * 0.5f) + noiseB;

            rb.AddRelativeTorque((a * waveA + b * waveB) * amp, ForceMode.Acceleration);
        }
    }
}