using UnityEngine;

// 飛んでいくフック弾にアタッチするスクリプト
public class HookProjectile : MonoBehaviour
{
    private GrapplingHookProvider provider; // 本体への参照
    private LayerMask hookableLayers;       // 刺さるレイヤー
    private Rigidbody rb;
    private bool hasHit = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    // 発射時に本体から呼び出される初期化処理
    public void Initialize(GrapplingHookProvider _provider, LayerMask _layers, Vector3 launchVelocity)
    {
        provider = _provider;
        hookableLayers = _layers;
        rb.linearVelocity = launchVelocity; // 初速を与える
        // 向きを進行方向に向ける（見た目を良くするため）
        if (launchVelocity != Vector3.zero) transform.forward = launchVelocity;
    }

    //何かに触れた瞬間の処理（IsTrigger有効時）
    void OnTriggerEnter(Collider other)
    {
        if (hasHit) return; // 既に当たっていたら無視
        if (other.CompareTag("Player")) return;// Playerには当たらないようにする

        // 当たったオブジェクトが「Hookable」レイヤーに含まれているかチェック
        // (ビット演算を使ってレイヤーマスクと照らし合わせています)
        if (((1 << other.gameObject.layer) & hookableLayers) != 0)
        {
            AttachHook(other.transform);
        }
        else
        {
            // 刺さらないものに当たったら消える
            Destroy(gameObject);
            if (provider != null) provider.OnHookMissed();
        }
    }

    // フックが刺さった時の処理
    void AttachHook(Transform targetTransform)
    {
        hasHit = true;

        // 物理演算を停止してその場に固定
        rb.linearVelocity = Vector3.zero;
        rb.isKinematic = true;

        // 当たったオブジェクトの子要素にする（動く床などに対応するため）
        transform.SetParent(targetTransform);

        // 本体に「刺さったよ！」と位置を報告
        if (provider != null)
        {
            provider.OnHookHit(transform.position);
        }
    }
}