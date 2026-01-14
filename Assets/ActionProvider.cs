using UnityEngine;
using UnityEngine.InputSystem;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;

public class ActionProvider: LocomotionProvider
{
    [Header("Hook Settings")]
    public GameObject hookPrefab;
    public float launchForce = 30.0f;
    public float pullForce = 20.0f;
    public float drag = 1.0f;
    public float maxDistance = 50.0f;
    public LayerMask hookableLayers;

    [Header("Reel & Shot Settings")]
    public float reelSpeed = 15.0f; // 引き寄せ速度
    public float shotForce = 40.0f; // 掴んだ弾を撃つ速度

    [Header("Repulse (Recoil) Settings")]
    public float repulseForce = 50.0f; // 何も持っていない時に自分が飛ぶ強さ

    [Header("Controller")]
    public Transform firePoint;
    public Transform rightControllerTransform; // 右手コントローラーの位置（反動の方向計算用）
    public LineRenderer lineRenderer;

    [Header("Input")]
    [SerializeField]
    private InputActionProperty gripAction;    // フック発射 (Grip)
    [SerializeField]
    private InputActionProperty triggerAction; // 射出 / リパルション (Trigger)

    private CharacterController characterController;
    private GravityProvider gravityProvider;
    private XROriginMovement movement = new XROriginMovement();

    // ステート管理
    private enum HookState { None, Fired, Hooked, Momentum, Reeling, Holding }
    private HookState currentState = HookState.None;

    private GameObject currentHookInstance;
    private Vector3 hookedTargetPosition;
    private Vector3 currentVelocity;
    private RepulseBullet targetBullet; // 掴んでいる弾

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
        // 1. フック操作 (Grip)
        if (gripAction.action.WasPerformedThisFrame()) ShootHook();
        if (gripAction.action.WasReleasedThisFrame()) ReleaseHook();

        // 2. トリガー操作 (Trigger)
        // 「保持中なら撃つ、そうでないなら自分が飛ぶ」
        if (triggerAction.action.WasPerformedThisFrame())
        {
            if (currentState == HookState.Holding)
            {
                ShootHeldBullet(); // 弾を撃つ
            }
            else
            {
                RecoilJump(); // 自分が飛ぶ (RepulseProviderの処理)
            }
        }

