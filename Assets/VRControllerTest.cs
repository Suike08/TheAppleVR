using System.Collections.Generic;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
public class VRControllerTest : MonoBehaviour
{
    [Header("Thumbstick")]
    [SerializeField]
    Vector2 m_StickRotationRange = new Vector2(30f, 30f);

    [SerializeField]
    XRInputValueReader<Vector2> m_StickInput = new XRInputValueReader<Vector2>("Thumbstick");

    [Header("Trigger")]
    [SerializeField]
    Vector2 m_TriggerXAxisRotationRange = new Vector2(0f, -15f);

    [SerializeField]
    XRInputValueReader<float> m_TriggerInput = new XRInputValueReader<float>("Trigger");

    public Transform xrOrigin;
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }   
    void OnEnable()
    {
        

        m_StickInput?.EnableDirectActionIfModeUsed();
        m_TriggerInput?.EnableDirectActionIfModeUsed();
    }

    void OnDisable()
    {
        m_StickInput?.DisableDirectActionIfModeUsed();
        m_TriggerInput?.DisableDirectActionIfModeUsed();
    }
    private void Update()
    {
        if (m_TriggerInput.ReadValue()>0.1)
        {
            rb.linearVelocity = xrOrigin.forward * 2.0f;
            Debug.Log("Trigger pressed, moving forward");
        }
        
        if (m_StickInput.ReadValue().x > 0.1)
        {             rb.linearVelocity = xrOrigin.right * 2.0f;
            Debug.Log("Thumbstick moved, moving right");
        }


    }
}
