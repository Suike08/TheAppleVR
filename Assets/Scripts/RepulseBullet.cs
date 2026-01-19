using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class RepulseBullet : MonoBehaviour
{
    public Rigidbody Rb { get; private set; }

    void Awake()
    {
        Rb = GetComponent<Rigidbody>();
    }

    // プレイヤーに掴まれたときの処理（物理演算をオフにするなど）
    public void OnGrabbed()
    {
        Rb.isKinematic = true; // 物理演算無効化
        // 必要ならColliderを無効化して手との干渉を防ぐ
    }

    // 射出されたときの処理
    public void OnShot(Vector3 velocity)
    {
        Rb.isKinematic = false; // 物理演算有効化
        transform.parent = null; // 親子関係解除
        Rb.linearVelocity = velocity; // Unity6以降は velocity ではなく linearVelocity 推奨
        // 古いUnityなら: Rb.velocity = velocity;
    }
}