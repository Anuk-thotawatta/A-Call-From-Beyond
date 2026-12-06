using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class HarryTentacles : MonoBehaviour
{
    [Header("References")]
    [SerializeField] NavMeshAgent agent;            // on Harry's root. Optional: speeds the pulse up when he moves
    [SerializeField] Transform center;              // middle of the bell. Empty = this object
    [SerializeField] Transform[] tentacleRoots;     // T1.L.L, T1.L.R, T1.R.L, T1.R.R
    [SerializeField] Transform bell;                // optional: a bone or mesh that squashes with each pulse (must not be a parent of the tentacles)

    [Header("Pulse")]
    [SerializeField] float idlePulseRate = 0.6f;    // pulses per second when hovering
    [SerializeField] float movePulseRate = 1.6f;    // pulses per second at full speed
    [SerializeField] float idleBend = 5f;           // degrees of curl per segment, hovering
    [SerializeField] float moveBend = 9f;           // degrees of curl per segment, at full speed
    [SerializeField, Range(0.05f, 0.5f)] float contractFraction = 0.2f;   // share of each cycle spent contracting (small = snappier)
    [SerializeField, Range(0f, 0.5f)] float relaxFlare = 0.15f;           // how far they flare outward while relaxing
    [SerializeField] float maxSpeed = 7f;           // match his Hunt Speed

    [Header("Wave")]
    [SerializeField, Range(0f, 0.4f)] float delayPerSegment = 0.1f;       // pulse delay down the tentacle, in fractions of a cycle
    [SerializeField] AnimationCurve bendAlongChain = AnimationCurve.Linear(0f, 0.4f, 1f, 1f);   // base -> tip

    [Header("Sway")]
    [SerializeField] float swayAmount = 4f;         // degrees per segment, sideways drift
    [SerializeField] float swaySpeed = 0.7f;

    [Header("Bell squash")]
    [SerializeField] float bellNarrow = 0.08f;      // bell gets narrower on contraction
    [SerializeField] float bellStretch = 0.05f;     // and a little taller

    class Segment
    {
        public Transform t;
        public Quaternion rest;
        public Vector3 bendAxis;     // bone-local axis that curls the tentacle toward the bell center
        public Vector3 swayAxis;     // bone-local axis that swings it sideways
        public float k;              // 0 at base, 1 at tip
        public int index;
        public float swayPhase;
    }

    readonly List<Segment> segments = new List<Segment>();
    Vector3 bellRestScale;
    float cycle;
    float smoothedSpeed;

    void Awake()
    {
        if (!center) center = transform;
        if (!agent) agent = GetComponentInParent<NavMeshAgent>();
        if (bell) bellRestScale = bell.localScale;

        foreach (var root in tentacleRoots)
        {
            if (!root) continue;

            var chain = new List<Transform>();
            for (Transform t = root; t != null; t = NextRealBone(t)) chain.Add(t);
            if (chain.Count == 0) continue;

            // World-space axes for this tentacle, measured once from the rest pose
            Vector3 along = chain.Count > 1
                ? (chain[1].position - chain[0].position).normalized
                : Vector3.down;

            Vector3 inward = center.position - root.position;
            inward.y = 0f;
            if (inward.sqrMagnitude < 1e-4f) inward = Vector3.Cross(along, Vector3.up);
            if (inward.sqrMagnitude < 1e-4f) inward = Vector3.right;
            inward.Normalize();

            Vector3 bendWorld = Vector3.Cross(along, inward).normalized;   // rotating around this moves the tentacle toward the center
            Vector3 swayWorld = inward;                                     // rotating around this swings it sideways
            float swayOffset = Random.value * Mathf.PI * 2f;

            for (int i = 0; i < chain.Count; i++)
            {
                Transform b = chain[i];
                segments.Add(new Segment
                {
                    t = b,
                    rest = b.localRotation,
                    bendAxis = b.InverseTransformDirection(bendWorld),
                    swayAxis = b.InverseTransformDirection(swayWorld),
                    k = chain.Count > 1 ? (float)i / (chain.Count - 1) : 0f,
                    index = i,
                    swayPhase = swayOffset + i * 0.5f
                });
            }
        }
    }

    // Runs after any Animator, so it always wins
    void LateUpdate()
    {
        float speed01 = agent ? Mathf.Clamp01(agent.velocity.magnitude / Mathf.Max(0.01f, maxSpeed)) : 0f;
        smoothedSpeed = Mathf.Lerp(smoothedSpeed, speed01, Time.deltaTime * 3f);

        float rate = Mathf.Lerp(idlePulseRate, movePulseRate, smoothedSpeed);
        float bend = Mathf.Lerp(idleBend, moveBend, smoothedSpeed);
        cycle += Time.deltaTime * rate;

        if (bell)
        {
            float bp = Pulse(cycle);
            bell.localScale = Vector3.Scale(bellRestScale,
                new Vector3(1f - bellNarrow * bp, 1f + bellStretch * bp, 1f - bellNarrow * bp));
        }

        foreach (var s in segments)
        {
            float p = Pulse(cycle - s.index * delayPerSegment);
            float curl = (p - relaxFlare) * bend * bendAlongChain.Evaluate(s.k);
            float sway = Mathf.Sin(Time.time * swaySpeed + s.swayPhase) * swayAmount * s.k;

            s.t.localRotation = s.rest
                                * Quaternion.AngleAxis(curl, s.bendAxis)
                                * Quaternion.AngleAxis(sway, s.swayAxis);
        }
    }

    // 0..1 pulse: fast contraction, slow relaxation, repeats every cycle
    float Pulse(float phase)
    {
        float f = phase - Mathf.Floor(phase);
        if (f < contractFraction)
            return Mathf.SmoothStep(0f, 1f, f / contractFraction);
        return Mathf.SmoothStep(1f, 0f, (f - contractFraction) / (1f - contractFraction));
    }

    // The next bone down the chain, skipping the "_end" tip markers
    static Transform NextRealBone(Transform t)
    {
        for (int i = 0; i < t.childCount; i++)
        {
            Transform c = t.GetChild(i);
            if (!c.name.EndsWith("_end")) return c;
        }
        return null;
    }
}