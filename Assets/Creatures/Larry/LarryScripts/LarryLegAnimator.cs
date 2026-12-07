using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class LarryLegAnimator : MonoBehaviour
{
    [Header("Legs (leave empty to auto-find by name)")]
    public Transform[] groupA;   // front1.L + back1.R
    public Transform[] groupB;   // front1.R + back1.L

    [Header("Motion")]
    [Tooltip("Local axis the bones swing around (forward/back). Try Z, X or Y until it looks right.")]
    public Vector3 swingAxis = new Vector3(0f, 0f, 1f);
    [Tooltip("Second axis for lifting the tentacle off the ground.")]
    public Vector3 liftAxis = new Vector3(1f, 0f, 0f);
    public float swingAngle = 30f;
    public float liftAngle = 20f;
    [Tooltip("Phase delay per child bone, makes the tentacle ripple.")]
    public float segmentLag = 0.6f;
    [Tooltip("Degrees of idle sway when standing still.")]
    public float idleSway = 3f;
    public float blendSpeed = 6f;

    [Header("Cycle rate (cycles per second)")]
    public float minCycleRate = 0.8f;
    public float maxCycleRate = 2.5f;
    [Tooltip("Set this to the fastest speed Larry moves at (his dash speed).")]
    public float maxSpeed = 9f;

    [Header("Dash tuning")]
    [Tooltip("Swing/lift angles are multiplied by this at full speed (1 = no change, 0.6 = calmer dash).")]
    [Range(0.2f, 1.5f)] public float angleScaleAtMaxSpeed = 0.7f;

    [Header("Writhe (while stunned)")]
    [Tooltip("Max thrash angle at the tentacle tips, in degrees.")]
    public float writheAngle = 70f;
    [Tooltip("How fast the tentacles thrash around.")]
    public float writheSpeed = 5f;
    [Tooltip("Fast jittery convulsion on top of the thrashing, in degrees.")]
    public float shudderAngle = 5f;
    public float writheBlendSpeed = 8f;

    [Header("Ground clearance")]
    [Tooltip("Sets the NavMeshAgent Base Offset automatically so the tentacle tips rest on the floor when idle. This overrides the Base Offset you set by hand.")]
    public bool autoGround = true;
    [Tooltip("Extra height of the tips above the floor. Raise it if tips still sink, lower it (or go negative) if he floats.")]
    public float groundClearance = 0f;

    class Leg
    {
        public Transform[] chain;
        public Quaternion[] rest;
        public float phaseOffset;
        public float seed;
    }

    NavMeshAgent agent;
    LarryAI ai;
    Leg[] legs;
    float phase, blend, writheBlend;

    /// <summary>Current walk-cycle phase in radians (used by LarryAI to sync the head bob).</summary>
    public float CyclePhase => phase;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        ai = GetComponent<LarryAI>();
    }

    void Start()
    {
        if (groupA == null || groupA.Length == 0)
            groupA = new[] { FindBone("front1.L"), FindBone("back1.R") };
        if (groupB == null || groupB.Length == 0)
            groupB = new[] { FindBone("front1.R"), FindBone("back1.L") };

        var list = new List<Leg>();
        foreach (var t in groupA) if (t) list.Add(Build(t, 0f));
        foreach (var t in groupB) if (t) list.Add(Build(t, Mathf.PI));
        legs = list.ToArray();

        if (autoGround) ApplyGroundOffset();
    }

    // Straight-hanging tentacles are at their lowest in the rest pose (any swing only raises the tips),
    // so lifting the model until the rest-pose tips touch the floor keeps them from clipping at idle.
    void ApplyGroundOffset()
    {
        if (legs.Length == 0) return;

        float lowest = float.MaxValue;
        foreach (var leg in legs)
        {
            Transform tip = leg.chain[leg.chain.Length - 1];
            lowest = Mathf.Min(lowest, tip.position.y - transform.position.y);
        }
        agent.baseOffset = groundClearance - lowest;
    }

    Transform FindBone(string n)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name == n) return t;
        Debug.LogWarning("LarryLegAnimator: couldn't find bone " + n);
        return null;
    }

    // Walks down the first-child chain so a multi-bone tentacle ripples
    Leg Build(Transform root, float offset)
    {
        var chain = new List<Transform>();
        Transform t = root;
        while (t != null)
        {
            chain.Add(t);
            t = t.childCount > 0 ? t.GetChild(0) : null;
        }

        var leg = new Leg { chain = chain.ToArray(), phaseOffset = offset, seed = Random.value * 100f };
        leg.rest = new Quaternion[leg.chain.Length];
        for (int i = 0; i < leg.chain.Length; i++)
            leg.rest[i] = leg.chain[i].localRotation;
        return leg;
    }

    static float Noise(float x, float y)
    {
        return Mathf.PerlinNoise(x, y) * 2f - 1f;   // -1..1
    }

    void LateUpdate()
    {
        if (legs == null) return;
        float dt = Time.deltaTime;

        float speed = agent.velocity.magnitude;
        float speed01 = Mathf.Clamp01(speed / Mathf.Max(0.01f, maxSpeed));

        // Walk motion fades in by ~2 m/s, fades out when stopped
        float targetBlend = Mathf.Clamp01(speed / 2f);
        blend = Mathf.MoveTowards(blend, targetBlend, blendSpeed * dt);

        // Writhing takes over completely while Larry is stunned
        bool stunned = ai != null && ai.CurrentState == LarryAI.State.Stunned;
        writheBlend = Mathf.MoveTowards(writheBlend, stunned ? 1f : 0f, writheBlendSpeed * dt);
        float walkWeight = 1f - writheBlend;

        // Capped cycle rate: grows with speed but never gets frantic
        float rate = Mathf.Lerp(minCycleRate, maxCycleRate, speed01);
        phase += rate * Mathf.PI * 2f * dt;

        float angleScale = Mathf.Lerp(1f, angleScaleAtMaxSpeed, speed01);
        float idle = Time.time * 1.5f;
        float wt = Time.time * writheSpeed;

        foreach (var leg in legs)
        {
            for (int i = 0; i < leg.chain.Length; i++)
            {
                float p = phase + leg.phaseOffset - i * segmentLag;
                float swing = Mathf.Sin(p) * swingAngle * angleScale * blend;
                float lift = Mathf.Max(0f, Mathf.Cos(p)) * liftAngle * angleScale * blend;
                float sway = Mathf.Sin(idle + leg.phaseOffset - i * 0.5f) * idleSway * (1f - blend);

                swing *= walkWeight;
                lift *= walkWeight;
                sway *= walkWeight;

                float wSwing = 0f, wLift = 0f;
                if (writheBlend > 0.001f)
                {
                    // Tips whip harder than the base
                    float depth = (i + 1f) / leg.chain.Length;
                    float k = writheAngle * depth * writheBlend;
                    wSwing = Noise(wt + i * 0.8f, leg.seed) * k;
                    wLift = Noise(wt * 1.3f + i * 0.8f, leg.seed + 17f) * k;
                    wSwing += Mathf.Sin(Time.time * 45f + leg.seed + i) * shudderAngle * writheBlend;
                }

                leg.chain[i].localRotation = leg.rest[i]
                    * Quaternion.AngleAxis(swing + sway + wSwing, swingAxis)
                    * Quaternion.AngleAxis(lift + wLift, liftAxis);
            }
        }
    }
}
