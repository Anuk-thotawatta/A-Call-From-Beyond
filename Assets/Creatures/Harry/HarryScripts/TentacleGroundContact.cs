using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(100)]   // runs after JellyfishTentacles, so it corrects the finished pose
public class TentacleGroundContact : MonoBehaviour
{
    [Header("Chains")]
    [SerializeField] Transform[] tentacleRoots;     // T1.L.L, T1.L.R, T1.R.L, T1.R.R

    [Header("Ground")]
    [SerializeField] LayerMask groundMask = ~0;     // floor layers. Exclude the Player and Harry's own layer if you can
    [SerializeField] float tentacleRadius = 0.08f;  // half the tentacle's thickness, so it rests on the floor instead of sinking in
    [SerializeField] float probeStartOffset = 0.1f; // the ray starts this far above the segment's start joint
    [SerializeField] float probeDistance = 8f;

    [Header("Feel")]
    [SerializeField] float smoothing = 25f;         // higher = snappier contact, lower = softer
    [SerializeField, Range(0f, 1f)] float influence = 1f;

    class Link
    {
        public Transform bone;
        public Transform next;
        public Quaternion delta = Quaternion.identity;
    }

    readonly List<List<Link>> chains = new List<List<Link>>();
    readonly RaycastHit[] hits = new RaycastHit[8];
    Transform selfRoot;

    void Awake()
    {
        var agent = GetComponentInParent<NavMeshAgent>();
        selfRoot = agent ? agent.transform : transform;

        foreach (var root in tentacleRoots)
        {
            if (!root) continue;

            var bones = new List<Transform>();
            for (Transform t = root; t != null; t = NextRealBone(t)) bones.Add(t);

            var links = new List<Link>();
            for (int i = 0; i < bones.Count; i++)
            {
                Transform next = i + 1 < bones.Count ? bones[i + 1] : FindEndMarker(bones[i]);
                if (next != null) links.Add(new Link { bone = bones[i], next = next });
            }
            chains.Add(links);
        }
    }

    void LateUpdate()
    {
        if (influence <= 0f) return;
        float k = 1f - Mathf.Exp(-smoothing * Time.deltaTime);

        foreach (var links in chains)
        {
            // Base to tip, so each correction carries down into the next segment
            foreach (var l in links)
            {
                Vector3 pos = l.bone.position;
                Vector3 cur = l.next.position - pos;
                float len = cur.magnitude;
                if (len < 1e-4f) continue;

                Vector3 dir = cur / len;
                Vector3 targetDir = ConstrainDirection(pos, dir, len);

                Quaternion wanted = Quaternion.Slerp(Quaternion.identity,
                                                     Quaternion.FromToRotation(dir, targetDir), influence);
                l.delta = Quaternion.Slerp(l.delta, wanted, k);
                l.bone.rotation = l.delta * l.bone.rotation;
            }
        }
    }

    // If the segment's tip would be under the floor, return a direction that lays it along the floor instead
    Vector3 ConstrainDirection(Vector3 pos, Vector3 dir, float len)
    {
        Vector3 tip = pos + dir * len;

        for (int pass = 0; pass < 2; pass++)   // second pass re-checks the floor height at the new spot
        {
            if (!GroundHeight(pos, tip, out float groundY)) break;

            float minY = groundY + tentacleRadius;
            if (tip.y >= minY) break;

            float dy = minY - pos.y;
            if (dy >= len)
            {
                tip = pos + Vector3.up * len;   // the joint itself is at or under the floor
                break;
            }

            Vector3 flat = new Vector3(tip.x - pos.x, 0f, tip.z - pos.z);
            if (flat.sqrMagnitude < 1e-6f) flat = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            flat.Normalize();

            float h = Mathf.Sqrt(Mathf.Max(0f, len * len - dy * dy));   // keeps the segment its true length
            tip = new Vector3(pos.x + flat.x * h, minY, pos.z + flat.z * h);
        }

        return (tip - pos).normalized;
    }

    // Floor height under a point. The ray starts near the segment's own height, so slabs overhead are ignored
    bool GroundHeight(Vector3 from, Vector3 at, out float y)
    {
        Vector3 origin = new Vector3(at.x, Mathf.Max(from.y, at.y) + probeStartOffset, at.z);
        int n = Physics.RaycastNonAlloc(origin, Vector3.down, hits, probeDistance, groundMask,
                                        QueryTriggerInteraction.Ignore);

        float best = float.MaxValue;
        y = 0f;
        for (int i = 0; i < n; i++)
        {
            if (hits[i].collider.transform.IsChildOf(selfRoot)) continue;   // ignore Harry's own colliders
            if (hits[i].distance < best) { best = hits[i].distance; y = hits[i].point.y; }
        }
        return best < float.MaxValue;
    }

    static Transform NextRealBone(Transform t)
    {
        for (int i = 0; i < t.childCount; i++)
        {
            Transform c = t.GetChild(i);
            if (!c.name.EndsWith("_end")) return c;
        }
        return null;
    }

    static Transform FindEndMarker(Transform t)
    {
        for (int i = 0; i < t.childCount; i++)
            if (t.GetChild(i).name.EndsWith("_end")) return t.GetChild(i);
        return null;
    }
}