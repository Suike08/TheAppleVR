using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;

public sealed class XRCameraPoseDriver : TrackedPoseDriver
{
    protected override void PerformUpdate()
    {
        // Native XR poses remain available independently of the shared Input Action asset.
        var headset = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        if (!headset.isValid)
        {
            base.PerformUpdate();
            return;
        }

        var hasRotation = (headset.TryGetFeatureValue(CommonUsages.centerEyeRotation, out var rotation) ||
            headset.TryGetFeatureValue(CommonUsages.deviceRotation, out rotation)) &&
            trackingType != TrackingType.PositionOnly;

        var hasPosition = (headset.TryGetFeatureValue(CommonUsages.centerEyePosition, out var position) ||
            headset.TryGetFeatureValue(CommonUsages.devicePosition, out position)) &&
            trackingType != TrackingType.RotationOnly;

        if (!hasPosition && !hasRotation)
        {
            base.PerformUpdate();
            return;
        }

        transform.SetLocalPositionAndRotation(
            hasPosition ? position : transform.localPosition,
            hasRotation ? rotation : transform.localRotation);
    }
}
