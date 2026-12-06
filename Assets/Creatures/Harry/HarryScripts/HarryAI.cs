using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(FlyingHover))]
public class HarryAI : MonoBehaviour
{
    public enum State { Patrol, Investigate, Hunt, Search }

    [Header("Speeds")]
    [SerializeField] float patrolSpeed = 3f;
    [SerializeField] float investigateSpeed = 5f;
    [SerializeField] float huntSpeed = 7f;

    [Header("Patrol")]
    [SerializeField] Transform patrolCenter;        // optional: arena center. Empty = where he starts
    [SerializeField] float patrolRadius = 35f;
    [SerializeField] float patrolWaitTime = 1.5f;
    [SerializeField] float minPatrolDistance = 12f; // new patrol points must be at least this far away

    [Header("Investigate (rock)")]
    [SerializeField] float rockLingerTime = 6f;     // the player's window to move
    [SerializeField] float investigateHeight = 4f;   // how low he hovers while checking out a rock

    [Header("Hunt (footsteps)")]
    [SerializeField] float huntHeight = 3f;         // flying height while chasing a noise
    [SerializeField] float diveRange = 8f;          // closer than this to the noise = dive low
    [SerializeField] float huntGrace = 1.5f;        // time at the last noise before he gives up
    [SerializeField] float noiseSnapRadius = 6f;    // how far from the blue a noise can be and still count

    [Header("Search")]
    [SerializeField] float searchDuration = 8f;
    [SerializeField] float searchRadius = 10f;
    [SerializeField] float searchPointWait = 1.5f;

    [Header("Grab")]
    [SerializeField] float grabRadius = 2.5f;       // horizontal distance
    [SerializeField] bool carryPlayer = true;
    [SerializeField] float carryHeight = 10f;
    [SerializeField] float carryDrop = 2.5f;        // how far below Harry the player hangs

    [Header("Debug (read-only)")]
    [SerializeField] State debugState;
    [SerializeField] Vector3 debugDestination;

    public State CurrentState { get; private set; }
    public event System.Action OnCaughtPlayer;

    NavMeshAgent agent;
    FlyingHover hover;
    Transform player;

    Vector3 lastKnownPos, startGroundPos;
    NoiseType lastHeardType;
    float waitTimer, searchTimer, huntTimer;
    bool waiting, caught;

    NavMeshTriangulation tri;
    bool triReady;

