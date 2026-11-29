using System.Collections.Generic;
using UnityEngine;

// Put this on the Player (next to PlayerMotor / InputManager).
// The player always has a stone in hand, so there is no inventory or pickup.
public class PlayerThrow : MonoBehaviour
{
    [Header("References")]
    public Camera cam;
    public Rock rockPrefab;
    public LineRenderer trajectoryLine;   // optional aim preview

    [Header("Throw")]
    public float minForce = 6f;           // tap throw
    public float maxForce = 18f;          // fully charged
    public float chargeTime = 1f;         // seconds to full charge
    public float upwardBias = 0.15f;      // slight upward arc added to the aim direction
    public float cooldown = 0.6f;         // time before the next stone is ready

    [Header("Aim preview")]
    public int previewPoints = 40;
    public float previewStep = 0.05f;

    [Header("Hand position")]
    public Vector3 handOffset = new Vector3(0.3f, -0.2f, 0.6f);   // camera-local: x = right, y = up/down, z = forward

    bool aiming;
    float charge;
    float nextThrowTime;
    CharacterController controller;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (trajectoryLine != null) trajectoryLine.enabled = false;
    }

    // ---- called from InputManager ----
    public void BeginAim()
    {
        if (Time.time < nextThrowTime) return;
        aiming = true;
        charge = 0f;
        if (trajectoryLine != null) trajectoryLine.enabled = true;
    }

    public void Release()
    {
        if (!aiming) return;
        aiming = false;
        if (trajectoryLine != null) trajectoryLine.enabled = false;
        Throw();
    }
    // ----------------------------------

    void Update()
    {
        if (!aiming) return;
        charge += Time.deltaTime;
        if (trajectoryLine != null) DrawTrajectory();
    }

    Vector3 SpawnPosition
    {
        get
        {
            Vector3 origin = cam.transform.position;
            Vector3 hand = cam.transform.TransformPoint(handOffset);
            Vector3 toHand = hand - origin;

            // if a wall or the ground is in the way, spawn just in front of it instead of inside it
            if (Physics.Raycast(origin, toHand.normalized, out RaycastHit hit, toHand.magnitude, ~0, QueryTriggerInteraction.Ignore))
                return origin + toHand.normalized * Mathf.Max(0.1f, hit.distance - 0.15f);

            return hand;
        }
    }

    Vector3 LaunchVelocity()
    {
        float force = Mathf.Lerp(minForce, maxForce, Mathf.Clamp01(charge / chargeTime));
        Vector3 dir = (cam.transform.forward + Vector3.up * upwardBias).normalized;
        return dir * force;
    }

    void Throw()
    {
        nextThrowTime = Time.time + cooldown;

        Rock rock = Instantiate(rockPrefab, SpawnPosition, Random.rotation);

        // don't let the rock collide with the player who threw it
        Collider rockCol = rock.GetComponent<Collider>();
        if (controller != null && rockCol != null)
            Physics.IgnoreCollision(rockCol, controller);

        rock.Launch(LaunchVelocity());
    }

    void DrawTrajectory()
    {
        Vector3 start = SpawnPosition;
        Vector3 vel = LaunchVelocity();
        var pts = new List<Vector3> { start };

        for (int i = 1; i < previewPoints; i++)
        {
            float t = i * previewStep;
            Vector3 next = start + vel * t + 0.5f * Physics.gravity * t * t;

            if (Physics.Linecast(pts[pts.Count - 1], next, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            {
                pts.Add(hit.point);
                break;
            }
            pts.Add(next);
        }

        trajectoryLine.positionCount = pts.Count;
        trajectoryLine.SetPositions(pts.ToArray());
    }
}
