using UnityEngine;

public class GoalArea : MonoBehaviour
{
    [SerializeField] private FadeManager fadeManager;
    //[SerializeField] private string nextScene = "Result";

    private void OnTriggerEnter(Collider other)
    {
        //if (other.CompareTag("pullObj"))
        //{
        //    fadeManager.FadeAndLoad(nextScene);
        //}

        if (other.CompareTag("Player"))
        {
            //fadeManager.FadeAndLoad(nextScene);

            StageManager.Instance.NextStage();
        }
    }
}