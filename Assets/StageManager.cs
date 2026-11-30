using UnityEngine;
using System.Collections.Generic;

public class StageManager : MonoBehaviour
{
    public static StageManager Instance;

    [Header("ステージPrefabのリスト")]
    [SerializeField] private List<GameObject> stagePrefabs;

    [Header("プレイヤーの参照")]
    [SerializeField] private GameObject player;
    [SerializeField] private ActionProvider _actionProvider;

    public float resetHigh = -20f;

    private int currentStageIndex = 0;
    private GameObject currentStageObject;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        LoadStage(currentStageIndex);
    }

    private void FixedUpdate()
    {
        if (player.transform.position.y< resetHigh) 
        {
            StageData data = currentStageObject.GetComponent<StageData>();
            if (data != null)
            {
                player.transform.position = data.StartPosition;
                _actionProvider.VelocityZero(); 

                Debug.Log("プレイヤーが落下したため、スタート地点にリセットされました。");
            }
        }
    }

    public void NextStage()
    {
        currentStageIndex++;

        if (currentStageIndex < stagePrefabs.Count)
        {
            LoadStage(currentStageIndex);
        }
        else
        {
            Debug.Log("全ステージクリア！");
        }
    }

    private void LoadStage(int index)
    {
        // 古いステージがあれば削除
        if (currentStageObject != null)
        {
            Destroy(currentStageObject);
        }

        // 新しいステージを生成
        currentStageObject = Instantiate(stagePrefabs[index]);

        // StageDataからスタート地点を取得してプレイヤーを移動
        StageData data = currentStageObject.GetComponent<StageData>();
        if (data != null)
        {
            player.transform.position = data.StartPosition;
        }
    }
}