using UnityEngine;
using UnityEngine.InputSystem;

public class ResultReturnFade : MonoBehaviour
{
    [SerializeField] private FadeManager fadeManager;
    [SerializeField] private string startSceneName = "Start";

    void Update()
    {
        if (Mouse.current?.leftButton.wasPressedThisFrame == true)
        {
            fadeManager.FadeAndLoad(startSceneName);
        }
    }
}
