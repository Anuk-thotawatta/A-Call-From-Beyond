using UnityEngine;

[RequireComponent(typeof(HarryAI))]
public class HarryNoiseListener : MonoBehaviour
{
    public bool heardSomething;
    public Vector3 lastHeardPosition;

    [SerializeField] Transform ear;                   // empty child at ground level (Y about 1)
    [SerializeField] LayerMask obstacleMask;          // Obstacle
    [SerializeField] float hearingMultiplier = 2.5f;  // Harry hears this many times farther than the noise radius
    [SerializeField] float wallMuffle = 0.8f;         // range multiplier when a wall is in the way (1 = walls ignored)
    [SerializeField] float footstepCooldown = 1f;     // min seconds between footstep reactions
    [SerializeField] float heardFlagDuration = 1f;    // how long heardSomething stays true

    HarryAI ai;
    float nextFootstepTime;
    float clearFlagTime;

    void Awake() => ai = GetComponent<HarryAI>();
    void OnEnable()  { NoiseEvents.OnNoise += HandleNoise; }
    void OnDisable() { NoiseEvents.OnNoise -= HandleNoise; }

    void Update()
    {
        if (heardSomething && Time.time >= clearFlagTime) heardSomething = false;
    }

    void HandleNoise(Vector3 position, float radius, NoiseType type)
    {
        // Cooldown applies to footsteps only, so rocks always work
        if (type == NoiseType.Footstep && Time.time < nextFootstepTime) return;

        Vector3 from = ear ? ear.position : transform.position;

        float range = radius * hearingMultiplier;
        if (Physics.Linecast(from, position + Vector3.up * 0.2f, obstacleMask,
                             QueryTriggerInteraction.Ignore))
            range *= wallMuffle;

        Vector3 flat = position - from;
        flat.y = 0f;
        if (flat.magnitude > range) return;

        // HarryAI decides if it cares (e.g. it ignores footsteps during a rock distraction)
        if (!ai.HearNoise(position, type)) return;

        if (type == NoiseType.Footstep) nextFootstepTime = Time.time + footstepCooldown;

        heardSomething = true;
        lastHeardPosition = position;
        clearFlagTime = Time.time + heardFlagDuration;
        Debug.DrawLine(from, position, Color.cyan, 2f);
    }
}