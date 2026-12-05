using UnityEngine;

public class MonsterVision : MonoBehaviour
{
    [SerializeField] Transform eye;
    [SerializeField] float viewDistance = 25f;
    [Range(10, 360)] [SerializeField] float viewAngle = 90f;
    [SerializeField] LayerMask obstacleMask;               // set to Obstacle
    [SerializeField] Vector3 targetOffset = new Vector3(0, 1.4f, 0);

    Transform player;

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p) player = p.transform;
        if (!eye) eye = transform;
    }

    public bool CanSeePlayer(out Vector3 playerPos)
    {
        playerPos = Vector3.zero;
        if (!player) return false;

        Vector3 targetPoint = player.position + targetOffset;
        Vector3 toTarget = targetPoint - eye.position;

        if (toTarget.magnitude > viewDistance) return false;
        if (Vector3.Angle(eye.forward, toTarget) > viewAngle * 0.5f) return false;
        if (Physics.Linecast(eye.position, targetPoint, obstacleMask,
                             QueryTriggerInteraction.Ignore)) return false;

        playerPos = player.position;
        return true;
    }

    void OnDrawGizmosSelected()
    {
        Transform e = eye ? eye : transform;
        Gizmos.color = Color.yellow;
        Vector3 l = Quaternion.Euler(0, -viewAngle * 0.5f, 0) * e.forward;
        Vector3 r = Quaternion.Euler(0,  viewAngle * 0.5f, 0) * e.forward;
        Gizmos.DrawRay(e.position, l * viewDistance);
        Gizmos.DrawRay(e.position, r * viewDistance);
        Gizmos.DrawWireSphere(e.position, 0.2f);
    }
}