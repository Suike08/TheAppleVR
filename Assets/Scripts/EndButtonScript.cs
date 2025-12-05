using UnityEngine;
using UnityEngine.UI;

public class EndButtonScript : MonoBehaviour
{
  public void OnClick()
    {
       

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;//ゲーム終了
#else
    Application.Quit();//ゲーム終了
#endif
        }
    
}
