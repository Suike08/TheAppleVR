using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class RayHitInfo : MonoBehaviour
{
    public XRRayInteractor rayInteractor;

    void Awake()
    {
        rayInteractor = GetComponent<XRRayInteractor>();
    }

    void Update()
    {
        // 3Dオブジェクト（コライダー）の検知
        if (rayInteractor.TryGetCurrent3DRaycastHit(out RaycastHit hit))
        {
            Debug.Log($"3Dオブジェクトを検知: {hit.collider.name}");
        }

        // UI要素（ボタンなど）の検知
        if (rayInteractor.TryGetCurrentUIRaycastResult(out RaycastResult uiHit))
        {
            Debug.Log($"UIヒット: {uiHit.gameObject.name}");
        }


    }
}