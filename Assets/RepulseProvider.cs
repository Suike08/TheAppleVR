using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Utilities;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;



public class RepulseProvider : LocomotionProvider
{
    [Header("Settings")]
    public float repulseForce=50.0f; // 飛ぶ強さ
    public Transform rightControllerTransform; // 右コントローラーのTransform

    [Header("Input")]
    [SerializeField]
    private UnityEngine.InputSystem.InputActionProperty rightTriggerAction;

    private GravityProvider gravityProvider;
    private XROriginMovement movement = new XROriginMovement();
    protected override void Awake()
    {
        base.Awake();
        gravityProvider = GetComponentInParent<GravityProvider>();
    }

    void Update()
    {
        if (rightTriggerAction.action.WasPerformedThisFrame())
        {
            RecoilJump();
           // Debug.Log("Recoil Jump triggered.");
        }

        
    }
    

    void RecoilJump()
    {
        if (rightControllerTransform == null || gravityProvider == null) { Debug.Log("null"); return; }

        // 1. ロコモーション開始の宣言（他のプロバイダーとの競合制御）
        if (TryPrepareLocomotion())
        {
           // Debug.Log("Recoil Jump preparing locomotion.");
            if (TryStartLocomotionImmediately())
            {
                // 3. 落下リセット & ベクトル計算
                gravityProvider.ResetFallForce();
                Vector3 recoilVector = -rightControllerTransform.forward * repulseForce;

                // Impulseなので、1フレーム分の移動として適用
                movement.motion = recoilVector;

                // 4. 移動の登録
                if (TryQueueTransformation(movement))
                {
                   // Debug.Log("Recoil Jump executed.");
                }
            }

            // 5. 終了
            TryEndLocomotion();
        }
    }
}