using UnityEngine;

public class ResultReturnFade : MonoBehaviour
{
    [SerializeField] private FadeManager fadeManager;
    [SerializeField] private string startSceneName = "Start";

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            fadeManager.FadeAndLoad(startSceneName);
        }
    }
}
