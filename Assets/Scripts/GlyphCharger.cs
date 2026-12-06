using UnityEngine;

public class GlyphCharger : MonoBehaviour
{
    [Tooltip("The flashlight's Light (the spot light). Leave empty to search the player's children.")]
    public Light flashlight;
    public float maxDistance = 8f;
    [Tooltip("How forgiving the aim is. 0.1 = strict, 0.3 = generous.")]
    public float aimRadius = 0.15f;
    [Tooltip("A wall must be this much closer than the glyph to block it. Keep small (0.03 - 0.1).")]
    public float blockSlack = 0.05f;

    readonly RaycastHit[] hits = new RaycastHit[16];
    readonly RaycastHit[] losHits = new RaycastHit[16];

    void Start()
    {
        if (flashlight == null) flashlight = GetComponentInChildren<Light>(true);
        if (flashlight == null)
            Debug.LogWarning($"{name}: GlyphCharger has no flashlight Light assigned.", this);
    }

    void Update()
    {
        if (flashlight == null) return;
        // Off, or flickered out: nothing charges
        if (!flashlight.enabled || !flashlight.gameObject.activeInHierarchy || flashlight.intensity <= 0.01f) return;

        Vector3 origin = flashlight.transform.position;
        Vector3 dir = flashlight.transform.forward;
        float reach = Mathf.Min(maxDistance, flashlight.range);

        // Find glyphs near the beam centre
        int count = Physics.SphereCastNonAlloc(origin, aimRadius, dir, hits, reach, ~0, QueryTriggerInteraction.Collide);

        GlyphTarget best = null;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            var g = hits[i].collider.GetComponentInParent<GlyphTarget>();
            if (g == null || g.IsLit || hits[i].distance >= bestDistance) continue;

            // Point on the glyph we are lighting (distance 0 means the sphere started inside it)
            Vector3 point = hits[i].distance > 0f ? hits[i].point : hits[i].collider.ClosestPoint(origin);
            if (!HasLineOfSight(origin, point)) continue;

            best = g;
            bestDistance = hits[i].distance;
        }

        if (best != null) best.Charge(Time.deltaTime);
    }

    // True if no solid collider sits between the torch and the glyph
    bool HasLineOfSight(Vector3 origin, Vector3 target)
    {
        Vector3 to = target - origin;
        float dist = to.magnitude;
        if (dist < 0.01f) return true;

        int n = Physics.RaycastNonAlloc(origin, to / dist, losHits, dist, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            if (losHits[i].collider.GetComponentInParent<PlayerMotor>() != null) continue;   // own body
            if (losHits[i].distance < dist - blockSlack) return false;
        }
        return true;
    }
}