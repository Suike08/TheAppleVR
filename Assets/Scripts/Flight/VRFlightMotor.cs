using System;
using UnityEngine;

[Serializable]
public sealed class VRFlightSettings
{
    [Min(0f)] public float pullForce = 25f;
    [Min(0f)] public float drag = 0.12f;
    [Min(0.1f)] public float maxSpeed = 40f;
    [Min(0.1f)] public float hookReleaseDistance = 1.5f;
    [Min(0.01f)] public float pullResponseTime = 0.3f;
    [Range(0f, 1f)] public float hookedGravityScale = 0.35f;
    [Min(0f)] public float groundDrag = 6f;
    [Min(0f)] public float repulseForce = 12f;
    [Min(0.01f)] public float jetResponseTime = 0.15f;
}

/// <summary>Integrates both hands into one velocity. Does not read input or move the XR rig.</summary>
public sealed class VRFlightMotor
{
    public Vector3 Velocity { get; private set; }

    public void Reset() => Velocity = Vector3.zero;

    public Vector3 Step(VRHandController right, VRHandController left, VRFlightSettings settings,
        Vector3 position, Vector3 gravity, bool onGround, bool hitCeiling, float deltaTime)
    {
        Vector3 velocity = Velocity;
        if ((onGround && velocity.y < 0f) || (hitCeiling && velocity.y > 0f)) velocity.y = 0f;
        bool grounded = onGround && velocity.y <= 0f;
        float remaining = Mathf.Clamp(deltaTime, 0f, 0.1f);
        Vector3 offset = Vector3.zero;
        while (remaining > 0f)
        {
            float dt = Mathf.Min(remaining, 1f / 90f);
            ReleaseAtAnchor(right, position + offset, Vector3.zero, settings.hookReleaseDistance);
            ReleaseAtAnchor(left, position + offset, Vector3.zero, settings.hookReleaseDistance);
            bool hooked = right.Hook.IsAttached || left.Hook.IsAttached;
            Vector3 acceleration = gravity * (hooked ? Mathf.Clamp01(settings.hookedGravityScale) : 1f);
            acceleration += HandAcceleration(right, position + offset, settings, dt)
                + HandAcceleration(left, position + offset, settings, dt);
            if (velocity.y > 0f || acceleration.y > 0f) grounded = false;
            if (grounded && acceleration.y < 0f) acceleration.y = 0f;
            float drag = grounded ? Mathf.Max(settings.drag, settings.groundDrag) : settings.drag;
            Vector3 step = IntegrateVelocity(ref velocity, acceleration, drag, dt);
            step = Vector3.ClampMagnitude(step, Mathf.Max(0.1f, settings.maxSpeed) * dt);
            ReleaseAtAnchor(right, position + offset, step, settings.hookReleaseDistance);
            ReleaseAtAnchor(left, position + offset, step, settings.hookReleaseDistance);
            offset += step;
            velocity = Vector3.ClampMagnitude(velocity, Mathf.Max(0.1f, settings.maxSpeed));
            remaining -= dt;
        }
        if (grounded && offset.y <= 0f) offset.y = -0.5f * Mathf.Clamp(deltaTime, 0f, 0.1f);
        Velocity = velocity;
        return offset;
    }

    private static Vector3 HandAcceleration(VRHandController hand, Vector3 position, VRFlightSettings settings, float dt)
    {
        Vector3 acceleration = Vector3.zero;
        if (hand.Hook.IsAttached)
        {
            hand.PullAmount = Mathf.MoveTowards(hand.PullAmount, 1f, dt / Mathf.Max(0.01f, settings.pullResponseTime));
            acceleration += GetHookAcceleration(hand.Hook.Point - position, settings.pullForce, hand.PullAmount);
        }
        else hand.PullAmount = 0f;
        hand.JetAmount = Mathf.MoveTowards(hand.JetAmount, hand.JetRequested ? 1f : 0f,
            dt / Mathf.Max(0.01f, settings.jetResponseTime));
        Vector3 forward = hand.Bindings.controller != null ? hand.Bindings.controller.forward : Vector3.zero;
        return acceleration + GetJetAcceleration(forward, settings.repulseForce, hand.JetAmount);
    }

    private static void ReleaseAtAnchor(VRHandController hand, Vector3 position, Vector3 step, float radius)
    {
        if (hand.Hook.IsAttached && PassesAnchor(position, step, hand.Hook.Point, radius)) hand.ReleaseHook();
    }
    public static Vector3 GetJetAcceleration(Vector3 forward, float force, float throttle) =>
        -forward.normalized * Mathf.Max(0f, force) * Mathf.Clamp01(throttle);

    public static Vector3 GetHookAcceleration(Vector3 toTarget, float force, float amount) =>
        toTarget.normalized * Mathf.Max(0f, force) * Mathf.Clamp01(amount);

    // Swept arrival detection also handles passing the anchor between frames at high speed.
    public static bool PassesAnchor(Vector3 position, Vector3 step, Vector3 anchor, float radius)
    {
        float t = step.sqrMagnitude > 0.000001f
            ? Mathf.Clamp01(Vector3.Dot(anchor - position, step) / step.sqrMagnitude) : 0f;
        return (anchor - position - step * t).sqrMagnitude <= radius * radius;
    }

    // Exact solution for constant acceleration and linear drag; stable at any frame rate.
    public static Vector3 IntegrateVelocity(ref Vector3 velocity, Vector3 acceleration, float damping, float dt)
    {
        damping = Mathf.Max(0f, damping);
        if (damping < 0.0001f)
        {
            Vector3 displacement = velocity * dt + acceleration * (0.5f * dt * dt);
            velocity += acceleration * dt;
            return displacement;
        }
        float decay = Mathf.Exp(-damping * dt);
        float integral = (1f - decay) / damping;
        Vector3 result = velocity * integral + acceleration * ((dt - integral) / damping);
        velocity = velocity * decay + acceleration * integral;
        return result;
    }

}
