using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(GarryAI))]
public class GarryAnimator : MonoBehaviour
{
    [SerializeField] Animator animator;          // on Garry's model (child object)
    [SerializeField] float speedDampTime = 0.1f;

    static readonly int SpeedHash  = Animator.StringToHash("Speed");
    static readonly int DetectHash = Animator.StringToHash("Detect");
    static readonly int CaughtHash = Animator.StringToHash("Caught");

    NavMeshAgent agent;
    GarryAI ai;
    GarryAI.State prevState;
    bool caught;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        ai = GetComponent<GarryAI>();
        if (!animator) animator = GetComponentInChildren<Animator>();
    }

    void Start() => prevState = ai.CurrentState;

    void OnEnable()  => ai.OnCaughtPlayer += HandleCaught;
    void OnDisable() => ai.OnCaughtPlayer -= HandleCaught;

    void Update()
    {
        if (caught) return;

        // Locomotion blend: idle -> walk -> run, driven by real agent speed
        animator.SetFloat(SpeedHash, agent.velocity.magnitude, speedDampTime, Time.deltaTime);

        // Detect: once, when entering Chase
        var state = ai.CurrentState;
        if (state == GarryAI.State.Chase && prevState != GarryAI.State.Chase)
            animator.SetTrigger(DetectHash);
        prevState = state;
    }

    void HandleCaught()
    {
        caught = true;
        animator.SetFloat(SpeedHash, 0f);
        animator.SetTrigger(CaughtHash);
    }
}