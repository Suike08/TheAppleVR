using UnityEngine;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;

using UnityEngine.XR.Interaction.Toolkit.Locomotion;


public class RecoilJumpProvider : LocomotionProvider
{
    public float repulseForce = 50.0f;
    public Transform controllerTransform;

    public void ExecuteJump(ref Vector3 velocity)
    {
        if (!TryPrepareLocomotion() || !TryStartLocomotionImmediately()) return;

        Vector3 recoilVector = -controllerTransform.forward * repulseForce;
        velocity += recoilVector; 

        XROriginMovement move = new XROriginMovement { motion = recoilVector*Time.deltaTime };
        TryQueueTransformation(move);
    }
}