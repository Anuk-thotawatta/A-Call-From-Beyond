using UnityEngine;
using UnityEngine.InputSystem;

public class NewMonoBehaviourScript : MonoBehaviour
{
    private PlayerInput playerInput;
    private PlayerInput.OnFootActions onFoot;
    private PlayerMotor motor;
    private PlayerLook look;
    private PlayerThrow thrower;
    private PlayerFlashlight flashlightControl;
    private PlayerInteractor interactor;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        playerInput = new PlayerInput();
        onFoot = playerInput.OnFoot;
        motor = GetComponent<PlayerMotor>();
        onFoot.Jump.performed += ctx => motor.Jump(); //ctx-> callback context
        look = GetComponent<PlayerLook>();

        //crouch
        onFoot.Crouch.performed += ctx => motor.Crouch();
        onFoot.Sprint.performed += ctx => motor.SetSprint(true);
        onFoot.Sprint.canceled += ctx => motor.SetSprint(false);

        //stone throw
        thrower = GetComponent<PlayerThrow>();
        onFoot.Throw.started += ctx => thrower.BeginAim();
        onFoot.Throw.canceled += ctx => thrower.Release();

        //flashlight
        flashlightControl = GetComponent<PlayerFlashlight>();
        onFoot.FlashLight.performed += ctx => flashlightControl.Toggle();

        //interact
        interactor = GetComponent<PlayerInteractor>();
        onFoot.Interact.performed += ctx => interactor.TryInteract();
    }

    // Update is called once per frame
    void Update()
    {
        motor.ProcessMove(onFoot.Movement.ReadValue<Vector2>());
    }

    void LateUpdate()
    {
        look.ProcessLook(onFoot.Look.ReadValue<Vector2>());
    }

    private void OnEnable()
    {
        onFoot.Enable();
    }

    private void OnDisable()
    {
        onFoot.Disable();
    }

    public void LockControls()
    {
        onFoot.Disable();        // all actions off, ReadValue() returns zero
        motor.SetSprint(false);  // a held Shift would otherwise stay "pressed"
    }

    public void UnlockControls()
    {
        onFoot.Enable();
    }
}