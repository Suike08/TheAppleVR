using UnityEngine;
using UnityEngine.SceneManagement;

public class StartButtonScript : MonoBehaviour
{
    [SerializeField]
    public string nextSceneName;

    public void LoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning("Assign the Start button's Next Scene in the Inspector.", this);
            return;
        }

        int buildIndex = SceneUtility.GetBuildIndexByScenePath(sceneName);
        if (buildIndex >= 0)
        {
            SceneManager.LoadScene(buildIndex);
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning($"Scene '{sceneName}' is unavailable in the build's scene list.", this);
            return;
        }

        SceneManager.LoadScene(sceneName);
    }

    public void LoadScene()
    {
        LoadScene(nextSceneName);
    }
}
