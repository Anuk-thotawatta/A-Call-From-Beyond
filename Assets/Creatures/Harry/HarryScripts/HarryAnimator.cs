using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(HarryAI))]
public class HarryAnimator : MonoBehaviour
{
    [SerializeField] Animator animator;          // on Harry's model (child object)
    [SerializeField] float speedDampTime = 0.1f;

    static readonly int SpeedHash  = Animator.StringToHash("Speed");
    static readonly int AlertHash  = Animator.StringToHash("Alert");
    static readonly int CaughtHash = Animator.StringToHash("Caught");

    NavMeshAgent agent;
    HarryAI ai;
    HarryAI.State prevState;
    bool caught;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        ai = GetComponent<HarryAI>();
        if (!animator) animator = GetComponentInChildren<Animator>();
    }

    void Start() => prevState = ai.CurrentState;

    void OnEnable()  => ai.OnCaughtPlayer += HandleCaught;
    void OnDisable() => ai.OnCaughtPlayer -= HandleCaught;

    void Update()
    {
        if (caught || !animator) return;

        // Locomotion blend: hover -> glide -> fast flap, driven by real agent speed
        animator.SetFloat(SpeedHash, agent.velocity.magnitude, speedDampTime, Time.deltaTime);

        // Alert: once, when he starts reacting to a noise (hunt or investigate) from a calm state
        var state = ai.CurrentState;
        bool reacting = state == HarryAI.State.Hunt || state == HarryAI.State.Investigate;
        bool wasCalm  = prevState == HarryAI.State.Patrol || prevState == HarryAI.State.Search;
        if (reacting && wasCalm) animator.SetTrigger(AlertHash);
        prevState = state;
    }

    void HandleCaught()
    {
        caught = true;
        if (!animator) return;
        animator.SetFloat(SpeedHash, 0f);
        animator.SetTrigger(CaughtHash);
    }
}