using UnityEngine;

// 飛んでいくフック弾にアタッチするスクリプト
public class HookProjectile : MonoBehaviour
{
    // Legacy projectile used by older sample scenes. The current rig uses RayGrappleHook.
    public System.Action<GameObject, Vector3> Hit;
    public System.Action Missed;
    private LayerMask hookableLayers;       // 刺さるレイヤー
    private Rigidbody rb;
    private bool hasHit = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    // 旧シーン用の物理弾。現在のXR Originのフック判定では使用しない。
    public void Initialize(LayerMask _layers, Vector3 launchVelocity)
    {
        hookableLayers = _layers;

        if (rb != null)
        {
            // The scene launches hooks at high speed; discrete detection can skip thin walls.
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.linearVelocity = launchVelocity; // 初速を与える
        }

        // 向きを進行方向に向ける
        if (launchVelocity != Vector3.zero)
            transform.forward = launchVelocity.normalized;
    }

    // 物理的な衝突時の処理（壁やオブジェクトに当たった時）
    private void OnCollisionEnter(Collision collision)
    {
        if (hasHit) return;

        // レイヤー判定：フック可能なレイヤーかチェック
        if (((1 << collision.gameObject.layer) & hookableLayers) != 0)
        {
            HandleHit(collision.gameObject, collision.contacts[0].point);
        }
        else
        {
            // 刺さらないものに当たったら失敗として消える
            Missed?.Invoke();
            Destroy(gameObject);
        }
    }

    // トリガー判定（必要に応じて使用）
    private void OnTriggerEnter(Collider other)
    {
        if (hasHit) return;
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

        // 3. 旧シーン側の購読者に通知
        // ここで当たった「GameObject」を渡すことで、相手が弾か壁かを判別させる
        Hit?.Invoke(hitObject, hitPoint);
    }
}
