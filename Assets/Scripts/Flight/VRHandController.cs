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

    public static VRHandBindings DefaultFor(string hand) => new VRHandBindings
    {
        grip = VRHandInput.CreateButton(hand, "Hook", "GripButton"),
        trigger = VRHandInput.CreateButton(hand, "Jet", "TriggerButton"),
    };
}

/// <summary>Hook attachment and flight state for one controller.</summary>
public sealed class VRHandController
{
    public VRHandBindings Bindings { get; }
    public RayGrappleHook Hook { get; } = new RayGrappleHook();
    public bool JetRequested { get; private set; }
    public float PullAmount;
    public float JetAmount;
    private readonly VRHandInput input;

    public VRHandController(VRHandBindings bindings)
    {
        Bindings = bindings;
        input = new VRHandInput(bindings.grip, bindings.trigger);
    }

    public void Enable() => input.Enable();

    public void Disable()
    {
        Reset();
        input.Disable();
    }

    public void ReadInput(float range, LayerMask layers, Transform playerRoot)
    {
        JetRequested = input.ReadJet() && Bindings.controller != null;
        if (input.HookReleased) ReleaseHook();
        if (input.HookPressed && Bindings.firePoint != null)
        {
            PullAmount = 0f;
            Hook.Fire(new Ray(Bindings.firePoint.position, Bindings.firePoint.forward), range, layers, playerRoot);
        }
        if (!Hook.IsAttached) PullAmount = 0f;
    }

    public Vector3? GetAimPoint(float range, LayerMask layers, Transform playerRoot)
    {
        var firePoint = Bindings.firePoint;
        if (Hook.IsAttached || firePoint == null || !firePoint.gameObject.activeInHierarchy) return null;

        var ray = new Ray(firePoint.position, firePoint.forward);
        return Hook.TryFindTarget(ray, range, layers, playerRoot, out var hit) ? hit.point : (Vector3?)null;
    }

    public void ReleaseHook() { Hook.Release(); PullAmount = 0f; }

    public void Reset()
    {
        ReleaseHook();
        JetAmount = 0f;
        JetRequested = false;
        input.BlockJetUntilRelease();
    }
}
