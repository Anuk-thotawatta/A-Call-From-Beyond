using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class FlyingHover : MonoBehaviour
{
    [SerializeField] float hoverHeight = 6f;
    [SerializeField] float minHeight = 1f;      // lowest his pivot may go (about half his body height)
    [SerializeField] float bobAmount = 0.5f;
    [SerializeField] float bobSpeed = 1.2f;
    [SerializeField] float climbSpeed = 4f;

    NavMeshAgent agent;
    float targetHeight;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        targetHeight = hoverHeight;
        agent.baseOffset = hoverHeight;
    }

    void Update()
    {
        // Bob fades out as he gets low, so he never dips into the floor
        float lowFactor = Mathf.InverseLerp(minHeight, minHeight + 2f, targetHeight);
        float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmount * lowFactor;

        float desired = Mathf.Max(minHeight, targetHeight + bob);
        agent.baseOffset = Mathf.MoveTowards(agent.baseOffset, desired, climbSpeed * Time.deltaTime);
    }

    // Call SetHeight(0f) to dive at the player, SetHeight(hoverHeight) to climb back
    public void SetHeight(float h) => targetHeight = Mathf.Max(minHeight, h);
    public void Hover() => targetHeight = hoverHeight;
}