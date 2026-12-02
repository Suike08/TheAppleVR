using UnityEngine.InputSystem;

internal sealed class VRHandInput
{
    private readonly InputActionProperty grip;
    private readonly InputActionProperty trigger;
    private bool ownsGrip;
    private bool ownsTrigger;
    private bool jetBlockedUntilRelease;

    public VRHandInput(InputActionProperty grip, InputActionProperty trigger)
    {
        this.grip = grip;
        this.trigger = trigger;
    }

    public bool HookPressed => grip.action?.WasPerformedThisFrame() ?? false;
    public bool HookReleased => grip.action?.WasReleasedThisFrame() ?? false;

    public bool ReadJet()
    {
        bool held = trigger.action?.IsPressed() ?? false;
        if (!held) jetBlockedUntilRelease = false;
        return held && !jetBlockedUntilRelease;
    }

    public void BlockJetUntilRelease() => jetBlockedUntilRelease = true;

    public void Enable()
    {
        ownsGrip = EnableLocalAction(grip);
        ownsTrigger = EnableLocalAction(trigger);
    }

    public void Disable()
    {
        if (ownsGrip) grip.action?.Disable();
        if (ownsTrigger) trigger.action?.Disable();
        ownsGrip = ownsTrigger = false;
    }

    private static bool EnableLocalAction(InputActionProperty property)
    {
        // The rig's InputActionManager owns shared references.
        var action = property.action;
        if (property.reference != null || action == null || action.enabled) return false;
        action.Enable();
        return true;
    }

    public static InputActionProperty CreateButton(string hand, string name, string usage) =>
        new InputActionProperty(new InputAction(hand + " " + name, InputActionType.Button,
            "<XRController>{" + hand + "}/{" + usage + "}"));
}
