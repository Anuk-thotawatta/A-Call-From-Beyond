using System.Collections.Generic;
using UnityEngine;

public class EyelidController : MonoBehaviour
{
    public enum State { Idle, Alert, Hurt }

    [Header("References")]
    [Tooltip("Optional. Eyes stop tracking the player while hurt.")]
    public LarryEyeTracker eyeTracker;
    [Tooltip("Optional. Assign the player's flashlight Light to detect the beam automatically.")]
    public Light flashlight;
    [Tooltip("Layers that can block the flashlight beam (walls, rocks).")]
    public LayerMask blockingMask = ~0;

    [Header("Lid pose")]
    public bool flipRightSide = false;      // only if you added this earlier
    [Range(0f, 120f)] public float closeAngle = 51.3f;
    [Range(0f, 1f)] public float bottomLidShare = 1f;
    [Range(0f, 1f)] public float idleDroop = 0.3f;
    [Range(-0.5f, 0.5f)] public float alertOpen = 0f;
    public bool invertTop = false;
    public bool invertBottom = false;
    public bool autoFitAngle = true;

    [Header("Idle blinking")]
    public float minBlinkInterval = 1f;
    public float maxBlinkInterval = 5f;
    public float blinkDuration = 0.7f;

    [Header("Flashlight reaction")]
    [Tooltip("Max distance at which the flashlight can stun him. Separate from the Light's own range, so the beam still lights things up far away.")]
    public float stunRange = 8f;
    public float flinchBlinkTime = 0.12f;
    public float stunHold = 1.5f;
    public float trembleAngle = 3f;
    public float closeSpeed = 8f;
    public float openSpeed = 3f;

    [Header("Debug (tick these in Play mode to test)")]
    public bool debugPlayerDetected;
    public bool debugFlashlightHit;

    [Header("External control (set by LarryAI)")]
    public bool canBeHurt = true;   // false = flashlight has no effect
    public bool holdShut;           // true = lids stay closed while idle

    class Lid
    {
        public Transform bone;
        public Quaternion rest;
        public Vector3 axis;
        public float side = 1f;       // only if you added flipRightSide earlier
        public float fitAngle = -1f;  // new: per-lid close angle, -1 = use closeAngle
    }
    class EyePair
    {
        public Transform eye;
        public Lid top, bottom;
        public float baseClosure;
        public float blinkTimer;
        public float blinkT = -1f;
        public float hurtOffset;
        public float seed;
    }

    readonly List<EyePair> pairs = new List<EyePair>();
    State state = State.Idle;
    bool playerDetected, manualHit;
    bool hurtActive;
    float hurtTimer, holdTimer;

    public State CurrentState => state;

    // ---- Call these from your monster AI ----
    public void SetPlayerDetected(bool v) { playerDetected = v; }
    public void SetFlashlightHit(bool v) { manualHit = v; }

    [Tooltip("Optional. Same center you gave EyeTracker (e.g. Bone.001).")]
    public Transform headCenter;

    void Start()
    {
        var lookup = new Dictionary<string, Transform>();
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            lookup[t.name] = t;

        // Head center: assigned transform, or the average of all eye bones
        Vector3 center = Vector3.zero;
        if (headCenter != null) center = headCenter.position;
        else
        {
            int n = 0;
            foreach (var kv in lookup)
            {
                if (kv.Key.StartsWith("eye") && !kv.Key.Contains("lid"))
                {
                    center += kv.Value.position;
                    n++;
                }
            }
            if (n > 0) center /= n;
        }

        foreach (var kv in lookup)
        {
            string name = kv.Key;
            if (!name.StartsWith("topeyelid") || name.EndsWith("_end")) continue;

            string key = name.Substring("topeyelid".Length);   // e.g. "3.L"
            lookup.TryGetValue("eye" + key, out Transform eye);
            lookup.TryGetValue("bottomeyelid" + key, out Transform bottom);

            var pair = new EyePair
            {
                eye = eye,
                blinkTimer = Random.Range(0f, maxBlinkInterval),
                hurtOffset = Random.Range(0f, 0.04f),
                seed = Random.value * 100f
            };
            pair.top = BuildLid(kv.Value, eye, center);
            if (bottom != null) pair.bottom = BuildLid(bottom, eye, center);
            pairs.Add(pair);
        }

        //Debug.Log($"EyelidController: found {pairs.Count} eyelid pairs");
    }

