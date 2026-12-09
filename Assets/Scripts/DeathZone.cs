using UnityEngine;

[RequireComponent(typeof(Collider))]
public class DeathZone : MonoBehaviour
{
    [SerializeField] InsanityDeathSequence deathSequence;

    void Reset()
    {
        // Auto-set the collider to a trigger when the script is first added
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerSanity>() == null) return;
        if (deathSequence != null) deathSequence.TriggerInstantDeath();
    }
}