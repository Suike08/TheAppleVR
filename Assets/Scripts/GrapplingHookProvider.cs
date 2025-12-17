using UnityEngine;
using UnityEngine.InputSystem;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;

public class GrapplingHookProvider : LocomotionProvider
{


    [Header("Settings")]
    public GameObject hookPrefab;          // フック弾のPrefab
    public float launchForce = 30.0f;      // 弾の発射速度
    public float pullForce = 20.0f;        // 引力加速
    public float drag = 1.0f;              // 空気抵抗
    public float maxDistance = 50.0f;      // フックが届く最大距離
    public float stopDistance = 1.0f;      // 目標の何メートル手前で止まるか
    public LayerMask hookableLayers;       // フックが刺さるオブジェクトのレイヤー


    [Header("Controller")]
    public Transform firePoint;
    public Transform rightControllerTransform; // 右コントローラーの位置（ロープの始点）
    public LineRenderer lineRenderer;          // ロープ描画用コンポーネント

    [SerializeField]    
    private InputActionProperty gripAction;    // Gripボタン（サブトリガー）


    private CharacterController characterController;
    private GravityProvider gravityProvider;
    private XROriginMovement movement = new XROriginMovement();


    // フックの状態管理
    private enum HookState { None, Fired, Hooked, Momentum}
    private HookState currentState = HookState.None;

    private GameObject currentHookInstance; // 現在飛んでいるフックのインスタンス
    private Vector3 hookedTargetPosition;   // フックが刺さった位置

    private Vector3 currentVelocity;


    protected override void Awake()
    {
        base.Awake();
        gravityProvider = GetComponentInParent<GravityProvider>();

       
        if (lineRenderer != null) lineRenderer.positionCount = 2;
    }

    protected  void Start()
    {
        // XR OriginにあるCharacterControllerを取得
        if (mediator != null && mediator.xrOrigin != null)
        {
            characterController = mediator.xrOrigin.GetComponent<CharacterController>();
        }
    }


    void Update()
    {
        // 現在の状態を確認
        if (locomotionState != LocomotionState.Idle)
        {
            Debug.Log($"現在のステート: {locomotionState}");
        }
        if (gripAction.action.WasPerformedThisFrame()) ShootHook();
        if (gripAction.action.WasReleasedThisFrame()) ReleaseHook();

        switch (currentState)
        {
            case HookState.Fired:
                if (currentHookInstance != null)
                    UpdateRopeVisual(currentHookInstance.transform.position);
                break;

            case HookState.Hooked:
                if (currentHookInstance != null)
                {
                    hookedTargetPosition = currentHookInstance.transform.position;
                    UpdateRopeVisual(hookedTargetPosition);
                    ProcessHookMovement(); // 引っ張り移動
                }
                break;

            case HookState.Momentum:
                ProcessMomentumMovement(); // 離した後の慣性移動
                break;
        }

        TryEndLocomotion();
    }

    void ShootHook()
    {
        if (currentState != HookState.None && currentState != HookState.Momentum) return;
        if (hookPrefab == null || firePoint == null) return;

        if (currentHookInstance != null) Destroy(currentHookInstance);

        currentHookInstance = Instantiate(hookPrefab, firePoint.position, firePoint.rotation);
        HookProjectile projectile = currentHookInstance.GetComponent<HookProjectile>();
        if (projectile != null)
        {
            Vector3 launchVelocity = firePoint.forward * launchForce;
            projectile.Initialize(this, hookableLayers, launchVelocity);
        }

        currentState = HookState.Fired;
        if (lineRenderer != null) lineRenderer.enabled = true;
    }

    void ReleaseHook()
    {
        if (currentState == HookState.Hooked)
        {
            // フック状態から離したら「慣性移動モード」へ移行
            currentState = HookState.Momentum;
        }
        else
        {
            ResetHookState();
        }
        if (lineRenderer != null) lineRenderer.enabled = false;
        if (currentHookInstance != null) Destroy(currentHookInstance);
    }

