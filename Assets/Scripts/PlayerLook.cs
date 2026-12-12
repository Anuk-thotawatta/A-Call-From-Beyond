using UnityEngine;

public class PlayerLook : MonoBehaviour
{
    public Camera cam;
    private float xRotation = 0f;

    public float xSensitivity = 0.1f;   // much smaller now, no deltaTime
    public float ySensitivity = 0.1f;
    public float maxDeltaPerFrame = 100f;

    private bool skipFrame = true;

    void OnEnable()
    {
        skipFrame = true;
    }

    public void ProcessLook(Vector2 input)
    {
        // ignore the first frame after (re)enabling, deltas can spike here
        if (skipFrame) { skipFrame = false; return; }

        // safety clamp against one-off spikes
        input = Vector2.ClampMagnitude(input, maxDeltaPerFrame);

        xRotation -= input.y * ySensitivity;
        xRotation = Mathf.Clamp(xRotation, -80f, 80f);
        cam.transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        transform.Rotate(Vector3.up * input.x * xSensitivity);
    }
}