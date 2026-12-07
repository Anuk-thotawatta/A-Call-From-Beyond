using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

[DefaultExecutionOrder(-10)]   // runs its LateUpdate before EyeTracker, so the eyes aim at the tilted head
[RequireComponent(typeof(NavMeshAgent))]
public class LarryAI : MonoBehaviour
{
    public enum State { Roam, Dash, Stunned, Flee, Caught }

    [Header("References")]
    public Transform player;
    [Tooltip("Sight-line target. Use the player's camera so crouching behind cover works. Empty = Main Camera.")]
    public Transform playerEyes;
    [Tooltip("Where Larry sees from. Empty = root position + 1.2 up.")]
    public Transform eyePoint;
    public EyelidController eyelids;

    [Header("Detection")]
    public float viewRadius = 25f;
    [Tooltip("Walls, rocks and cover only. Exclude the Player and Larry's own layers.")]
    public LayerMask obstacleMask;
    public float detectionCooldown = 3f;

    [Header("Roam")]
    public float roamRadius = 20f;
    public float roamSpeed = 2f;
    public Vector2 pauseRange = new Vector2(1f, 3f);
    public Transform roamCenter;

    [Header("Dash")]
    public float dashSpeed = 9f;
    public float dashAcceleration = 40f;
    public float catchDistance = 1.5f;
    public float giveUpTime = 2f;

    [Header("Eyes (while charging)")]
    [Tooltip("Eyes stay shut and flashlight-proof while the player is farther than this. They open once you're this close.")]
    public float eyesOpenDistance = 7f;
    [Tooltip("If true, the eyes shut again when you get farther than Open Distance + Margin.")]
    public bool eyesCloseWhenFar = true;
    public float eyesCloseMargin = 2f;

    [Header("Head tilt (while charging)")]
    [Tooltip("Empty = auto-finds Bone.001")]
    public Transform headBone;
    [Tooltip("Degrees. If he tilts away from you instead of toward you, make this negative.")]
    public float tiltAngle = 25f;
    public float tiltSpeed = 4f;            // how fast the tilt blends in and out

    [Header("Head bob (always on)")]
    [Tooltip("World-unit height of the bob while standing still (slow breathing bob).")]
    public float idleBobHeight = 0.03f;
    [Tooltip("World-unit height of the bob while walking. Bobs twice per leg cycle, in step with the legs.")]
    public float walkBobHeight = 0.08f;
    [Tooltip("Breathing bobs per second while standing still.")]
    public float idleBobRate = 0.6f;

    [Header("Stun")]
    [Tooltip("How long he writhes before running. Holding the flashlight on him doesn't extend it.")]
    public float stunDuration = 2f;

    [Header("Flee (after being stunned)")]
    public float fleeDuration = 3f;
    public float fleeSpeed = 7f;
    public float fleeAcceleration = 30f;
    [Tooltip("How far away from you he aims each time he picks a flee point.")]
    public float fleeDistance = 15f;
    public float fleeRepathInterval = 0.5f;

    [Header("Events")]
    public UnityEvent onScreech;
    public UnityEvent onPlayerCaught;

    public State CurrentState => state;
    public event System.Action OnCaughtPlayer;   // LarryAudio and LarryCatchHandler listen to this

    NavMeshAgent agent;
    State state;
    Vector3 homePos, lastKnown;
    float roamAccel, roamAngular;
    float timer, lostTimer, ignoreUntil;
    float fleeTimer, repathTimer;
    bool waiting, eyesOpened;
    Quaternion headRest;
    float tiltWeight;
    NavMeshPath fleePath;
    LarryLegAnimator legs;
    Vector3 headRestPos;
    float idleBobPhase;