    [SerializeField] float edgeMargin = 2f;   // patrol points must be at least this far from walls and cut-outs
    float[] triCumulative;
    float totalArea;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        hover = GetComponent<FlyingHover>();
    }

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p) player = p.transform;

        if (!agent.isOnNavMesh)
        {
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = NavMesh.AllAreas };
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 60f, filter))
                agent.Warp(hit.position);
            else
                Debug.LogError("Harry: no NavMesh for agent type 'Harry' near his start position. Bake with that type and place him on the blue.", this);
        }

        startGroundPos = agent.nextPosition;
        CacheNavMesh();
        EnterPatrol();
    }

    void Update()
    {
        debugState = CurrentState;
        if (!agent.isOnNavMesh) return;
        if (agent.hasPath) debugDestination = agent.destination;

        if (caught) return;

        if (PlayerInGrabRange())
        {
            Grab();
            return;
        }

        switch (CurrentState)
        {
            case State.Patrol: UpdatePatrol(); break;
            case State.Investigate: UpdateInvestigate(); break;
            case State.Hunt: UpdateHunt(); break;
            case State.Search: UpdateSearch(); break;
        }
    }

    // Called by HarryNoiseListener (which handles hearing range and wall muffling)
    public bool HearNoise(Vector3 noisePos, NoiseType type)
    {
        if (caught) return false;

        // A rock distraction can't be overridden by footsteps
        if (type != NoiseType.Rock &&
            CurrentState == State.Investigate && lastHeardType == NoiseType.Rock) return false;

        if (!GoTo(noisePos, out Vector3 onMesh)) return false;

        lastHeardType = type;
        lastKnownPos = onMesh;
        waiting = false;
        huntTimer = 0f;
        agent.isStopped = false;

        if (type == NoiseType.Rock)
        {
            CurrentState = State.Investigate;
            agent.speed = investigateSpeed;
            hover.SetHeight(investigateHeight);
        }
        else
        {
            CurrentState = State.Hunt;
            agent.speed = huntSpeed;
            hover.SetHeight(huntHeight);
        }
        return true;
    }

    void EnterPatrol()
    {
        CurrentState = State.Patrol;
        agent.speed = patrolSpeed;
        agent.isStopped = false;
        waiting = false;
        hover.Hover();
        PickPatrolPoint();
    }

    void EnterSearch(Vector3 center)
    {
        CurrentState = State.Search;
        agent.speed = investigateSpeed;
        agent.isStopped = false;
        searchTimer = searchDuration;
        waiting = false;
        lastKnownPos = center;
        hover.Hover();
        agent.SetDestination(center);
    }

    void UpdatePatrol()
    {
        if (!Arrived()) return;
        if (!waiting) { waiting = true; waitTimer = patrolWaitTime; }
        waitTimer -= Time.deltaTime;
        if (waitTimer <= 0f) { waiting = false; PickPatrolPoint(); }
    }

    void UpdateInvestigate()
    {
        if (!Arrived()) return;
        if (!waiting) { waiting = true; waitTimer = rockLingerTime; }
        waitTimer -= Time.deltaTime;
        if (waitTimer <= 0f) { waiting = false; EnterSearch(lastKnownPos); }
    }

    void UpdateHunt()
    {
        // Dive when close to where the noise came from, climb back otherwise
        hover.SetHeight(Flat(transform.position, lastKnownPos) <= diveRange ? 0f : huntHeight);

        if (!Arrived()) return;
        huntTimer += Time.deltaTime;
        if (huntTimer >= huntGrace) EnterSearch(lastKnownPos);
    }

    void UpdateSearch()
    {
        searchTimer -= Time.deltaTime;
        if (searchTimer <= 0f) { EnterPatrol(); return; }
        if (!Arrived()) return;

        if (!waiting) { waiting = true; waitTimer = searchPointWait; }
        waitTimer -= Time.deltaTime;
        if (waitTimer <= 0f)
        {
            waiting = false;
            if (RandomNavPoint(lastKnownPos, searchRadius, out Vector3 p))
                agent.SetDestination(p);
        }
    }

    // Picks a random point from the NavMesh's own triangles, so it is always on the blue
    void PickPatrolPoint()
    {
        if (!agent.isOnNavMesh) return;
        if (!triReady) CacheNavMesh();
        if (!triReady)
        {
            Debug.LogWarning("Harry: no NavMesh found. Did you bake?", this);
            return;
        }

        Vector3 center = patrolCenter ? patrolCenter.position : startGroundPos;
        Vector3 here = transform.position - Vector3.up * agent.baseOffset;
        var path = new NavMeshPath();
        int outside = 0, tooClose = 0, nearEdge = 0, noPath = 0;

        for (int i = 0; i < 60; i++)
        {
            // Pick a triangle weighted by its area, so big open floors are chosen more often
            int idx = System.Array.BinarySearch(triCumulative, Random.value * totalArea);
            if (idx < 0) idx = ~idx;
            idx = Mathf.Min(idx, triCumulative.Length - 1);
            int t = idx * 3;

            Vector3 a = tri.vertices[tri.indices[t]];
            Vector3 b = tri.vertices[tri.indices[t + 1]];
            Vector3 c = tri.vertices[tri.indices[t + 2]];

            float r1 = Mathf.Sqrt(Random.value);
            float r2 = Random.value;
            Vector3 p = (1f - r1) * a + r1 * (1f - r2) * b + r1 * r2 * c;

            if (Flat(p, center) > patrolRadius) { outside++; continue; }
            if (Flat(p, here) < minPatrolDistance) { tooClose++; continue; }

            if (NavMesh.FindClosestEdge(p, out NavMeshHit edge, NavMesh.AllAreas) && edge.distance < edgeMargin)
            { nearEdge++; continue; }

            if (!agent.CalculatePath(p, path) || path.status != NavMeshPathStatus.PathComplete)
            { noPath++; continue; }

            agent.SetDestination(p);
            return;
        }

        Debug.LogWarning($"Harry: no patrol point. Outside: {outside}, too close: {tooClose}, near edge: {nearEdge}, no path: {noPath}", this);
    }

    void CacheNavMesh()
    {
        tri = NavMesh.CalculateTriangulation();
        int count = tri.indices.Length / 3;
        triReady = count > 0;

        triCumulative = new float[count];
        totalArea = 0f;
        for (int i = 0; i < count; i++)
        {
            Vector3 a = tri.vertices[tri.indices[i * 3]];
            Vector3 b = tri.vertices[tri.indices[i * 3 + 1]];
            Vector3 c = tri.vertices[tri.indices[i * 3 + 2]];
            totalArea += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
            triCumulative[i] = totalArea;
        }
    }

    bool PlayerInGrabRange() =>
        player
        && !SafeZone.IsSafe(player.position)
        && Flat(transform.position, player.position) <= grabRadius;

    void Grab()
    {
        caught = true;
        agent.isStopped = true;
        OnCaughtPlayer?.Invoke();
        if (carryPlayer && player) StartCoroutine(CarryPlayer());
    }

    IEnumerator CarryPlayer()
    {
        // Stop the movement script so it doesn't fight the carry (gravity, input)
        var motor = player.GetComponentInChildren<PlayerMotor>();
        if (!motor) motor = player.GetComponentInParent<PlayerMotor>();
        if (motor) motor.enabled = false;

        var cc = player.GetComponent<CharacterController>();
        var rb = player.GetComponent<Rigidbody>();
        if (rb) rb.isKinematic = true;

        hover.SetHeight(carryHeight);

        while (true)
        {
            Vector3 target = transform.position + Vector3.down * carryDrop;
            Vector3 next = Vector3.Lerp(player.position, target, 8f * Time.deltaTime);

            // Move through the controller so it stays enabled
            if (cc && cc.enabled) cc.Move(next - player.position);
            else player.position = next;

            yield return null;
        }
    }

    // A noise under cover (a hole in the NavMesh) snaps to the nearest edge
    bool GoTo(Vector3 pos, out Vector3 onMesh)
    {
        if (NavMesh.SamplePosition(pos, out NavMeshHit hit, noiseSnapRadius, NavMesh.AllAreas))
        {
            onMesh = hit.position;
            agent.SetDestination(onMesh);
            return true;
        }
        onMesh = pos;
        return false;
    }

    bool Arrived() =>
    agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.5f;

    bool RandomNavPoint(Vector3 center, float radius, out Vector3 result)
    {
        var path = new NavMeshPath();
        for (int i = 0; i < 15; i++)
        {
            Vector2 c = Random.insideUnitCircle * radius;
            Vector3 p = new Vector3(center.x + c.x, center.y, center.z + c.y);

            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 4f, NavMesh.AllAreas) &&
                agent.CalculatePath(hit.position, path) &&
                path.status == NavMeshPathStatus.PathComplete)
            {
                result = hit.position;
                return true;
            }
        }
        result = center;
        return false;
    }

    static float Flat(Vector3 a, Vector3 b) =>
        Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, grabRadius);

        if (Application.isPlaying && agent != null && agent.hasPath)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, agent.destination);
        }
    }
}