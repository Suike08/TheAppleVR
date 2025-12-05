using UnityEngine;
using UnityEngine.UI;


public class Gauge_Admin : MonoBehaviour
{

    [SerializeField]
    GameObject _repGauge;
    [SerializeField]
    GameObject _attGauge;
    [SerializeField]
    PlayerController _player;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
    }

    // Update is called once per frame
    void Update()
    {
        float att = _player._attraction;
        float rep = _player._repulsion;

        _repGauge.GetComponent<Image>().fillAmount = (_player._repulsion / _player._maxRepulsion);
        //_attGauge.GetComponent<Image>().fillAmount = (_player._attraction / _player._maxAttraction);
        _attGauge.GetComponent<Image>().fillAmount = (_player.GetPlayerVelocityMag() / _player._maxAttraction);


    }
}
