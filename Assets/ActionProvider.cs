using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;

/// <summary>XR Toolkit adapter: coordinates input, ray hooks, flight and presentation.</summary>
public class ActionProvider : LocomotionProvider, IGravityController
{
    [Header("Ray Hook")]
    [Min(0.1f)] public float maxDistance = 100f;
    public LayerMask hookableLayers;
    [Header("Controller Input")]
    public VRHandBindings rightHand = DefaultBindings("RightHand");
    public VRHandBindings leftHand = DefaultBindings("LeftHand");
    [Header("Flight")]
    public VRFlightSettings flight = new VRFlightSettings();
    [Header("Ropes and Player HUD")]
    public VRHookVisualSettings visuals = new VRHookVisualSettings();

    private VRHandController right, left;
    private readonly VRFlightMotor motor = new VRFlightMotor();
    private readonly XROriginMovement movement = new XROriginMovement();
    private VRHookVisuals presentation;
    private CharacterController characterController;
    private GravityProvider gravityProvider;
    private Transform playerRoot;

    private static VRHandBindings DefaultBindings(string hand) => new VRHandBindings
    {
        grip = new InputActionProperty(new InputAction(hand + " Hook", InputActionType.Button,
            "<XRController>{" + hand + "}/{GripButton}")),
        trigger = new InputActionProperty(new InputAction(hand + " Jet", InputActionType.Button,
            "<XRController>{" + hand + "}/{TriggerButton}"))
    };

    public bool canProcess => isActiveAndEnabled && mediator != null && mediator.xrOrigin != null;
    public bool gravityPaused => true;
    public bool TryLockGravity(GravityOverride value) => gravityProvider != null && gravityProvider.TryLockGravity(this, value);
    public void RemoveGravityLock() { if (gravityProvider != null) gravityProvider.UnlockGravity(this); }
    public void OnGravityLockChanged(GravityOverride value) { }
    public void OnGroundedChanged(bool grounded) { }

    protected override void Awake()
    {
        base.Awake();
        right = new VRHandController(rightHand);
        left = new VRHandController(leftHand);
        if (mediator != null) gravityProvider = mediator.GetComponentInChildren<GravityProvider>(true);
    }

    private void OnEnable() { right?.Enable(); left?.Enable(); }

    private void Start()
    {
        if (mediator == null || mediator.xrOrigin == null) return;
        playerRoot = mediator.xrOrigin.transform;
        characterController = mediator.xrOrigin.Origin.GetComponent<CharacterController>();
        if (characterController == null) characterController = mediator.xrOrigin.GetComponent<CharacterController>();
        presentation = new VRHookVisuals(transform, mediator.xrOrigin.Camera, right, left, visuals);
        if (gravityProvider != null && !gravityProvider.gravityControllers.Contains(this))
            gravityProvider.gravityControllers.Add(this);
    }

    private void Update()
    {
        if (!canProcess || playerRoot == null) return;
        right.ReadInput(maxDistance, hookableLayers, playerRoot);
        left.ReadInput(maxDistance, hookableLayers, playerRoot);
        if (locomotionState != LocomotionState.Moving && !TryStartLocomotionImmediately()) return;
        bool grounded = characterController != null && characterController.isGrounded;
        bool ceiling = characterController != null && (characterController.collisionFlags & CollisionFlags.Above) != 0;
        movement.motion = motor.Step(right, left, flight, mediator.xrOrigin.Origin.transform.position,
            Physics.gravity, grounded, ceiling, Time.deltaTime);
        TryQueueTransformation(movement);
    }

    private void LateUpdate() => presentation?.Refresh();

    // StageManager uses this when teleporting/respawning the player.
    public void VelocityZero()
    {
        motor.Reset();
        right?.Reset(); left?.Reset();
        movement.motion = Vector3.zero;
        presentation?.Hide();
        if (gravityProvider != null) gravityProvider.ResetFallForce();
    }

    private void OnDisable()
    {
        VelocityZero();
        right?.Disable(); left?.Disable();
        RemoveGravityLock();
        TryEndLocomotion();
    }

    private void OnDestroy()
    {
        presentation?.Dispose();
        if (gravityProvider != null) gravityProvider.gravityControllers.Remove(this);
    }
}