    // Directions tried when picking a flee point: straight away first, then fanning out
    static readonly float[] fleeAngles = { 0f, 25f, -25f, 50f, -50f, 80f, -80f, 110f, -110f, 150f, -150f, 180f };

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        roamAccel = agent.acceleration;
        roamAngular = agent.angularSpeed;
        fleePath = new NavMeshPath();
        legs = GetComponent<LarryLegAnimator>();
    }

    void Start()
    {
        homePos = roamCenter != null ? roamCenter.position : transform.position;
        if (playerEyes == null && Camera.main != null) playerEyes = Camera.main.transform;

        if (headBone == null)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (t.name == "Bone.001") { headBone = t; break; }
        }
        if (headBone != null)
        {
            headRest = headBone.localRotation;
            headRestPos = headBone.localPosition;
        }

        EnterRoam();
    }

    void Update()
    {
        if (state == State.Caught) return;

        bool stunned = eyelids != null && eyelids.CurrentState == EyelidController.State.Hurt;
        if (stunned && state != State.Stunned && state != State.Flee) EnterStunned();

        switch (state)
        {
            case State.Roam:    UpdateRoam();           break;
            case State.Dash:    UpdateDash();           break;
            case State.Stunned: UpdateStunned(stunned); break;
            case State.Flee:    UpdateFlee();           break;
        }
    }

    // Runs in LateUpdate so it lands after any animation
    void LateUpdate()
    {
        if (headBone == null) return;

        // ---- Head bob (always on) ----
        // Only ever lifts the body from its rest position, so the tentacle tips never sink into the floor.
        float walkBlend = Mathf.Clamp01(agent.velocity.magnitude / 2f);
        idleBobPhase += idleBobRate * Mathf.PI * 2f * Time.deltaTime;
        float idleWave = Mathf.Sin(idleBobPhase);
        // Two bobs per leg cycle (one per diagonal step), synced to the leg animator when present
        float stepWave = legs != null ? Mathf.Cos(legs.CyclePhase * 2f) : idleWave;
        float wave = Mathf.Lerp(idleWave, stepWave, walkBlend);
        float height = Mathf.Lerp(idleBobHeight, walkBobHeight, walkBlend);
        float bob = height * (0.5f + 0.5f * wave);
        headBone.localPosition = headRestPos + headBone.parent.InverseTransformVector(Vector3.up * bob);

        // ---- Head tilt ----
        float target = (state == State.Dash && player != null) ? 1f : 0f;
        tiltWeight = Mathf.MoveTowards(tiltWeight, target, tiltSpeed * Time.deltaTime);

        // Assumes the head bone isn't animated. Reset to rest, then add the tilt on top.
        headBone.localRotation = headRest;
        if (tiltWeight <= 0.001f || player == null) return;

        Vector3 toPlayer = player.position - headBone.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.001f) return;

        // Horizontal axis perpendicular to the player direction: positive angle leans the top toward the player
        Vector3 axis = Vector3.Cross(Vector3.up, toPlayer.normalized);
        headBone.rotation = Quaternion.AngleAxis(tiltAngle * tiltWeight, axis) * headBone.rotation;
    }

    // ---------- Sight ----------
    bool CanSeePlayer()
    {
        if (player == null || playerEyes == null) return false;

        Vector3 from = eyePoint != null ? eyePoint.position : transform.position + Vector3.up * 1.2f;
        Vector3 to = playerEyes.position;

        if ((to - from).sqrMagnitude > viewRadius * viewRadius) return false;
        return !Physics.Linecast(from, to, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    bool Arrived()
    {
        return !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f;
    }

    // ---------- Roam ----------
    void EnterRoam()
    {
        state = State.Roam;
        agent.isStopped = false;
        agent.updateRotation = true;
        agent.speed = roamSpeed;
        agent.acceleration = roamAccel;
        agent.angularSpeed = roamAngular;

        if (eyelids != null)
        {
            eyelids.SetPlayerDetected(false);
            eyelids.holdShut = false;
            eyelids.canBeHurt = true;
        }
        waiting = false;
        PickRoamPoint();
    }

    void PickRoamPoint()
    {
        for (int i = 0; i < 12; i++)
        {
            Vector3 p = homePos + Random.insideUnitSphere * roamRadius;
            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 4f, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
                return;
            }
        }
    }

    void UpdateRoam()
    {
        // Bumping into him while he roams is also fatal
        if (player != null && Vector3.Distance(transform.position, player.position) <= catchDistance)
        {
            EnterCaught();
            return;
        }
        if (Time.time >= ignoreUntil && CanSeePlayer())
        {
            EnterDash();
            return;
        }

        if (waiting)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f) { waiting = false; PickRoamPoint(); }
        }
        else if (Arrived())
        {
            waiting = true;
            timer = Random.Range(pauseRange.x, pauseRange.y);
        }
    }

    // ---------- Dash ----------
    void EnterDash()
    {
        state = State.Dash;
        lostTimer = 0f;
        lastKnown = player.position;

        agent.isStopped = false;
        agent.updateRotation = true;
        agent.speed = dashSpeed;
        agent.acceleration = dashAcceleration;
        agent.angularSpeed = 720f;
        agent.SetDestination(lastKnown);

        // Eyes shut and flashlight-proof unless the player is already close
        SetEyesOpen(Vector3.Distance(transform.position, player.position) <= eyesOpenDistance);

        onScreech.Invoke();
    }

    void UpdateDash()
    {
        // Eyes depend on how close the player is
        float dist = Vector3.Distance(transform.position, player.position);
        if (!eyesOpened && dist <= eyesOpenDistance)
            SetEyesOpen(true);
        else if (eyesOpened && eyesCloseWhenFar && dist > eyesOpenDistance + eyesCloseMargin)
            SetEyesOpen(false);

        bool sees = CanSeePlayer();
        if (sees)
        {
            lastKnown = player.position;
            lostTimer = 0f;
        }
        else lostTimer += Time.deltaTime;

        agent.SetDestination(lastKnown);

        if (sees && dist <= catchDistance)
        {
            EnterCaught();
            return;
        }

        if ((!sees && Arrived()) || lostTimer > giveUpTime)
            EnterRoam();
    }

    void SetEyesOpen(bool open)
    {
        eyesOpened = open;
        if (eyelids == null) return;
        eyelids.holdShut = !open;          // shut while the player is far away
        eyelids.canBeHurt = open;          // flashlight only works with eyes open
        eyelids.SetPlayerDetected(open);   // open = lids fully open
    }

    // ---------- Stunned ----------
    void EnterStunned()
    {
        state = State.Stunned;
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        agent.updateRotation = false;
        timer = stunDuration;
    }

    void UpdateStunned(bool stillHurt)
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            if (player != null) EnterFlee();
            else EnterRoam();
        }
    }

    // ---------- Flee ----------
    void EnterFlee()
    {
        state = State.Flee;
        fleeTimer = fleeDuration;
        repathTimer = 0f;
        ignoreUntil = Time.time + fleeDuration + detectionCooldown;

        agent.isStopped = false;
        agent.updateRotation = true;
        agent.speed = fleeSpeed;
        agent.acceleration = fleeAcceleration;
        agent.angularSpeed = 540f;

        if (eyelids != null)
        {
            eyelids.SetPlayerDetected(false);
            eyelids.holdShut = true;      // eyes stay closed for the whole flee
            eyelids.canBeHurt = false;    // flashlight does nothing
        }
        PickFleePoint();
    }

    void UpdateFlee()
    {
        fleeTimer -= Time.deltaTime;
        if (fleeTimer <= 0f)
        {
            EnterRoam();
            return;
        }

        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f || Arrived())
        {
            PickFleePoint();
            repathTimer = fleeRepathInterval;
        }
    }

    void PickFleePoint()
    {
        if (player == null) { PickRoamPoint(); return; }

        Vector3 away = transform.position - player.position;
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = -transform.forward;
        away.Normalize();

        float currentDist = Vector3.Distance(transform.position, player.position);

        foreach (float a in fleeAngles)
        {
            Vector3 dir = Quaternion.AngleAxis(a, Vector3.up) * away;
            Vector3 p = transform.position + dir * fleeDistance;

            if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 4f, NavMesh.AllAreas)) continue;
            // Only run toward spots that are actually farther from the player
            if (Vector3.Distance(hit.position, player.position) <= currentDist) continue;
            if (!agent.CalculatePath(hit.position, fleePath)) continue;
            if (fleePath.status != NavMeshPathStatus.PathComplete) continue;

            agent.SetPath(fleePath);
            return;
        }

        PickRoamPoint();   // cornered: just wander
    }

    // ---------- Caught ----------
    void EnterCaught()
    {
        state = State.Caught;
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        onPlayerCaught.Invoke();
        OnCaughtPlayer?.Invoke();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, viewRadius);
        Gizmos.color = Color.yellow;
        Vector3 c = roamCenter != null ? roamCenter.position : (Application.isPlaying ? homePos : transform.position);
        Gizmos.DrawWireSphere(c, roamRadius);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, eyesOpenDistance);
    }
}