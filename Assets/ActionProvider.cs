using UnityEngine;
using UnityEngine.InputSystem;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;

public class ActionProvider : LocomotionProvider
{
    [Header("Hook Settings")]
    public GameObject hookPrefab;
    public float launchForce = 30.0f;
    public float pullForce = 50.0f; // 牽引の強さ
    public float drag = 1.5f;      // 空気抵抗
    public float maxDistance = 50.0f;
    public LayerMask hookableLayers;

    [Header("Reel & Shot Settings")]
    public float reelSpeed = 15.0f;
    public float shotForce = 40.0f;

    [Header("Repulse (Recoil) Settings")]
    public float repulseForce = 30.0f;

    [Header("Controller")]
    public Transform firePoint;
    public Transform rightControllerTransform;
    public LineRenderer lineRenderer;

    [Header("Input")]
    [SerializeField] private InputActionProperty gripAction;
    [SerializeField] private InputActionProperty triggerAction;

    private CharacterController characterController;
    private GravityProvider gravityProvider;
    private XROriginMovement movement = new XROriginMovement();

    private enum HookState { None, Fired, Hooked, Momentum, Reeling, Holding,Missed }
    private HookState currentState = HookState.None;

    private GameObject currentHookInstance;
    private Vector3 hookedTargetPosition;
    private Vector3 currentVelocity; // すべての移動はこの速度に集約される
    private RepulseBullet targetBullet;

    protected override void Awake()
    {
        base.Awake();
        gravityProvider = GetComponentInParent<GravityProvider>();
        if (lineRenderer != null) lineRenderer.positionCount = 2;
    }

    protected void Start()
    {
        if (mediator != null && mediator.xrOrigin != null)
        {
            characterController = mediator.xrOrigin.GetComponent<CharacterController>();
        }
    }

    void Update()
    {
        // Input
        HandleInput();

        // --- 物理計算フェーズ ---
        Vector3 acceleration = Vector3.zero;

        // 1. 各状態に応じた加速度・特殊処理
        UpdateLogicByState(ref acceleration);

        // 2. 共通物理（重力）
        // フック中や保持中以外は重力を適用（GravityProviderと競合しないよう調整）
        if (currentState == HookState.Momentum || currentState == HookState.None || currentState == HookState.Fired)
        {
            acceleration += Physics.gravity;
        }

        // 3. 速度の更新 (V = V0 + a*t)
        currentVelocity += acceleration * Time.deltaTime;

        // 4. 空気抵抗の適用 (速度の減衰)
        currentVelocity *= (1f - drag * Time.deltaTime);

        // 5. 移動の実行
        
        ApplyLocomotion();
        
        TryEndLocomotion();


        // ビジュアル更新
        UpdateVisuals();
    }
   

    private void HandleInput()
    {
        if (gripAction.action.WasPerformedThisFrame()) ShootHook();
        if (gripAction.action.WasReleasedThisFrame()) ReleaseHook();

        if (triggerAction.action.WasPerformedThisFrame())
        {
            if (currentState == HookState.Holding) ShootHeldBullet();
            else RecoilJump();
        }
    }

    private void UpdateLogicByState(ref Vector3 acceleration)
    {
        switch (currentState)
        {
            case HookState.Hooked:
                // プレイヤーからフック点への方向
                Vector3 toTarget = hookedTargetPosition - mediator.xrOrigin.transform.position;
                // 距離が遠いほど強く引く、あるいは一定の力で引く
                acceleration += toTarget.normalized * pullForce;

                break;

            case HookState.Reeling:
                ProcessReelingObject();
                break;

            case HookState.Holding:
                if (targetBullet != null)
                {
                    targetBullet.transform.position = firePoint.position;
                    targetBullet.transform.rotation = firePoint.rotation;
                }
                currentVelocity = Vector3.zero; // 保持中は自分は停止（必要に応じて）
                break;

            case HookState.Momentum:
                if (characterController != null && characterController.isGrounded)
                    ResetHookState();
                break;
        }
    }

    private void ApplyLocomotion()
    {
        // 速度がほぼゼロなら移動処理をスキップ
        if (currentVelocity.sqrMagnitude < 0.005f && currentState == HookState.None) return;

        if (TryPrepareLocomotion())
        {
            if (TryStartLocomotionImmediately())
            {
                // 重力プロバイダーの落下速度をリセット（自前の速度計算で上書きするため）
                if (gravityProvider != null) gravityProvider.ResetFallForce();

                movement.motion = currentVelocity * Time.deltaTime;
                TryQueueTransformation(movement);
            }
            else
            {
                Debug.LogWarning("Locomotionの開始に失敗：他の移動機能と競合しています");
            }
        }
    }

