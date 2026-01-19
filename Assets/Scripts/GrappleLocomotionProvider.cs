using UnityEngine;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

public class GrappleLocomotionProvider : LocomotionProvider
{
    [Header("Settings")]
    public float pullForce = 25.0f;
    public float drag = 1.5f;
    public float momentumDrag = 1.0f; // 少し強めに設定

    public Vector3 currentVelocity;
    private Vector3 _hookTarget;
    private bool _isHooked;
    
    public bool IsGrappling => _isHooked;

    private XROriginMovement _movement = new XROriginMovement();

    public void StartGrapple(Vector3 targetPos)
    {
        // --- 修正箇所：既存の移動状態を一度リセットする ---
        if (locomotionState != LocomotionState.Idle)
        {
            TryEndLocomotion();
        }

        // 新しい移動を開始
        if (!TryPrepareLocomotion() || !TryStartLocomotionImmediately())
        {
            return;
        }

        _hookTarget = targetPos;
        _isHooked = true;

        Vector3 playerPos = mediator.xrOrigin.Camera.transform.position;
        Vector3 direction = (_hookTarget - playerPos).normalized;

        // 射出時の速度リセット（または一部引き継ぎ）
        currentVelocity = direction * pullForce;
    }

    public void StopGrapple()
    {
        if (_isHooked)
        {
            _isHooked = false;
            // 離した瞬間に、現在の進行方向へ少しスイング
             currentVelocity *= 1.2f;
            Debug.Log("グラップル解除：慣性移動に移行します");
        }

    }

    void Update()
    {
        if (_isHooked) ProcessHookMovement();
        else ProcessMomentum();
    }

    private void ProcessHookMovement()
    {
        Vector3 playerPos = mediator.xrOrigin.Camera.transform.position;
        Vector3 direction = (_hookTarget - playerPos).normalized;

        currentVelocity += direction * pullForce * Time.deltaTime;
        currentVelocity *= (1f - drag * Time.deltaTime);

        ApplyMovement(currentVelocity);
    }

    private void ProcessMomentum()
    {
        // 重力を加算
        currentVelocity += Physics.gravity * Time.deltaTime;

        // --- 修正箇所：慣性時の空気抵抗を適用 ---
        currentVelocity *= (1f - momentumDrag * Time.deltaTime);

        // --- 修正箇所：速度が一定以下になったら完全に停止させる ---
        // 0.5f くらいに閾値を上げると安定します
        if (currentVelocity.magnitude < 0.5f)
        {
            StopCompletely();
            return;
        }

        ApplyMovement(currentVelocity);
    }

    private void StopCompletely()
    {
        currentVelocity = Vector3.zero;
        if (locomotionState != LocomotionState.Idle)
        {
            TryEndLocomotion(); // これでBusy状態が解け、次の射出が可能になる
            Debug.Log("Locomotion Ended: Ready for next grapple.");
        }
    }

    private void ApplyMovement(Vector3 velocity)
    {
        _movement.motion = velocity * Time.deltaTime;
        TryQueueTransformation(_movement);
    }
}