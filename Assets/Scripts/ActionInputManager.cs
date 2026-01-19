using UnityEngine;
using UnityEngine.InputSystem;

using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;




public class ActionInputManager : MonoBehaviour
{
    [Header("Input Actions")]
    public InputActionReference triggerAction;
    public InputActionReference gripAction;

    [Header("Hook Settings")]
    public GameObject hookPrefab;
    public float launchForce = 30f;
    public float maxDistance = 50f;
    public LayerMask hookableLayers;
    public Transform firePoint;

    [Header("Modules")]
    public GrappleLocomotionProvider grappleModule;
    public ObjectReelHandler reelModule;
    public RecoilJumpProvider recoilModule;
    public LineRenderer ropeVisual;

    private GameObject _currentHook;
    private Vector3 _savedHitPoint;// 壁に刺さった位置を記憶する変数

    void Update()
    {
        // グリップボタンでフック発射・停止
        if (gripAction != null && gripAction.action.WasPerformedThisFrame())
        {
            ShootHook();
            Debug.Log("ShootHook");

        }
        if (gripAction != null && gripAction.action.WasReleasedThisFrame())
        {
            grappleModule.StopGrapple();
            Debug.Log("StopGrapple");

            if (ropeVisual != null) ropeVisual.enabled = false;
        }

        // トリガーボタンでリール（引き寄せ）またはリコイルジャンプ
        if (triggerAction != null && triggerAction.action.WasPerformedThisFrame())
        {
            if (reelModule.IsHolding)
            {
                reelModule.Shoot();
                Debug.Log("reelModule.Shoot()");

            }
            else
            {
                recoilModule.ExecuteJump(ref grappleModule.currentVelocity);
                Debug.Log($"recoilModule.ExecuteJump("+grappleModule.currentVelocity+")");

            }
        }

        UpdateRope();
    }
    // --- ここまで Update ---

    void ShootHook()
    {
        if (_currentHook != null) Destroy(_currentHook);

        _currentHook = Instantiate(hookPrefab, firePoint.position, firePoint.rotation);
        var projectile = _currentHook.GetComponent<HookProjectile>();

        if (projectile != null)
        {
            projectile.Initialize(this, hookableLayers, firePoint.forward * launchForce, maxDistance);
        }

        if (ropeVisual != null) ropeVisual.enabled = true;
    }

    public void OnHookHit(GameObject hitObject, Vector3 hitPoint)
    {
        // 【追加】もしフックが当たった瞬間に、すでにボタンが離されていたら無視する
        if (gripAction != null && !gripAction.action.IsPressed())
        {
            Debug.Log("刺さったけどボタンが離されているので無視します");
            OnHookMissed();
            return;
        }

        Debug.Log($"マネージャー：ヒット報告を受けました。地点: {hitPoint}");
        if (hitObject.TryGetComponent<RepulseBullet>(out var bullet))
        {
            Debug.Log("マネージャー：弾回収開始を命令します");
            reelModule.StartReeling(bullet);
        }
        else
        {
            Debug.Log("マネージャー：グラップル開始を命令します");
            grappleModule.StartGrapple(hitPoint);
            _savedHitPoint = hitPoint;
        }
    }

    public void OnHookMissed()
    {
        if (ropeVisual != null) ropeVisual.enabled = false;
    }

    void UpdateRope()
    {
        // 必要なパーツが揃っていない、またはロープが無効なら何もしない
        if (ropeVisual == null || !ropeVisual.enabled || firePoint == null) return;

        // ロープの「始点（インデックス0）」を常に銃口の位置にする
        ropeVisual.SetPosition(0, firePoint.position);

        // ロープの「終点（インデックス1）」を状態によって決める
        if (_currentHook != null)
        {
            // フック弾がまだ飛んでいる
            // 終点:飛んでいる弾の現在位置
            ropeVisual.SetPosition(1, _currentHook.transform.position);
        }
        else if (grappleModule != null && grappleModule.IsGrappling)
        {
            // 弾は消えたが、壁に刺さって引っ張っている最中
            // 終点:記憶しておいた衝突地点
            ropeVisual.SetPosition(1, _savedHitPoint);
        }
    }
}