    // --- 各アクションメソッド ---

    void RecoilJump()
    {
        if (rightControllerTransform == null) return;

        // 現在のフックをキャンセル
        if (currentState == HookState.Hooked || currentState == HookState.Fired) ReleaseHook();

        // 瞬間的な速度変化（インパルス）として適用
        currentVelocity += -rightControllerTransform.forward * repulseForce;
        currentState = HookState.Momentum;
    }

    void ShootHook()
    {
        if (currentState != HookState.None && currentState != HookState.Momentum) return;

        currentHookInstance = Instantiate(hookPrefab, firePoint.position, firePoint.rotation);
        HookProjectile projectile = currentHookInstance.GetComponent<HookProjectile>();
        if (projectile != null)
        {
            projectile.Initialize(this, hookableLayers, firePoint.forward * launchForce);
        }


        currentVelocity += currentVelocity;







        currentState = HookState.Fired;
    }

    public void OnHookHit(GameObject hitObject, Vector3 hitPosition)
    {
        if (currentState != HookState.Fired) return;



        //RepulseBullet bullet = hitObject.GetComponent<RepulseBullet>();
        //if (bullet != null)
        //{
        //    targetBullet = bullet;
        //    targetBullet.OnGrabbed();
        //    currentState = HookState.Reeling;
        //    if (currentHookInstance != null) Destroy(currentHookInstance);
        //}
        
        
        // フック可能タグに当たった場合
        if(hitObject.tag=="attObj")
        {
            Debug.Log("Hook Hit : attObj");

            currentState = HookState.Hooked;
            hookedTargetPosition = hitPosition;
            TryPrepareLocomotion();
            TryStartLocomotionImmediately();

            // 現在のCC速度を初期速度として継承
            if (characterController != null)
            {
                currentVelocity = characterController.velocity;
            }

        }

        if (currentHookInstance != null)
        {
            Destroy(currentHookInstance);
        }
    }

    public void OnHookMissed()
    {
        // 発射中（Fired）に空振りしたならリセットする
        if (currentState == HookState.Fired)
        {
            ResetHookState();
        }
    }

    void ProcessReelingObject()
    {
        if (targetBullet == null)
        {
            ResetHookState(); 
            
            return;
        }
        
        targetBullet.transform.position = Vector3.MoveTowards(targetBullet.transform.position, firePoint.position, reelSpeed * Time.deltaTime);

        if (Vector3.Distance(targetBullet.transform.position, firePoint.position) < 0.2f)
        {
            currentState = HookState.Holding;
            targetBullet.transform.parent = firePoint;
        }
    }

    void ShootHeldBullet()
    {
        if (targetBullet == null) return;
        targetBullet.OnShot(firePoint.forward * shotForce);
        targetBullet = null;
        ResetHookState();
    }

    void ReleaseHook()
    {
        if (currentState == HookState.Hooked) currentState = HookState.Momentum;
        else if (currentState == HookState.Holding)
        {
            if (targetBullet != null) { targetBullet.transform.parent = null; targetBullet.Rb.isKinematic = false; }
            ResetHookState();
        }
        else ResetHookState();

        if (currentHookInstance != null) Destroy(currentHookInstance);
    }

    void ResetHookState()
    {
        currentState = HookState.None;
        targetBullet = null;
        if (lineRenderer != null) lineRenderer.enabled = false;
        TryEndLocomotion();
    }

    void UpdateVisuals()
    {
        if (lineRenderer == null || !lineRenderer.enabled)
        {
            if (currentState == HookState.Fired || currentState == HookState.Hooked || currentState == HookState.Reeling)
                lineRenderer.enabled = true;
            else return;
        }

        lineRenderer.SetPosition(0, firePoint.position);
        if (currentState == HookState.Fired && currentHookInstance != null)
            lineRenderer.SetPosition(1, currentHookInstance.transform.position);
        else if (currentState == HookState.Hooked)
            lineRenderer.SetPosition(1, hookedTargetPosition);
        else if (currentState == HookState.Reeling && targetBullet != null)
            lineRenderer.SetPosition(1, targetBullet.transform.position);
    }

    public void VelocityZero()
    {
        currentVelocity = Vector3.zero;
    }
}