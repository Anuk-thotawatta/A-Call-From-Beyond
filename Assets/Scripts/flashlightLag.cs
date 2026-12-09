using UnityEngine;

// Put this on the flashlight object (the Spot Light, or its holder).
// It must be a child of the player camera. The light then trails behind
// when you turn and catches up when you stop.
public class FlashlightLag : MonoBehaviour
{
    [Header("Rotation Lag")]
    [Tooltip("Lower = more lag / floatier. Higher = snappier. Try 8-14.")]
    public float followSpeed = 10f;
    [Tooltip("The light can never fall further behind than this many degrees.")]
    public float maxLagAngle = 12f;

    [Header("Sway (optional)")]
    [Tooltip("Slides the light a little opposite to your turn. 0 = off.")]
    public float positionSway = 0f;
    public float swayReturnSpeed = 8f;

    Quaternion localRot;
    Vector3 localPos;
    Quaternion lastParentRot;
    Vector3 swayOffset;

    void Awake()
    {
        localRot = transform.localRotation;
        localPos = transform.localPosition;
    }

    void OnEnable()
    {
        // Start aligned so it never swings in from a random angle
        if (transform.parent != null)
        {
            transform.rotation = transform.parent.rotation * localRot;
            lastParentRot = transform.parent.rotation;
        }
        swayOffset = Vector3.zero;
    }

    void LateUpdate()
    {
        var parent = transform.parent;
        if (parent == null) return;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;   // paused

        // Where the light would point with no lag
        Quaternion target = parent.rotation * localRot;

        // Frame-rate independent smoothing
        float k = 1f - Mathf.Exp(-followSpeed * dt);
        Quaternion rot = Quaternion.Slerp(transform.rotation, target, k);

        // Hard limit on how far behind it can get
        float angle = Quaternion.Angle(rot, target);
        if (angle > maxLagAngle)
            rot = Quaternion.Slerp(target, rot, maxLagAngle / angle);

        transform.rotation = rot;

        // Optional position sway, based on how fast the camera turned this frame
        if (positionSway > 0f)
        {
            Quaternion delta = Quaternion.Inverse(lastParentRot) * parent.rotation;
            Vector3 e = delta.eulerAngles;
            float yaw = Mathf.DeltaAngle(0f, e.y);
            float pitch = Mathf.DeltaAngle(0f, e.x);
            swayOffset += new Vector3(-yaw, pitch, 0f) * (positionSway * 0.01f);
            swayOffset = Vector3.Lerp(swayOffset, Vector3.zero, 1f - Mathf.Exp(-swayReturnSpeed * dt));
            transform.localPosition = localPos + swayOffset;
        }
        lastParentRot = parent.rotation;
    }
}