        // 3. ステートごとの継続処理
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
                    ProcessHookMovement();
                }
                break;

            case HookState.Reeling: // 引き寄せ中
                if (targetBullet != null)
                {
                    ProcessReelingObject();
                    UpdateRopeVisual(targetBullet.transform.position);
                }
                break;

            case HookState.Holding: // 保持中
                if (targetBullet != null)
                {
                    if (lineRenderer != null) lineRenderer.enabled = false;
                    targetBullet.transform.position = firePoint.position;
                    targetBullet.transform.rotation = firePoint.rotation;
                }
                break;

            case HookState.Momentum:
                ProcessMomentumMovement();
                break;
        }

       
            TryEndLocomotion();
        
    }

    // --- Recoil Jump (RepulseProviderのロジック) ---
    void RecoilJump()
    {
        // フック中などは誤爆防止のためキャンセルするか、あるいはフックを強制解除して飛ぶか選べます。
        // 今回は「フック中でも強制的にキャンセルして飛ぶ」挙動にします。
        if (currentState != HookState.None && currentState != HookState.Momentum)
        {
            ReleaseHook(); // フックを強制解除
        }

        if (rightControllerTransform == null || gravityProvider == null) return;

        // 1. ロコモーション開始
        if (TryPrepareLocomotion())
        {
            if (TryStartLocomotionImmediately())
            {
                // 2. 落下リセット & ベクトル計算
                gravityProvider.ResetFallForce();

                // コントローラーの逆方向へ飛ぶ
                Vector3 recoilVector = -rightControllerTransform.forward * repulseForce;

                // 慣性移動用に現在の速度も上書きする（フックの勢いなどをキャンセルして上書き）
                currentVelocity = recoilVector;

                // Impulse移動
                movement.motion = recoilVector;

                // 3. 移動実行
                TryQueueTransformation(movement);

                // 飛んだ後は「慣性モード」に移行して、空中で自然に減速・着地できるようにする
                currentState = HookState.Momentum;
            }
        }
        // RecoilJumpは一瞬の力なので、次のフレームからはMomentumに任せる
        // ここではTryEndLocomotionを呼ばず、Updateの最後でMomentumとして処理させる
    }

    // --- 以下、既存のフック関連ロジック ---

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

    public void OnHookHit(GameObject hitObject, Vector3 hitPosition)
    {
        if (currentState != HookState.Fired) return;

        RepulseBullet bullet = hitObject.GetComponent<RepulseBullet>();
        if (bullet != null)
        {
            targetBullet = bullet;
            targetBullet.OnGrabbed();
            currentState = HookState.Reeling;
            if (currentHookInstance != null) Destroy(currentHookInstance);
        }
        else
        {
            currentState = HookState.Hooked;
            hookedTargetPosition = hitPosition;
            if (characterController != null) currentVelocity = characterController.velocity;
        }
    }

    // 古いシグネチャの互換性用
    public void OnHookHit(Vector3 hitPosition) {

        // 引数がない場合は「ただの壁」とみなして処理する
        if (currentState != HookState.Fired) return;

        currentState = HookState.Hooked;
        hookedTargetPosition = hitPosition;

        if (characterController != null)
        {
            currentVelocity = characterController.velocity;
        }
    }

    public void OnHookMissed()
    {
        if (currentState == HookState.Fired) ResetHookState();
    }

    void ProcessReelingObject()
    {
        if (targetBullet == null) { ResetHookState(); return; }
        targetBullet.transform.position = Vector3.MoveTowards(
            targetBullet.transform.position, firePoint.position, reelSpeed * Time.deltaTime);

        if (Vector3.Distance(targetBullet.transform.position, firePoint.position) < 0.1f)
        {
            currentState = HookState.Holding;
            targetBullet.transform.parent = firePoint;
            targetBullet.transform.localPosition = Vector3.zero;
            targetBullet.transform.localRotation = Quaternion.identity;
        }
    }

    // 掴んでいる弾を撃つ
    void ShootHeldBullet()
    {
        if (targetBullet == null) return;

        Vector3 shotVelocity = firePoint.forward * shotForce;
        targetBullet.OnShot(shotVelocity);

        targetBullet = null;
        ResetHookState(); // 撃ったらIdleに戻る
    }

    void ReleaseHook()
    {
        if (currentState == HookState.Holding)
        {
            if (targetBullet != null)
            {
                targetBullet.transform.parent = null;
                targetBullet.Rb.isKinematic = false;
                targetBullet = null;
            }
            ResetHookState();
        }
        else if (currentState == HookState.Hooked)
        {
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
        targetBullet = null;
        TryEndLocomotion();
    }

    void ProcessHookMovement()
    {
        if (TryPrepareLocomotion() && TryStartLocomotionImmediately())
        {
            Vector3 myPos = mediator.xrOrigin.transform.position;
            Vector3 directionToTarget = hookedTargetPosition - myPos;
            Vector3 pullVector = directionToTarget.normalized * pullForce;

            currentVelocity = Vector3.Lerp(currentVelocity, currentVelocity + pullVector, Time.deltaTime * 3.0f);
            currentVelocity *= (1f - drag * Time.deltaTime);

            if (gravityProvider != null) gravityProvider.ResetFallForce();
            movement.motion = currentVelocity * Time.deltaTime;
            TryQueueTransformation(movement);
        }
    }

    void ProcessMomentumMovement()
    {
        if (TryPrepareLocomotion() && TryStartLocomotionImmediately())
        {
            currentVelocity += Physics.gravity * Time.deltaTime;
            currentVelocity *= (1f - (drag * 0.5f) * Time.deltaTime);
            movement.motion = currentVelocity * Time.deltaTime;
            TryQueueTransformation(movement);

            if (characterController != null && characterController.isGrounded) ResetHookState();
            else if (gravityProvider != null) gravityProvider.ResetFallForce();
        }
        else
        {
            TryEndLocomotion();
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