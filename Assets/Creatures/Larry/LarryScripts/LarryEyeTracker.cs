using System.Collections.Generic;
using UnityEngine;

public class LarryEyeTracker : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Leave empty to use the main camera (the player's view).")]
    public Transform target;

    [Header("Eye setup")]
    [Tooltip("Optional. Point the eyes radiate out from. If empty, the average eye position is used.")]
    public Transform headCenter;

    [Header("Tracking")]
    public bool tracking = true;
    [Range(0f, 90f)] public float maxAngle = 50f;   // how far an eye can turn from its rest direction
    public float turnSpeed = 10f;                   // higher = snappier

    class Eye
    {
        public Transform bone;
        public Quaternion restLocalRot;   // rest rotation relative to parent
        public Vector3 aimLocal;          // outward direction in the bone's local space
        public Quaternion currentLocal;   // smoothed rotation we apply each frame
    }

    readonly List<Eye> eyes = new List<Eye>();

    void Start()
    {
        if (target == null && Camera.main != null) target = Camera.main.transform;

        // Collect bones named eye1.L, eye1.R ... (skips topeyelid / bottomeyelid / front)
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("eye") && !t.name.Contains("lid"))
            {
                eyes.Add(new Eye { bone = t });
            }
        }

        // Center of the head
        Vector3 center = Vector3.zero;
        if (headCenter != null) center = headCenter.position;
        else
        {
            foreach (var e in eyes) center += e.bone.position;
            if (eyes.Count > 0) center /= eyes.Count;
        }

        // Work out each eye's forward direction automatically
        foreach (var e in eyes)
        {
            Vector3 outwardWorld = (e.bone.position - center).normalized;
            e.aimLocal = e.bone.InverseTransformDirection(outwardWorld);
            e.restLocalRot = e.bone.localRotation;
            e.currentLocal = e.bone.localRotation;
        }

        Debug.Log($"EyeTracker: found {eyes.Count} eyes");
    }

    // LateUpdate so we run after any Animator
    void LateUpdate()
    {
        if (target == null) return;

        float t = 1f - Mathf.Exp(-turnSpeed * Time.deltaTime);

        foreach (var e in eyes)
        {
            Transform parent = e.bone.parent;

            Quaternion restWorld = parent.rotation * e.restLocalRot;
            Vector3 restAim = restWorld * e.aimLocal;

            Quaternion desiredWorld = restWorld;
            if (tracking)
            {
                Vector3 toTarget = (target.position - e.bone.position).normalized;
                Vector3 clamped = Vector3.RotateTowards(restAim, toTarget, maxAngle * Mathf.Deg2Rad, 0f);
                desiredWorld = Quaternion.FromToRotation(restAim, clamped) * restWorld;
            }

            Quaternion desiredLocal = Quaternion.Inverse(parent.rotation) * desiredWorld;
            e.currentLocal = Quaternion.Slerp(e.currentLocal, desiredLocal, t);
            e.bone.localRotation = e.currentLocal;
        }
    }
}