using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{

   
    public enum ATTRACT_STATE
    {
        None,
        Aiming,
        Pulling
    }
    ATTRACT_STATE _attState;

    [SerializeField, Header("コントローラー設定")]
    public GameObject _rightController;
    public GameObject _leftController;


    [SerializeField, Header("引力")]
    public float _attraction;
    public float _maxAttraction;
    public float _attractionRange;
    public GameObject _attractionTargetMark;

    [SerializeField, Header("斥力")]
    public float _repulsion;
    public float _maxRepulsion;
    public float _MaxchargeTime;   // 最大チャージまでの時間
    private float _chargeTimer;  // 現在のチャージ時間
    private float _chargeAmount; // 0 ～ 1
    private bool _isCharging;



    [SerializeField, Header("カメラ")]
    public Camera _camera;

    [SerializeField, Header("マテリアル")]
    public Material _material;


    [Header("Shoot Settings")]
    public Transform _holdPoint;     // プレイヤーの前の位置
    public GameObject _projectilePrefab;
    private GameObject _pullingTarget;       // 引っ張っている対象
    private GameObject _holdItem;            // 取得アイテム
    public Vector3 _holdOffset = new Vector3(0, 1.0f, -1.5f);

    private Rigidbody _rb;

    [SerializeField, Header("ライン")]
    private LineRenderer _lineRenderer;

    [HideInInspector]
    private float _playerVelocity;   // プレイヤーの速度UIにて使用



    void Start()
    {
        _rb = GetComponent<Rigidbody>();
        //_lineRenderer = GetComponent<LineRenderer>();
        _lineRenderer.material = _material;
        _lineRenderer.enabled = false;
        _attractionTargetMark.SetActive(false);

        _chargeTimer = 0.0f;
        _chargeAmount = 0.0f;
        _isCharging = false;

        _attState = ATTRACT_STATE.None;
    }

    void Update()
    {

        RaycastHit hit;
        //Debug.DrawRay(transform.position, transform.forward * 60, Color.red);


        // 右クリック押下
        if (InputManagerLR.ThumbstickR_OnPress())
        {
            switch (_attState)
            {
                case ATTRACT_STATE.None:
                    //レイを飛ばして当たったオブジェクトを確認
                    if (Physics.Raycast(_camera.transform.position, _camera.transform.forward, out hit, _attractionRange))
                    {
                        //当たったオブジェクトを確認
                        if (hit.collider.gameObject.tag == "attObj")
                        {
                            // 引力マークセット
                            _attractionTargetMark.SetActive(true);
                            _attractionTargetMark.transform.parent = hit.collider.transform;
                            _attractionTargetMark.transform.position = hit.point;
                            _attState = ATTRACT_STATE.Aiming;
                        }

                        //当たったオブジェクトを確認
                        if (hit.collider.gameObject.tag == "pullObj")
                        {
                            _pullingTarget = hit.collider.gameObject;
                        }
                    }
                    break;


            }
        }

        // 右クリック長押し
        if (Input.GetMouseButton(1))
        {
            switch (_attState)
            {
                case ATTRACT_STATE.Aiming:
                    _attState = ATTRACT_STATE.Pulling;
                    Debug.Log("万象天引！");
                    break;
                case ATTRACT_STATE.Pulling:
                    // 引力処理
                    Vector3 direction = (_attractionTargetMark.transform.position - transform.position);

                    float distance = direction.magnitude;

                    

                    // 一旦到達判定距離を2mに設定,到達したら引力解除
                    if (distance < 2.0f)    
                    {
                        _attState = ATTRACT_STATE.None;
                        _attractionTargetMark.SetActive(false);
                        _playerVelocity = 0;
                        _lineRenderer.enabled = false;

                        Debug.Log("到達！");
                        break;
                    }

                    // 引っ張る対象が画面外に出ると解除
                    Vector3 screenPoint = _camera.WorldToViewportPoint(_attractionTargetMark.transform.position);
                    if (screenPoint.x < -0.2 || screenPoint.x > 1.2 || screenPoint.y < -0.25 || screenPoint.y > 1.25 || screenPoint.z < 0)
                    {
                        _attState = ATTRACT_STATE.None;
                        _attractionTargetMark.SetActive(false);
                        _playerVelocity = 0;
                        _lineRenderer.enabled = false;

                        Debug.Log("画面外！");
                        break;
                    }

                    // 方向ベクトルを正規化
                    direction.Normalize();


                    // 引っ張る方向に引力をかける
                    Vector3 pullVelocity = direction * _attraction;

                    // 補間でスムーズに移動
                    _rb.linearVelocity = Vector3.Lerp(_rb.linearVelocity, _rb.linearVelocity + pullVelocity, Time.deltaTime * 3.0f);
                    _playerVelocity = _rb.linearVelocity.magnitude;

                    // 線の描画
                    _lineRenderer.enabled = true;
                    _lineRenderer.SetPosition(0, _attractionTargetMark.transform.position);
                    _lineRenderer.SetPosition(1, transform.position);
                    break;
            }

        }

        // 右クリック長押し解除
        if (Input.GetMouseButtonUp(1))
        {
            _attState = ATTRACT_STATE.None;
            _attractionTargetMark.SetActive(false);
            _playerVelocity = 0;
            _lineRenderer.enabled = false;

            Debug.Log("解除！");

        }

        if (_holdItem == null)
        {
            // 左クリ長押し開始
            if (Input.GetMouseButtonDown(0))
            {
                _isCharging = true;
                _chargeTimer = 0f;
                Debug.Log("チャージ開始! : "+_repulsion);

            }
            // 左クリ長押し→斥力チャージ(押し出す、引き離す)
            if (_isCharging && Input.GetMouseButton(0))
            {
                _chargeTimer += Time.deltaTime;

                // 時間を 0～1 に正規化
                float t = Mathf.Clamp01(_chargeTimer / _MaxchargeTime);
                _chargeAmount = EaseOutQuad(t);
                _repulsion = _maxRepulsion * _chargeAmount;
                Debug.Log("チャージ中! : "+_repulsion);
            }
            // 左クリ解放→斥力発動
            if (Input.GetMouseButtonUp(0))
            {

                Debug.Log("斥力! : " + _repulsion);
                _rb.AddForce(_camera.transform.forward * -(_repulsion), ForceMode.Impulse);
                _repulsion = 0;
                _isCharging = false;
            }
        }
        else
        {
            // 所持中に左クリ長押し開始
            if (Input.GetMouseButtonDown(0))
            {
                _isCharging = true;
                _chargeTimer = 0f;
                Debug.Log("チャージ開始! : " + _repulsion);

            }
            // 所持中に左クリ長押し→斥力チャージ(押し出す、引き離す)
            if (Input.GetMouseButton(0))
            {
                _chargeTimer += Time.deltaTime;

                // 時間を 0～1 に正規化
                float t = Mathf.Clamp01(_chargeTimer / _MaxchargeTime);
                _chargeAmount = EaseOutQuad(t);
                _repulsion = _maxRepulsion * _chargeAmount; Debug.Log("射出チャージ! : "+_repulsion);
            }
            // // 所持中に左クリ解放→斥力発動
            if (Input.GetMouseButtonUp(0))
            {
                Debug.Log("射出! : " + _repulsion);

                ShootItem();
                _repulsion = 0;
                _isCharging = false;

            }
        }
      


        // 対象を引っ張っているなら移動させる
        if (_pullingTarget != null)
        {
            MoveTargetToPlayer();
        }


    }

    void LateUpdate()
    {
        UpdateHoldPointPosition();
    }


    public void SetPlayerVelocity(Vector3 vel)
    {
        _rb.linearVelocity = vel;
    }

    public Vector3 GetPlayerVelocity()
    {
        return _rb.linearVelocity;
    }

    public float GetPlayerVelocityMag()
    {
        return _playerVelocity;
    }


    void MoveTargetToPlayer()
    {
        // モノをプレイヤーへ移動
        _pullingTarget.transform.position =
            Vector3.MoveTowards(
                _pullingTarget.transform.position,
                transform.position,
                _attraction * Time.deltaTime);

        // 一定距離まで来たら停止・取得
        if (Vector3.Distance(_pullingTarget.transform.position, transform.position) < 2.0f)
        {
            Itemize(_pullingTarget.gameObject);

            _pullingTarget = null;
            Debug.Log("タゲなし");


        }
    }

    void Itemize(GameObject obj)
    {
        // 元のオブジェクトを削除してアイテム化
        // 見た目用に _holdPoint の子として生成
        _holdItem = Instantiate(_projectilePrefab, _holdPoint.position, _holdPoint.rotation);
        _holdItem.transform.SetParent(_holdPoint);

        Collider col = _holdItem.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        Rigidbody rb = _holdItem.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
        Destroy(obj);
    }

    void ShootItem()
    {
        // 見た目用オブジェクトを完全に開放
        _holdItem.transform.SetParent(null);

        Collider col = _holdItem.GetComponent<Collider>();
        if (col != null) col.enabled = true;


        Rigidbody rb = _holdItem.GetComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = true;

        // カメラ前方に力を加えて射出
        rb.AddForce(_camera.transform.forward * _repulsion, ForceMode.Impulse);

        // 所持解除
        _holdItem = null;
        Debug.Log("手放した！");
    }

    void UpdateHoldPointPosition()
    {
        // カメラを使って位置決め
        _holdPoint.position =
            _camera.transform.position +
            _camera.transform.forward * _holdOffset.z +
            _camera.transform.right * _holdOffset.x +
            _camera.transform.up * _holdOffset.y;

    }

    float EaseOutQuad(float t)
    {
        return 1 - (1 - t) * (1 - t);
    }
}



