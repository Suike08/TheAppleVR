using UnityEngine;
using UnityEngine.UI;

public class Crosshair : MonoBehaviour
{
    [SerializeField] private Image crosshairUI;
    [SerializeField] private Camera cam;
    [SerializeField] private float changeDistance = 100f;

    void Update()
    {
        RaycastHit hit;

        Debug.DrawRay(cam.transform.position, cam.transform.forward * 100, Color.blue);

        //当たったオブジェクトを確認
        
        if (Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, 100f))
        {
            if (hit.collider.gameObject.tag == "attObj")
            {
                if (hit.distance <= changeDistance)
                    crosshairUI.color = Color.red;
            }
            if (hit.collider.gameObject.tag == "pullObj")
            {
                if (hit.distance <= changeDistance)
                    crosshairUI.color = Color.cyan;
            }

        }
        else
            crosshairUI.color = Color.white;
    }
}