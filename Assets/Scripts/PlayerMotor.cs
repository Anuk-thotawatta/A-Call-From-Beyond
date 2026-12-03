using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class PlayerMotor : MonoBehaviour
{
    private CharacterController controller;
    private Vector3 playerVelocity;
    private bool isGrounded;
    private bool lerpCrouch;
    private bool crouching;
    private bool sprinting;
    public bool IsCrouching => crouching;
    public bool IsSprinting => sprinting && !crouching;
    public bool Grounded => isGrounded;
    public float walkSpeed = 5f;
    public float sprintSpeed = 8f;
    public float gravity = -9.8f;
    public float jumpHeight = 1.5f;
    public float crouchTimer = 0.3f;

    [Header("Crouch Vignette")]
    public Volume postProcessVolume;
    public float crouchedVignetteIntensity = 0.45f;
    public float vignetteSpeed = 8f;
    private Vignette vignette;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        //for crouch vignette effect
        if (postProcessVolume != null)
        {
            postProcessVolume.profile.TryGet(out vignette);
        }
    }

    void Update()
    {
        isGrounded = controller.isGrounded;
        if (lerpCrouch)
        {
            crouchTimer += Time.deltaTime;
            float p = crouchTimer / 1;
            p *= p;
            if (crouching)
            {
                controller.height = Mathf.Lerp(controller.height, 0.5f, p);
            }
            else
            {
                controller.height = Mathf.Lerp(controller.height, 2, p);
            }
            if (p > 1)
            {
                lerpCrouch = false;
                crouchTimer = 0f;
            }
        }

        if (vignette != null)
        {
            float targetIntensity = crouching ? crouchedVignetteIntensity : 0f;
            vignette.intensity.value = Mathf.Lerp(vignette.intensity.value, targetIntensity, Time.deltaTime * vignetteSpeed);
        }
    }

    public void ProcessMove(Vector2 input)
    {
        Vector3 moveDirection = Vector3.zero;
        moveDirection.x = input.x;
        moveDirection.z = input.y;

        float currentSpeed = (sprinting && !crouching) ? sprintSpeed : walkSpeed;
        controller.Move(transform.TransformDirection(moveDirection) * currentSpeed * Time.deltaTime);

        playerVelocity.y += gravity * Time.deltaTime;
        if (isGrounded && playerVelocity.y < 0)
        {
            playerVelocity.y = -2f;
        }
        controller.Move(playerVelocity * Time.deltaTime);
    }

    public void Jump()
    {
        if (!isGrounded) return;

        if (crouching)
        {
            crouching = false;
            crouchTimer = 0;
            lerpCrouch = true;
        }

        playerVelocity.y = Mathf.Sqrt(jumpHeight * -3.0f * gravity);
    }

    public void Crouch()
    {
        crouching = !crouching;
        crouchTimer = 0;
        lerpCrouch = true;
    }

    public void SetSprint(bool value)
    {
        sprinting = value;

        if (sprinting && crouching)
        {
            crouching = false;
            crouchTimer = 0f;
            lerpCrouch = true;
        }
    }


}
