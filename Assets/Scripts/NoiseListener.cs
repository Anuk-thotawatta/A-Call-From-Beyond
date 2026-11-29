using UnityEngine;

// Example listener. Put it on a monster. Your monster AI can read
// heardSomething / lastHeardPosition and walk to the sound.
public class NoiseListener : MonoBehaviour
{
    public bool heardSomething;
    public Vector3 lastHeardPosition;

    void OnEnable()  { NoiseEvents.OnNoise += HandleNoise; }
    void OnDisable() { NoiseEvents.OnNoise -= HandleNoise; }

    void HandleNoise(Vector3 position, float radius)
    {
        if (Vector3.Distance(transform.position, position) > radius) return;

        heardSomething = true;
        lastHeardPosition = position;
        Debug.DrawLine(transform.position, position, Color.yellow, 2f);
    }
}
