using UnityEngine;

public class StageData : MonoBehaviour
{
    // スタート地点をインスペクターで指定できるようにする
    [SerializeField] private Transform startPoint;
    public Vector3 StartPosition => startPoint.position;
}