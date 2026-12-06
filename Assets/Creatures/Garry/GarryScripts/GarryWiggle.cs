using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class TentacleWiggle : MonoBehaviour
{
    [Header("References")]
    [SerializeField] NavMeshAgent agent;               // on Garry(AI)
    [SerializeField] Transform[] tentacleRoots;        // first bone of each tentacle (1_1.L, 1_1.R, 2_1.L ...)

    [Header("Wiggle")]
    [SerializeField] Vector3 axis = new Vector3(0, 0, 1);  // local rotation axis; change if it bends the wrong way
    [SerializeField] float idleAmplitude = 8f;             // degrees per segment
    [SerializeField] float moveAmplitude = 20f;
    [SerializeField] float idleFrequency = 1f;
    [SerializeField] float moveFrequency = 3f;
    [SerializeField] float phasePerSegment = 0.6f;         // wave travelling down the tentacle
    [SerializeField] float maxSpeed = 6f;                  // match your Chase Speed

    class Segment
    {
        public Transform t;
        public Quaternion rest;
        public float phase;
    }

    readonly List<Segment> segments = new List<Segment>();
    float time;
    float smoothedSpeed;

    void Awake()
    {
        // Physics would fight the wiggle, so make the tentacles kinematic
        foreach (var rb in GetComponentsInChildren<Rigidbody>())
            rb.isKinematic = true;

        foreach (var root in tentacleRoots)
        {
            if (!root) continue;
            float offset = Random.value * Mathf.PI * 2f;   // each tentacle moves out of sync
            Transform t = root;
            int i = 0;
            while (t != null)
            {
                segments.Add(new Segment { t = t, rest = t.localRotation, phase = offset + i * phasePerSegment });
                t = t.childCount > 0 ? t.GetChild(0) : null;
                i++;
            }
        }
    }

    void LateUpdate()
    {
        float speed01 = agent ? Mathf.Clamp01(agent.velocity.magnitude / maxSpeed) : 0f;
        smoothedSpeed = Mathf.Lerp(smoothedSpeed, speed01, Time.deltaTime * 4f);

        float amp  = Mathf.Lerp(idleAmplitude, moveAmplitude, smoothedSpeed);
        float freq = Mathf.Lerp(idleFrequency, moveFrequency, smoothedSpeed);
        time += Time.deltaTime * freq;

        foreach (var s in segments)
        {
            float angle = Mathf.Sin(time + s.phase) * amp;
            s.t.localRotation = s.rest * Quaternion.Euler(axis * angle);
        }
    }
}