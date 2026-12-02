using UnityEngine;
using UnityEngine.InputSystem; // Input Systemを使用

public class VRHandMenu : MonoBehaviour
{
    [Header("参照設定")]
    [SerializeField] private GameObject menuCanvas;    // 表示させるCanvas
    [SerializeField] private Transform leftHand;       // 左手のコントローラー(Transform)
    [SerializeField] private InputActionProperty displayAction; // ボタン入力設定

    [Header("調整用パラメータ")]
    [SerializeField] private Vector3 positionOffset = new Vector3(0, 0.2f, 0.1f); // 手元からのズレ
    [SerializeField] private Vector3 rotationOffset = new Vector3(45, 0, 0);     // 角度の微調整

    void Update()
    {
        // ボタンが「押されているか」を判定 (ReadValue > 0.1f)
        // 押し続けで表示したい場合はこちら。トグルにしたい場合は別の書き方になります。
        if (displayAction.action.ReadValue<float>() > 0.1f)
        {
            ShowMenu();
        }
        else
        {
            HideMenu();
        }
    }

    void ShowMenu()
    {
        if (menuCanvas.activeSelf == false) menuCanvas.SetActive(true);

        // メニューを左手の位置に合わせる
        // 手の向きに合わせて回転も同期させる
        menuCanvas.transform.position = leftHand.TransformPoint(positionOffset);
        menuCanvas.transform.rotation = leftHand.rotation * Quaternion.Euler(rotationOffset);
    }

    void HideMenu()
    {
        if (menuCanvas.activeSelf == true) menuCanvas.SetActive(false);
    }
}