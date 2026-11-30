using System;
using UnityEngine;
using UnityEngine.InputSystem;

[Serializable]
public sealed class VRHandBindings
{
    public Transform firePoint;
    public Transform controller;
    public LineRenderer rope;
    public InputActionProperty grip;
    public InputActionProperty trigger;
}

/// <summary>Input ownership and independent hook/jet state for one controller.</summary>
public sealed class VRHandController
{
    public VRHandBindings Bindings { get; }
    public RayGrappleHook Hook { get; } = new RayGrappleHook();
    public bool JetRequested { get; private set; }
    public float PullAmount;
    public float JetAmount;
    private bool blockedUntilRelease;
    private bool ownsGrip, ownsTrigger;

    public VRHandController(VRHandBindings bindings) { Bindings = bindings; }

    public void Enable()
    {
        // Shared XRI references belong to the rig's InputActionManager.
        ownsGrip = Bindings.grip.reference == null && EnableIfNeeded(Bindings.grip.action);
        ownsTrigger = Bindings.trigger.reference == null && EnableIfNeeded(Bindings.trigger.action);
    }

    private static bool EnableIfNeeded(InputAction action)
    {
        if (action == null || action.enabled) return false;
        action.Enable();
        return true;
    }

    public void Disable()
    {
        Reset();
        if (ownsGrip) Bindings.grip.action?.Disable();
        if (ownsTrigger) Bindings.trigger.action?.Disable();
        ownsGrip = ownsTrigger = false;
    }

    public void ReadInput(float range, LayerMask layers, Transform playerRoot)
    {
        InputAction grip = Bindings.grip.action;
        InputAction trigger = Bindings.trigger.action;
        bool held = trigger != null && trigger.IsPressed();
        if (!held) blockedUntilRelease = false;
        JetRequested = held && !blockedUntilRelease && Bindings.controller != null;
        if (grip != null && grip.WasReleasedThisFrame()) ReleaseHook();
        if (grip != null && grip.WasPerformedThisFrame() && Bindings.firePoint != null)
        {
            PullAmount = 0f;
            Hook.Fire(new Ray(Bindings.firePoint.position, Bindings.firePoint.forward), range, layers, playerRoot);
        }
        if (!Hook.IsAttached) PullAmount = 0f;
    }

    public void ReleaseHook() { Hook.Release(); PullAmount = 0f; }

    public void Reset()
    {
        ReleaseHook();
        JetAmount = 0f;
        JetRequested = false;
        blockedUntilRelease = true;
    }
}
