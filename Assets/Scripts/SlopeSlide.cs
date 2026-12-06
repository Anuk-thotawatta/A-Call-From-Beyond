using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class SlopeSlide : MonoBehaviour
{
    [SerializeField] float maxSlope = 35f;          // match the controller's Slope Limit
    [SerializeField] float slideSpeed = 8f;         // keep this above your sprint speed
    [SerializeField] LayerMask groundMask = ~0;

    public bool IsSliding { get; private set; }

    CharacterController cc;

    void Awake() => cc = GetComponent<CharacterController>();

    void Update()
    {
        IsSliding = false;

        Vector3 origin = transform.position + cc.center;
        float reach = cc.height * 0.5f + 0.3f;

        if (!Physics.SphereCast(origin, cc.radius * 0.9f, Vector3.down, out RaycastHit hit,
                                reach, groundMask, QueryTriggerInteraction.Ignore))
            return;

        if (Vector3.Angle(hit.normal, Vector3.up) <= maxSlope) return;

        IsSliding = true;
        Vector3 downhill = Vector3.ProjectOnPlane(Vector3.down, hit.normal).normalized;
        cc.Move(downhill * slideSpeed * Time.deltaTime);
    }
}