    Lid BuildLid(Transform bone, Transform eye, Vector3 center)
    {
        var lid = new Lid { bone = bone, rest = bone.localRotation, axis = Vector3.right };
        if (eye == null)
        {
            Debug.LogWarning($"EyelidController: no matching eye for {bone.name}");
            return lid;
        }

        Transform tipT = bone.Find(bone.name + "_end");
        Vector3 tip = tipT != null ? tipT.position : bone.position;

        Vector3 eyePos = eye.position;
        Vector3 outward = (eyePos - center).normalized;

        // Where the lid edge sits relative to the eye, flattened onto the eye's surface plane
        Vector3 v = tip - eyePos;
        Vector3 vFlat = v - outward * Vector3.Dot(v, outward);
        if (vFlat.sqrMagnitude < 1e-8f)
        {
            Debug.LogWarning($"EyelidController: {bone.name} tip sits on the eye's axis, can't work out its hinge");
            return lid;
        }

        // Hinge = perpendicular to both the outward direction and the lid's offset
        Vector3 axisWorld = Vector3.Cross(outward, vFlat).normalized;

        // Pick the sign that moves the lid edge toward the eye's center line
        float DistToEyeAxis(Vector3 p)
        {
            Vector3 d = p - eyePos;
            return (d - outward * Vector3.Dot(d, outward)).magnitude;
        }

        Vector3 pivot = bone.position;
        Vector3 swung = pivot + Quaternion.AngleAxis(10f, axisWorld) * (tip - pivot);
        if (DistToEyeAxis(swung) > DistToEyeAxis(tip)) axisWorld = -axisWorld;

        lid.axis = bone.InverseTransformDirection(axisWorld).normalized;

        // Find how far this lid must swing for its edge to reach the eye's center line
        float bestAngle = closeAngle;
        float bestDist = float.MaxValue;
        for (float a = 0f; a <= 150f; a += 1f)
        {
            Vector3 p = pivot + Quaternion.AngleAxis(a, axisWorld) * (tip - pivot);
            float d = DistToEyeAxis(p);
            if (d < bestDist) { bestDist = d; bestAngle = a; }
        }
        lid.fitAngle = bestAngle;
        return lid;
    }

    bool FlashlightHitting()
    {
        if (flashlight == null || !flashlight.enabled || !flashlight.gameObject.activeInHierarchy)
            return false;

        Vector3 center = Vector3.zero;
        int count = 0;
        foreach (var p in pairs)
        {
            if (p.eye == null) continue;
            center += p.eye.position;
            count++;
        }
        if (count == 0) return false;
        center /= count;

        Vector3 from = flashlight.transform.position;
        Vector3 to = center - from;
        float dist = to.magnitude;
        if (dist > Mathf.Min(stunRange, flashlight.range)) return false;

        float halfAngle = flashlight.type == LightType.Spot ? flashlight.spotAngle * 0.5f : 45f;
        if (Vector3.Angle(flashlight.transform.forward, to) > halfAngle) return false;

        // Line of sight: anything that isn't part of the monster blocks the beam
        if (Physics.Raycast(from, to.normalized, out RaycastHit hit, dist, blockingMask,
                            QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.IsChildOf(transform)) return false;
        }
        return true;
    }

    void Update()
    {
        float dt = Time.deltaTime;

        bool lit = canBeHurt && (manualHit || debugFlashlightHit || FlashlightHitting());
        if (lit)
        {
            if (!hurtActive) { hurtActive = true; hurtTimer = 0f; }
            holdTimer = stunHold;
        }
        else if (hurtActive)
        {
            holdTimer -= dt;
            if (holdTimer <= 0f) hurtActive = false;
        }
        if (hurtActive) hurtTimer += dt;

        bool detected = playerDetected || debugPlayerDetected;
        state = hurtActive ? State.Hurt : (detected ? State.Alert : State.Idle);

        if (eyeTracker != null) eyeTracker.tracking = state != State.Hurt;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, stunRange);
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        float flinchTotal = flinchBlinkTime * 2f;

        foreach (var p in pairs)
        {
            // Resting level for this state
            float baseTarget = alertOpen;
            if (state == State.Idle) baseTarget = holdShut ? 1f : idleDroop;
            else if (state == State.Hurt && hurtTimer >= flinchTotal) baseTarget = 1f;

            float speed = baseTarget > p.baseClosure ? closeSpeed : openSpeed;
            p.baseClosure = Mathf.MoveTowards(p.baseClosure, baseTarget, speed * dt);

            float wave = 0f;

            if (state == State.Idle)
            {
                // Random blinks, each eye on its own timer
                p.blinkTimer -= dt;
                if (p.blinkTimer <= 0f && p.blinkT < 0f)
                {
                    p.blinkT = 0f;
                    p.blinkTimer = Random.Range(minBlinkInterval, maxBlinkInterval);
                }
                if (p.blinkT >= 0f)
                {
                    p.blinkT += dt;
                    if (p.blinkT >= blinkDuration) p.blinkT = -1f;
                    else wave = Mathf.Sin(Mathf.PI * p.blinkT / blinkDuration);
                }
            }
            else
            {
                p.blinkT = -1f;
                if (state == State.Hurt)
                {
                    // Two fast blinks, then the lids stay shut (handled by baseClosure)
                    float u = hurtTimer - p.hurtOffset;
                    if (u >= 0f && u < flinchTotal)
                        wave = Mathf.Sin(Mathf.PI * (u % flinchBlinkTime) / flinchBlinkTime);
                }
            }

            float closure = Mathf.Max(p.baseClosure, wave);

            // Squeezed-shut trembling
            float tremble = 0f;
            if (state == State.Hurt && closure > 0.95f)
                tremble = (Mathf.PerlinNoise(Time.time * 18f + p.seed, 0f) - 0.5f) * 2f * trembleAngle;

            ApplyLid(p.top, closure, tremble, invertTop, 1f);
            ApplyLid(p.bottom, closure, tremble, invertBottom, bottomLidShare);
        }
    }

    void ApplyLid(Lid lid, float closure, float tremble, bool invert, float share)
    {
        if (lid == null) return;
        float maxAngle = (autoFitAngle && lid.fitAngle > 0f) ? lid.fitAngle : closeAngle;
        float angle = (maxAngle * closure + tremble) * share * (invert ? -1f : 1f);
        lid.bone.localRotation = lid.rest * Quaternion.AngleAxis(angle, lid.axis);
    }
}