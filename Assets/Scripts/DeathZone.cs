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
        // Works even if the collider is on a child of the player
        if (other.GetComponentInParent<PlayerSanity>() == null) return;
        if (deathSequence != null) deathSequence.TriggerDeath();
    }
}