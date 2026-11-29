using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Rock : MonoBehaviour
{
    [Header("Noise")]
    public float noiseRadius = 30f;       // how far monsters can hear the impact
    public float minImpactSpeed = 2f;     // softer bumps make no noise
    public AudioClip impactSound;         // optional

    [Header("Cleanup")]
    public float lifetimeAfterImpact = 5f;  // rock disappears this long after landing
    public float maxLifetime = 15f;         // safety net if it never hits anything

    bool hasImpacted;
    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        Destroy(gameObject, maxLifetime);
    }

    public void Launch(Vector3 velocity)
    {
        rb.linearVelocity = velocity;   // Unity 6 name (older versions: rb.velocity)
    }

    void OnCollisionEnter(Collision collision)
    {
        if (hasImpacted) return;        // only the first hit makes noise
        hasImpacted = true;

        Destroy(gameObject, lifetimeAfterImpact);

        if (collision.relativeVelocity.magnitude < minImpactSpeed) return;

        NoiseEvents.Emit(transform.position, noiseRadius);

        if (impactSound != null)
            AudioSource.PlayClipAtPoint(impactSound, transform.position);
    }
}
