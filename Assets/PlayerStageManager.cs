using UnityEngine;

public class PlayerStageManager : MonoBehaviour
{
    [SerializeField]
    private Transform _player;
    [SerializeField]
    private ActionProvider _actionProvider;


    private void Start()
    {
        _player = GetComponent<Transform>();
        _actionProvider = GetComponent<ActionProvider>();
    }
    //void Update()
    //{
    //    if(_player.transform.position.y< _returnY)
    //    {
    //        _player.transform.position = _startPosition.position;

    //        _actionProvider.VelocityZero();
    //    }
    //}
}
