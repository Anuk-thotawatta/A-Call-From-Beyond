using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class FlyingHover : MonoBehaviour
{
    [SerializeField, Range(0.5f, 30f)] float hoverHeight = 8f;
    [SerializeField] float minHeight = 3f;          // lowest his pivot may go
    [SerializeField] float bobAmount = 0.3f;
    [SerializeField] float bobSpeed = 2f;
    [SerializeField] float climbSpeed = 3f;         // rising back up
    [SerializeField] float diveSpeed = 10f;         // dropping toward a noise

    NavMeshAgent agent;
    float targetHeight;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        hoverHeight = Mathf.Max(hoverHeight, minHeight);
        targetHeight = hoverHeight;
        agent.baseOffset = hoverHeight;
    }

    void Update()
    {
        // Bob fades out as he gets low, so he never dips into the floor
        float lowFactor = Mathf.InverseLerp(minHeight, minHeight + 2f, targetHeight);
        float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmount * lowFactor;

        float desired = Mathf.Max(minHeight, targetHeight + bob);
        float rate = desired < agent.baseOffset ? diveSpeed : climbSpeed;
        agent.baseOffset = Mathf.MoveTowards(agent.baseOffset, desired, rate * Time.deltaTime);
    }

    // Call SetHeight(0f) to dive at the player, Hover() to climb back
    public void SetHeight(float h) => targetHeight = Mathf.Max(minHeight, h);
    public void Hover() => targetHeight = Mathf.Max(minHeight, hoverHeight);
}