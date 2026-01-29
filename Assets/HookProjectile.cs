using UnityEngine;

// 飛んでいくフック弾にアタッチするスクリプト
public class HookProjectile : MonoBehaviour
{
    private ActionProvider actionProvider; // 統合されたプロバイダーへの参照
    private LayerMask hookableLayers;       // 刺さるレイヤー
    private Rigidbody rb;
    private bool hasHit = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    // 発射時に ActionProvider から呼び出される初期化処理
    public void Initialize(ActionProvider _provider, LayerMask _layers, Vector3 launchVelocity)
    {
        actionProvider = _provider;
        hookableLayers = _layers;

        if (rb != null)
        {
            rb.linearVelocity = launchVelocity; // 初速を与える
        }

        // 向きを進行方向に向ける
        if (launchVelocity != Vector3.zero)
            transform.forward = launchVelocity.normalized;
    }

    // 物理的な衝突時の処理（壁やオブジェクトに当たった時）
    private void OnCollisionEnter(Collision collision)
    {
        if (hasHit || actionProvider == null) return;

        // レイヤー判定：フック可能なレイヤーかチェック
        if (((1 << collision.gameObject.layer) & hookableLayers) != 0)
        {
            HandleHit(collision.gameObject, collision.contacts[0].point);
        }
        else
        {
            // 刺さらないものに当たったら失敗として消える
            actionProvider.OnHookMissed();
            Destroy(gameObject);
        }
    }

    // トリガー判定（必要に応じて使用）
    private void OnTriggerEnter(Collider other)
    {
        if (hasHit || actionProvider == null) return;
        if (other.CompareTag("Player")) return;

        if (((1 << other.gameObject.layer) & hookableLayers) != 0)
        {
            HandleHit(other.gameObject, transform.position);
        }
    }

    // 共通のヒット処理
    private void HandleHit(GameObject hitObject, Vector3 hitPoint)
    {
        hasHit = true;

        // 1. 物理挙動を止めて固定
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        // 2. 相手にくっつける（動くオブジェクト対策）
        transform.position = hitPoint;
        transform.SetParent(hitObject.transform);

        // 3. ActionProvider に通知
        // ここで当たった「GameObject」を渡すことで、相手が弾か壁かを判別させる
        actionProvider.OnHookHit(hitObject, hitPoint);
    }
}