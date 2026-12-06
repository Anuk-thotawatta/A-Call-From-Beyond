using UnityEngine;

public class TrapDoor : MonoBehaviour
{
    [Header("What moves")]
    [SerializeField] Transform target;             // the door/platform. Empty = this object
    [SerializeField] Vector3 moveOffset = new Vector3(0f, 4f, 0f);   // how far it moves, in world units
    [SerializeField] float speed = 2f;             // units per second
    [SerializeField] float delay = 0f;             // seconds to wait after the player enters

    [Header("Behaviour")]
    [SerializeField] bool oneShot = true;          // false = moves back when the player leaves
    [SerializeField] AudioSource moveSound;        // optional, plays while it moves

    Vector3 closedPos, openPos;
    bool triggered;
    float startTime;

    void Awake()
    {
        if (!target) target = transform;
        closedPos = target.position;
        openPos = closedPos + moveOffset;
    }

    void Reset()
    {
        // Make the collider on this object a trigger when the script is first added
        var c = GetComponent<Collider>();
        if (c) c.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerSanity>() == null) return;
        if (triggered && oneShot) return;

        triggered = true;
        startTime = Time.time + delay;
    }

    void OnTriggerExit(Collider other)
    {
        if (oneShot) return;
        if (other.GetComponentInParent<PlayerSanity>() == null) return;

        triggered = false;
    }

    void Update()
    {
        Vector3 goal = (triggered && Time.time >= startTime) ? openPos : closedPos;
        Vector3 next = Vector3.MoveTowards(target.position, goal, speed * Time.deltaTime);

        bool moving = (next - target.position).sqrMagnitude > 0.000001f;
        target.position = next;

        if (moveSound)
        {
            if (moving && !moveSound.isPlaying) moveSound.Play();
            else if (!moving && moveSound.isPlaying) moveSound.Stop();
        }
    }
}