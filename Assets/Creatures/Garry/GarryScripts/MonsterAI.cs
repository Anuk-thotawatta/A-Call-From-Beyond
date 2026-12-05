using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(MonsterVision))]
public class MonsterAI : MonoBehaviour
{
    public enum State { Roam, Investigate, Chase, Search }

    [Header("Speeds (tune against your player's speed)")]
    [SerializeField] float roamSpeed = 1.2f;
    [SerializeField] float investigateSpeed = 2f;
    [SerializeField] float chaseSpeed = 3.5f;

    [Header("Roam")]
    [SerializeField] float roamRadius = 30f;
    [SerializeField] float roamWaitTime = 2f;

    [Header("Chase")]
    [SerializeField] float loseSightGrace = 2f;
    [SerializeField] float catchDistance = 2.5f;

    [Header("Search")]
    [SerializeField] float searchDuration = 10f;
    [SerializeField] float searchRadius = 10f;
    [SerializeField] float searchPointWait = 2f;

    public State CurrentState { get; private set; }
    public event System.Action OnCaughtPlayer;

    NavMeshAgent agent;
    MonsterVision vision;

    Vector3 lastKnownPos;
    float lostTimer, waitTimer, searchTimer;
    bool waiting, caught;

    bool seesPlayerNow;
    NoiseType lastHeardType;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        vision = GetComponent<MonsterVision>();
    }

    void Start() => EnterRoam();

    void Update()
    {
        if (caught) return;

        bool sees = vision.CanSeePlayer(out Vector3 playerPos);
        seesPlayerNow = sees;

        if (sees && CurrentState != State.Chase)
            EnterChase(playerPos);

        switch (CurrentState)
        {
            case State.Roam: UpdateRoam(); break;
            case State.Investigate: UpdateInvestigate(); break;
            case State.Chase: UpdateChase(sees, playerPos); break;
            case State.Search: UpdateSearch(); break;
        }
    }

    // Called by NoiseListener
    public bool HearNoise(Vector3 noisePos, NoiseType type)
    {
        if (caught) return false;

        // Can see the player: rock distractions don't work
        if (type == NoiseType.Rock && seesPlayerNow) return false;

        // Hunting: footsteps are ignored
        if (type == NoiseType.Footstep && CurrentState == State.Chase) return false;

        // Don't let footsteps override an active rock distraction
        if (type == NoiseType.Footstep &&
            CurrentState == State.Investigate && lastHeardType == NoiseType.Rock) return false;

        lastHeardType = type;
        lastKnownPos = noisePos;
        CurrentState = State.Investigate;
        agent.speed = investigateSpeed;
        agent.isStopped = false;
        agent.SetDestination(noisePos);
        return true;
    }

    void EnterRoam()
    {
        CurrentState = State.Roam;
        agent.speed = roamSpeed;
        agent.isStopped = false;
        waiting = false;
        PickRoamPoint();
    }

    void EnterChase(Vector3 pos)
    {
        CurrentState = State.Chase;
        agent.speed = chaseSpeed;
        agent.isStopped = false;
        lostTimer = 0f;
        lastKnownPos = pos;
    }

    void EnterSearch(Vector3 center)
    {
        CurrentState = State.Search;
        agent.speed = investigateSpeed;
        agent.isStopped = false;
        searchTimer = searchDuration;
        waiting = false;
        lastKnownPos = center;
        agent.SetDestination(center);
    }

    void UpdateRoam()
    {
        if (!Arrived()) return;
        if (!waiting) { waiting = true; waitTimer = roamWaitTime; }
        waitTimer -= Time.deltaTime;
        if (waitTimer <= 0f) { waiting = false; PickRoamPoint(); }
    }

    void UpdateInvestigate()
    {
        if (Arrived()) EnterSearch(lastKnownPos);
    }

    void UpdateChase(bool sees, Vector3 playerPos)
    {
        if (sees)
        {
            lostTimer = 0f;
            lastKnownPos = playerPos;
            agent.SetDestination(playerPos);

            if (Vector3.Distance(transform.position, playerPos) <= catchDistance)
            {
                caught = true;
                agent.isStopped = true;
                OnCaughtPlayer?.Invoke();
            }
        }
        else
        {
            lostTimer += Time.deltaTime;
            agent.SetDestination(lastKnownPos);
            if (lostTimer >= loseSightGrace && Arrived())
                EnterSearch(lastKnownPos);
        }
    }

    void UpdateSearch()
    {
        searchTimer -= Time.deltaTime;
        if (searchTimer <= 0f) { EnterRoam(); return; }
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

    void PickRoamPoint()
    {
        if (RandomNavPoint(transform.position, roamRadius, out Vector3 p))
            agent.SetDestination(p);
    }

    bool Arrived() =>
        !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f;

    bool RandomNavPoint(Vector3 center, float radius, out Vector3 result)
    {
        var path = new NavMeshPath();
        for (int i = 0; i < 15; i++)
        {
            Vector2 c = Random.insideUnitCircle * radius;
            Vector3 p = new Vector3(center.x + c.x, center.y, center.z + c.y);

            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 2f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(transform.position, hit.position, NavMesh.AllAreas, path) &&
                path.status == NavMeshPathStatus.PathComplete)
            {
                result = hit.position;
                return true;
            }
        }
        result = center;
        return false;
    }
}