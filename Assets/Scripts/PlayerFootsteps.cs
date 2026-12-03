using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PlayerFootsteps : MonoBehaviour
{
    [System.Serializable]
    public class Profile
    {
        [Range(0f, 1f)] public float volume;
        public float noiseRadius;      // how far listeners can hear
        public float noiseInterval;    // seconds between noise pings
    }

    [Header("References")]
    [SerializeField] private PlayerMotor motor;

    [Header("Sprint")]
    public Profile sprint = new Profile { volume = 1f, noiseRadius = 20f, noiseInterval = 0.35f };

    [Header("Walk (default sound)")]
    public Profile walk = new Profile { volume = 1f, noiseRadius = 8f, noiseInterval = 0.5f };

    [Header("Crouch")]
    public Profile crouch = new Profile { volume = 0.25f, noiseRadius = 2.5f, noiseInterval = 0.7f };

    [Header("Pitch")]
    [SerializeField] private float minPitch = 0.5f;
    [SerializeField] private float maxPitch = 2.5f;

    [Header("Feel")]
    [SerializeField] private float smoothing = 8f;
    [SerializeField] private float minMoveSpeed = 0.5f;

    private AudioSource source;
    private Vector3 lastPosition;
    private float smoothedSpeed;
    private float noiseTimer;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        if (motor == null) motor = GetComponent<PlayerMotor>();

        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;   // 2D, so it always sounds the same
        source.pitch = 1f;
    }

    private void OnEnable()
    {
        lastPosition = transform.position;
    }

    private void OnDisable()
    {
        // The death sequence disables this script, so make sure the sound doesn't keep looping
        if (source != null) source.Stop();
    }

    private void LateUpdate()
    {
        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;
        delta.y = 0f;
        float speed = Time.deltaTime > 0f ? delta.magnitude / Time.deltaTime : 0f;

        float k = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
        smoothedSpeed = Mathf.Lerp(smoothedSpeed, speed, k);

        bool moving = speed > minMoveSpeed && motor.Grounded;
        Profile p = motor.IsCrouching ? crouch : (motor.IsSprinting ? sprint : walk);

        // Volume
        float targetVolume = moving ? p.volume : 0f;
        source.volume = Mathf.Lerp(source.volume, targetVolume, k);

        // Pitch = current speed relative to walk speed (walk = 1.0, sprint = faster)
        if (moving)
        {
            float ratio = smoothedSpeed / Mathf.Max(0.01f, motor.walkSpeed);
            source.pitch = Mathf.Clamp(ratio, minPitch, maxPitch);
        }

        if (moving && !source.isPlaying) source.Play();
        else if (!moving && source.isPlaying && source.volume < 0.01f) source.Stop();

        // Noise for listeners
        if (moving)
        {
            noiseTimer -= Time.deltaTime;
            if (noiseTimer <= 0f)
            {
                NoiseEvents.Emit(transform.position, p.noiseRadius);
                noiseTimer = p.noiseInterval;
            }
        }
        else
        {
            noiseTimer = 0f;
        }
    }
}