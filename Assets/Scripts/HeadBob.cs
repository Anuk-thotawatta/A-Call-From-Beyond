using UnityEngine;

public class HeadBob : MonoBehaviour
{
    public CharacterController controller;
    public PlayerMotor motor;

    [Header("Steps per second")]
    public float walkFrequency = 1.8f;
    public float sprintFrequency = 2.6f;
    public float crouchFrequency = 1.2f;

    [Header("Amplitude (metres)")]
    public float walkAmplitude = 0.06f;
    public float sprintAmplitude = 0.10f;
    public float crouchAmplitude = 0.03f;

    public float smoothing = 10f;

    Vector3 startPos;
    Vector3 lastPlayerPos;
    float timer;

    void Awake()
    {
        startPos = transform.localPosition;
        lastPlayerPos = controller.transform.position;
    }

    void LateUpdate()
    {
        // horizontal speed from actual movement, not controller.velocity
        Vector3 delta = controller.transform.position - lastPlayerPos;
        lastPlayerPos = controller.transform.position;
        delta.y = 0f;
        float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);

        bool moving = motor.Grounded && speed > 0.1f;

        Vector3 target = startPos;
        if (moving)
        {
            float freq = motor.IsCrouching ? crouchFrequency
                       : motor.IsSprinting ? sprintFrequency : walkFrequency;
            float amp  = motor.IsCrouching ? crouchAmplitude
                       : motor.IsSprinting ? sprintAmplitude : walkAmplitude;

            timer += Time.deltaTime * freq * Mathf.PI * 2f;
            target += new Vector3(Mathf.Cos(timer * 0.5f) * amp * 0.5f,
                                  Mathf.Sin(timer) * amp,
                                  0f);
        }

        transform.localPosition = Vector3.Lerp(transform.localPosition, target, Time.deltaTime * smoothing);
    }
}