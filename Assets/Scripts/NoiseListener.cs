using UnityEngine;

[RequireComponent(typeof(MonsterAI))]
public class NoiseListener : MonoBehaviour
{
    public bool heardSomething;
    public Vector3 lastHeardPosition;

    [SerializeField] Transform ear;                 // assign the Eye object
    [SerializeField] LayerMask obstacleMask;        // Obstacle
    [SerializeField] float wallMuffle = 0.5f;       // range multiplier when a wall is in the way
    [SerializeField] float footstepCooldown = 2.5f; // min seconds between footstep reactions
    [SerializeField] float heardFlagDuration = 1f;  // how long heardSomething stays true

    MonsterAI ai;
    float nextFootstepTime;
    float clearFlagTime;

    void Awake() => ai = GetComponent<MonsterAI>();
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

        Vector3 from = ear ? ear.position : transform.position + Vector3.up;

        float range = radius;
        if (Physics.Linecast(from, position + Vector3.up * 0.2f, obstacleMask,
                             QueryTriggerInteraction.Ignore))
            range *= wallMuffle;

        Vector3 flat = position - from;
        flat.y = 0f;
        if (flat.magnitude > range) return;

        // The AI decides if it cares (e.g. it ignores rocks while it can see you)
        if (!ai.HearNoise(position, type)) return;

        if (type == NoiseType.Footstep) nextFootstepTime = Time.time + footstepCooldown;

        heardSomething = true;
        lastHeardPosition = position;
        clearFlagTime = Time.time + heardFlagDuration;
        Debug.DrawLine(from, position, Color.yellow, 2f);
    }
}