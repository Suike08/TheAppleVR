using UnityEngine;

public class PlayerCollider : MonoBehaviour
{
    [SerializeField,Header("LayerMask")]
    public LayerMask groundLayer;

    [SerializeField, Header("プレイヤー")]
    public PlayerController _player;

    [SerializeField, Header("反射減衰率")]
    private float reflectionDamping;

    private Vector3 _preposition;   // 前回のポジション

    private void FixedUpdate()
    {
        RaycastHit hit;

        if (Physics.Linecast(_preposition, _player.transform.position, out hit, groundLayer))
        {
            // 衝突処理
            Debug.Log("衝突かつすり抜け");
            // 衝突面の法線で反射
            //_player.SetPlayerVelocity(Vector3.Reflect(_player.GetPlayerVelocity(), hit.normal));→減衰を考慮していないためコメントアウト

            Vector3 reflectedVelocity = Vector3.Reflect(_player.GetPlayerVelocity(), hit.normal);
            _player.SetPlayerVelocity(reflectedVelocity * reflectionDamping);
        }

        _preposition = _player.transform.position;

    }


}
