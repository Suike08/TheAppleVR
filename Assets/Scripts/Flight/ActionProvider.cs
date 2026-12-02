using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;

/// <summary>XR Toolkit adapter: coordinates input, ray hooks, flight and presentation.</summary>
public class ActionProvider : LocomotionProvider, IGravityController
{
    [Header("Ray Hook")]
    [Min(0.1f)] public float maxDistance = 100f;
    public LayerMask hookableLayers;
    [Header("Controller Input")]
    public VRHandBindings rightHand = VRHandBindings.DefaultFor("RightHand");
    public VRHandBindings leftHand = VRHandBindings.DefaultFor("LeftHand");
    [Header("Flight")]
    public VRFlightSettings flight = new VRFlightSettings();
    [Header("Ropes and Player HUD")]
    public VRHookVisualSettings visuals = new VRHookVisualSettings();

    private VRHandController right, left;
    private readonly VRFlightMotor motor = new VRFlightMotor();
    private readonly XROriginMovement movement = new XROriginMovement();
    private VRHookHUD hud;
    private VRHookRopes ropes;
    private CharacterController characterController;
    private GravityProvider gravityProvider;
    private Transform playerRoot;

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
        ropes = new VRHookRopes(transform, right.Bindings, left.Bindings);
        hud = new VRHookHUD(mediator.xrOrigin.Camera, visuals);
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

    private void LateUpdate()
    {
        if (hud == null) return;

        Vector3? rightAnchor = right.Hook.IsAttached ? right.Hook.Point : (Vector3?)null;
        Vector3? leftAnchor = left.Hook.IsAttached ? left.Hook.Point : (Vector3?)null;
        ropes.Refresh(rightAnchor, leftAnchor);
        if (!hud.HasMarkers) return;

        var rightTarget = rightAnchor ?? right.GetAimPoint(maxDistance, hookableLayers, playerRoot);
        var leftTarget = leftAnchor ?? left.GetAimPoint(maxDistance, hookableLayers, playerRoot);
        hud.Refresh(rightTarget, rightAnchor.HasValue, leftTarget, leftAnchor.HasValue);
    }

    // StageManager uses this when teleporting/respawning the player.
    public void VelocityZero()
    {
        motor.Reset();
        right?.Reset(); left?.Reset();
        movement.motion = Vector3.zero;
        hud?.Hide();
        ropes?.Hide();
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
        hud?.Dispose();
        ropes?.Dispose();
        if (gravityProvider != null) gravityProvider.gravityControllers.Remove(this);
    }
}
