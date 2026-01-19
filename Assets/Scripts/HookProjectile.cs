using UnityEngine;

public class HookProjectile : MonoBehaviour
{
    private ActionInputManager _manager;
    private LayerMask _layerMask;
    private Vector3 _velocity;
    private float _maxDistance;
    private Vector3 _startPos;

    public void Initialize(ActionInputManager manager, LayerMask mask, Vector3 velocity, float maxDistance)
    {
        //Debug.Log("Hook弾生成");

        _manager = manager;
        _layerMask = mask;
        _velocity = velocity;
        _maxDistance = maxDistance;
        _startPos = transform.position;

        // 初速を与える（Rigidbodyを使う場合）
        if (TryGetComponent<Rigidbody>(out var rb))
        {
            rb.linearVelocity = _velocity;
        }
    }

    private void Update()
    {
        //Debug.Log("弾生存");


        // 最大射程を超えたら消滅
        if (Vector3.Distance(_startPos, transform.position) > _maxDistance)
        {
            //Debug.Log("最大射程を超え消滅");
            _manager.OnHookMissed();
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_manager == null) return;

        // レイヤー判定
        if (((1 << other.gameObject.layer) & _layerMask) != 0)
        {
            Debug.Log($"トリガー衝突: {other.gameObject.name}");

            // 衝突地点の代用案：
            // 相手のコライダー表面で、自分の現在地に最も近い点を計算
            Vector3 hitPoint = other.ClosestPoint(transform.position);

            _manager.OnHookHit(other.gameObject, hitPoint);
            Destroy(gameObject);
        }
        else
        {
            Debug.Log($"消滅原因: 衝突失敗/レイヤー不一致 (相手: {other.gameObject.name}, レイヤー: {other.gameObject.layer})");
            _manager.OnHookMissed();
            Destroy(gameObject);
        }
    }
}