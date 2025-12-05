using UnityEngine;

public class StartAppleController : MonoBehaviour
{
    [Header("Y²‰ñ“]‘¬“x")]
    public float rotateSpeed = 50f;

    [Header("ã‰º—h‚êİ’è")]
    public float floatHeight = 0.5f;   // —h‚ê‚é‚‚³
    public float floatSpeed = 2f;      // —h‚ê‚é‘¬‚³

    private float baseY;

    void Start()
    {
        baseY = transform.localPosition.y;
    }

    void Update()
    {
        float newY = baseY + Mathf.Sin(Time.time * floatSpeed) * floatHeight;
        transform.localPosition += new Vector3(
            0,
            newY,
            0
        );
    }
}
