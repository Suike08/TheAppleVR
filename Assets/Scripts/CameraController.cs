using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [SerializeField, Header("感度")] 
    public float _mouseSensitivity;

    [SerializeField, Header("プレイヤー")]
    public GameObject _player;

    [SerializeField,Header("カメラとの距離")]
    private float _dist;

    [SerializeField, Header("プレイヤーとの高さ")]
    public float _heightOffset;

    private float _xRotation = 0f;
    private float _yRotation = 0f;

    void Start()
    {
        // カーソルキーを非表示にする。
        Cursor.lockState = CursorLockMode.Locked;

        transform.position = _player.transform.position + Vector3.up * _heightOffset;
    }

    void Update()
    {
        float mouseX = Input.GetAxis("Mouse X") * _mouseSensitivity * Time.deltaTime; // 左右の動き
        float mouseY = Input.GetAxis("Mouse Y") * _mouseSensitivity * Time.deltaTime; // 上下の動き
                                                                                     
        // 回転角更新
        _xRotation -= mouseY;
        _xRotation = Mathf.Clamp(_xRotation, -89f, 89f); // 上下角の制限

        _yRotation += mouseX;

        // カメラの位置と向きを更新
        Quaternion rotation = Quaternion.Euler(_xRotation, _yRotation, 0f);
        Vector3 offset = rotation * new Vector3(0f, 0f, -_dist);

        transform.position = _player.transform.position +Vector3.up*_heightOffset+ offset;
        transform.LookAt(_player.transform.position + Vector3.up * _heightOffset);

    }
}
