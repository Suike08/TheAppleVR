using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class FadeManager : MonoBehaviour
{
    [SerializeField] private Image fadeImage;
    [SerializeField] private float fadeTime = 1f;
    [SerializeField] private bool playFadeInOnStart = true;

    private void Start()
    {
        if (playFadeInOnStart)
        {
            StartCoroutine(FadeIn());
        }
    }

    public void FadeAndLoad(string sceneName)
    {
        StartCoroutine(FadeOut(sceneName));
    }

    // フェードイン（黒 → 透明）
    IEnumerator FadeIn()
    {
        float t = 0;
        Color c = fadeImage.color;
        c.a = 1;
        fadeImage.color = c;

        while (t < fadeTime)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(1f, 0f, t / fadeTime);
            fadeImage.color = c;
            yield return null;
        }
    }

    // フェードアウト（透明 → 黒 → ロード）
    IEnumerator FadeOut(string sceneName)
    {
        float t = 0;
        Color c = fadeImage.color;
        c.a = 0;
        fadeImage.color = c;

        while (t < fadeTime)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(0f, 1f, t / fadeTime);
            fadeImage.color = c;
            yield return null;
        }

        SceneManager.LoadScene(sceneName);
    }
}

