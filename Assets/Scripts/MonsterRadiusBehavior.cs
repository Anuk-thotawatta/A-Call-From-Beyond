using UnityEngine;

public class MonsterRadiusBehavior : MonoBehaviour
{
    [Header("Radiuses")]
    [Min(0.1f)]
    [SerializeField] private float outerRadius = 20f;
    [Min(0.1f)]
    [SerializeField] private float innerRadius = 5f;
    [SerializeField] private Vector3 centerOffset = new Vector3(0f, 1.2f, 0f);

    [Header("Outer Radius - Sanity Fill (When Looking)")]
    [Tooltip("Sanity added per second right at the edge of the outer radius.")]
    [Min(0f)]
    [SerializeField] private float minSanityFillPerSecond = 5f;
    [Tooltip("Sanity added per second when closest to the monster.")]
    [Min(0f)]
    [SerializeField] private float maxSanityFillPerSecond = 25f;
    [Tooltip("Maximum angle (in degrees) from the camera's forward vector to count as looking at the monster.")]
    [Range(1f, 90f)]
    [SerializeField] private float lookAngleThreshold = 45f;
    [Tooltip("If true, walls/obstacles between the camera and monster block look-based sanity gain.")]
    [SerializeField] private bool requireLineOfSight = true;
    [Tooltip("Layers that count as obstacles blocking sight.")]
    [SerializeField] private LayerMask obstacleMask = ~0;

    [Header("Inner Radius - Sanity Fill (Regardless of Looking)")]
    [Tooltip("Sanity added per second inside the inner radius even if not looking at the monster.")]
    [Min(0f)]
    [SerializeField] private float innerSanityFillPerSecond = 30f;

    [Header("Player References (Auto-found if left empty)")]
    [SerializeField] private PlayerSanity playerSanity;
    [SerializeField] private Camera playerCamera;

    private Vector3 WorldCenter => transform.position + centerOffset;

    private void Update()
    {
        if (playerSanity == null || playerCamera == null)
        {
            if (playerSanity == null || playerCamera == null) return;
        }

        if (playerSanity.IsDead) return;

        float distance = Vector3.Distance(playerCamera.transform.position, WorldCenter);

        // 1. Inner radius: sanity fills regardless of whether the monster is seen
        if (distance <= innerRadius)
        {
            playerSanity.AddSanity(innerSanityFillPerSecond * Time.deltaTime);
            return;
        }

        // 2. Outer radius: if inside and looking at monster, sanity fills faster as distance decreases
        if (distance <= outerRadius && IsPlayerLookingAtMonster())
        {
            float fillRate = CalculateSanityFillRate(distance);
            playerSanity.AddSanity(fillRate * Time.deltaTime);
        }
    }

    private float CalculateSanityFillRate(float distance)
    {
        float span = outerRadius - innerRadius;
        if (span <= 0.0001f)
        {
            return maxSanityFillPerSecond;
        }

        // 0 at outerRadius edge -> 1 right at innerRadius boundary
        float closeness = 1f - Mathf.Clamp01((distance - innerRadius) / span);
        return Mathf.Lerp(minSanityFillPerSecond, maxSanityFillPerSecond, closeness);
    }

    private bool IsPlayerLookingAtMonster()
    {
        Vector3 camPos = playerCamera.transform.position;
        Vector3 toMonster = WorldCenter - camPos;
        float distToMonster = toMonster.magnitude;

        if (distToMonster <= 0.001f) return true;

        Vector3 dirToMonster = toMonster / distToMonster;
        float angle = Vector3.Angle(playerCamera.transform.forward, dirToMonster);

        if (angle > lookAngleThreshold)
        {
            return false;
        }

        if (requireLineOfSight)
        {
            if (Physics.Raycast(camPos, dirToMonster, out RaycastHit hit, distToMonster, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                bool hitPlayer = hit.transform == playerSanity.transform || hit.transform.IsChildOf(playerSanity.transform);
                bool hitMonster = hit.transform == transform || hit.transform.IsChildOf(transform);

                if (!hitPlayer && !hitMonster)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = transform.position + centerOffset;

        // Outer radius (yellow)
        Gizmos.color = new Color(1f, 0.85f, 0.1f, 0.9f);
        Gizmos.DrawWireSphere(center, outerRadius);

        // Inner radius (red)
        Gizmos.color = new Color(1f, 0.15f, 0.15f, 0.9f);
        Gizmos.DrawWireSphere(center, innerRadius);
    }
}