    void ResetHookState()
    {
        currentState = HookState.None;
        if (TryEndLocomotion()) { } // ロコモーション終了
    }

    public void OnHookHit(Vector3 hitPosition)
    {
        //Debug.Log("OnHookHit Called! ");
        if (currentState != HookState.Fired) return;

        currentState = HookState.Hooked;
        hookedTargetPosition = hitPosition;

        // 刺さった瞬間、CharacterControllerの速度を引き継ぐ
        if (characterController != null)
        {
            currentVelocity = characterController.velocity;
        }
        else
        {
            currentVelocity = Vector3.zero;
        }
    }

    public void OnHookMissed()
    {
        if (currentState == HookState.Fired) ResetHookState();
    }

    // フック中の移動処理（加速方式）
    void ProcessHookMovement()
    {
        if (TryPrepareLocomotion() && TryStartLocomotionImmediately())
        {

            Vector3 myPos = mediator.xrOrigin.transform.position;
            Vector3 directionToTarget = hookedTargetPosition - myPos;
            float distance = directionToTarget.magnitude;

            // ターゲット方向へのベクトル（正規化）
            Vector3 forceDir = directionToTarget.normalized * pullForce;

            //「現在の速度 + 引っ張る力」に向かって、時間をかけて近づける
            currentVelocity = Vector3.Lerp(currentVelocity, currentVelocity + forceDir, Time.deltaTime * 2.0f);
            // 空気抵抗（速度が無限に上がらないように減速させる）
            currentVelocity *= (1f - drag * Time.deltaTime);

            // 移動距離がターゲットを超えそうな場合の制御（簡易的）
            if (distance < stopDistance && Vector3.Dot(currentVelocity, forceDir) > 0)
            {
                // ターゲット付近で速度を緩める等の処理を入れるか、
                // あるいはそのまま通り過ぎさせる（ターザンアクションなら通り過ぎるのが正解）
            }

            // 重力を無効化
            if (gravityProvider != null) gravityProvider.ResetFallForce();


            movement.motion = currentVelocity * Time.deltaTime;


            // 移動の適用
            if (!TryQueueTransformation(movement))
            {
                Debug.LogWarning("動かない原因: 移動データの登録(Queue)に失敗しました。");
            }


        }
    }

    // フック解除後の慣性移動
    void ProcessMomentumMovement()
    {
        // ロコモーションの準備
        if (!TryPrepareLocomotion())
        {
            Debug.LogWarning(" フック解除後Locomotionの準備(Prepare)に失敗しました。");
            return;
        }

        // ロコモーションの開始（権限の取得）
        if (!TryStartLocomotionImmediately())
        {
            Debug.LogWarning(" フック解除後Locomotionの開始(Start)に失敗しました。他の移動機能（Continuous Moveなど）が邪魔している可能性があります。");
            return;
        }
        // 重力を自前で加算
        currentVelocity += Physics.gravity * Time.deltaTime;

            // 空気抵抗
            currentVelocity *= (1f - (drag * 0.5f) * Time.deltaTime);

            movement.motion = currentVelocity * Time.deltaTime;
        if (!TryQueueTransformation(movement))
        {
            Debug.LogWarning("動かない原因: 移動データの登録(Queue)に失敗しました。");
        }
        // 接地したら慣性モード終了
        if (characterController != null && characterController.isGrounded)
            {
                // 着地したので通常の操作に戻す
                ResetHookState();
            }
            else
            {
                // 空中なのでGravityProviderの干渉を防ぐ
                if (gravityProvider != null) gravityProvider.ResetFallForce();
            }
        
    }

    void UpdateRopeVisual(Vector3 targetPos)
    {
        if (lineRenderer != null && firePoint != null)
        {
            lineRenderer.SetPosition(0, firePoint.position);
            lineRenderer.SetPosition(1, targetPos);
        }
    }
}