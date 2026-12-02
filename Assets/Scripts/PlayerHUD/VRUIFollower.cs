using UnityEngine;

public class VRUIFollower : MonoBehaviour
{
    [Header("設定")]
    [SerializeField] private Transform targetCamera; // XR RigのMain Camera
    [SerializeField] private float distance = 2.0f;   // プレイヤーからの距離
    [SerializeField] private float followSpeed = 5.0f; // 追従速度
    [SerializeField] private Vector3 offset = new Vector3(0, -0.2f, 0); // 少し低めに配置

    void Update()
    {
        // 目標位置の計算 (カメラの前方一定距離)
        Vector3 targetPosition = targetCamera.position + (targetCamera.forward * distance) + offset;

        // 位置をスムーズに移動 (Lerp)
        transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * followSpeed);

        // 常にカメラの方を向かせる (回転)
        // 自身の向きをカメラの方向に合わせる（UIの正面がカメラを向くように）
        Quaternion targetRotation = Quaternion.LookRotation(transform.position - targetCamera.position);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * followSpeed);
    }
}