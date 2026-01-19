using UnityEngine;
using UnityEngine.InputSystem;
using Unity.XR.CoreUtils;

using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;

public class GrapplingHookProvider : LocomotionProvider
{


    [Header("Settings")]
    public GameObject hookPrefab;          // �t�b�N�e��Prefab
    public float launchForce = 30.0f;      // �e�̔��ˑ��x
    public float pullForce = 20.0f;        // ���͉���
    public float drag = 1.0f;              // ��C��R
    public float maxDistance = 50.0f;      // �t�b�N���͂��ő勗��
    public float stopDistance = 1.0f;      // �ڕW�̉����[�g����O�Ŏ~�܂邩
    public LayerMask hookableLayers;       // �t�b�N���h����I�u�W�F�N�g�̃��C���[


    [Header("Controller")]
    public Transform firePoint;
    public Transform rightControllerTransform; // �E�R���g���[���[�̈ʒu�i���[�v�̎n�_�j
    public LineRenderer lineRenderer;          // ���[�v�`��p�R���|�[�l���g

    [SerializeField]    
    private InputActionProperty gripAction;    // Grip�{�^���i�T�u�g���K�[�j


    private CharacterController characterController;
    private GravityProvider gravityProvider;
    private XROriginMovement movement = new XROriginMovement();


    // �t�b�N�̏�ԊǗ�
    private enum HookState { None, Fired, Hooked, Momentum}
    private HookState currentState = HookState.None;

    private GameObject currentHookInstance; // ���ݔ��ł���t�b�N�̃C���X�^���X
    private Vector3 hookedTargetPosition;   // �t�b�N���h�������ʒu

    private Vector3 currentVelocity;


    protected override void Awake()
    {
        base.Awake();
        gravityProvider = GetComponentInParent<GravityProvider>();

       
        if (lineRenderer != null) lineRenderer.positionCount = 2;
    }

    protected  void Start()
    {
        // XR Origin�ɂ���CharacterController���擾
        if (mediator != null && mediator.xrOrigin != null)
        {
            characterController = mediator.xrOrigin.GetComponent<CharacterController>();
        }
    }


    void Update()
    {
        // ���݂̏�Ԃ��m�F
        if (locomotionState != LocomotionState.Idle)
        {
            Debug.Log($"���݂̃X�e�[�g: {locomotionState}");
        }
        if (gripAction.action.WasPerformedThisFrame()) ShootHook();
        if (gripAction.action.WasReleasedThisFrame()) ReleaseHook();

        switch (currentState)
        {
            case HookState.Fired:
                if (currentHookInstance != null)
                    UpdateRopeVisual(currentHookInstance.transform.position);
                break;

            case HookState.Hooked:
                if (currentHookInstance != null)
                {
                    hookedTargetPosition = currentHookInstance.transform.position;
                    UpdateRopeVisual(hookedTargetPosition);
                    ProcessHookMovement(); // ��������ړ�
                }
                break;

            case HookState.Momentum:
                ProcessMomentumMovement(); // ��������̊����ړ�
                break;
        }

        TryEndLocomotion();
    }

    void ShootHook()
    {
        if (currentState != HookState.None && currentState != HookState.Momentum) return;
        if (hookPrefab == null || firePoint == null) return;

        if (currentHookInstance != null) Destroy(currentHookInstance);

        currentHookInstance = Instantiate(hookPrefab, firePoint.position, firePoint.rotation);
        HookProjectile projectile = currentHookInstance.GetComponent<HookProjectile>();
        if (projectile != null)
        {
            Vector3 launchVelocity = firePoint.forward * launchForce;
           
            
            //
            //projectile.Initialize(this, hookableLayers, launchVelocity);
        }

        currentState = HookState.Fired;
        if (lineRenderer != null) lineRenderer.enabled = true;
    }

    void ReleaseHook()
    {
        if (currentState == HookState.Hooked)
        {
            // �t�b�N��Ԃ��痣������u�����ړ����[�h�v�ֈڍs
            currentState = HookState.Momentum;
        }
        else
        {
            ResetHookState();
        }
        if (lineRenderer != null) lineRenderer.enabled = false;
        if (currentHookInstance != null) Destroy(currentHookInstance);
    }

    void ResetHookState()
    {
        currentState = HookState.None;
        if (TryEndLocomotion()) { } // ���R���[�V�����I��
    }

    public void OnHookHit(Vector3 hitPosition)
    {
        //Debug.Log("OnHookHit Called! ");
        if (currentState != HookState.Fired) return;

        currentState = HookState.Hooked;
        hookedTargetPosition = hitPosition;

        // �h�������u�ԁACharacterController�̑��x�������p��
        if (characterController != null)
        {
            currentVelocity = characterController.velocity;
        }
        else
        {
            currentVelocity = Vector3.zero;
        }
    }

    public void OnHookMissed()
    {
        if (currentState == HookState.Fired) ResetHookState();
    }

    // �t�b�N���̈ړ������i���������j
    void ProcessHookMovement()
    {
        if (TryPrepareLocomotion() && TryStartLocomotionImmediately())
        {

            Vector3 myPos = mediator.xrOrigin.transform.position;
            Vector3 directionToTarget = hookedTargetPosition - myPos;
            float distance = directionToTarget.magnitude;

            // �^�[�Q�b�g�����ւ̃x�N�g���i���K���j
            Vector3 forceDir = directionToTarget.normalized * pullForce;

            //�u���݂̑��x + ��������́v�Ɍ������āA���Ԃ������ċ߂Â���
            currentVelocity = Vector3.Lerp(currentVelocity, currentVelocity + forceDir, Time.deltaTime * 2.0f);
            // ��C��R�i���x�������ɏオ��Ȃ��悤�Ɍ���������j
            currentVelocity *= (1f - drag * Time.deltaTime);

            // �ړ��������^�[�Q�b�g�𒴂������ȏꍇ�̐���i�ȈՓI�j
            if (distance < stopDistance && Vector3.Dot(currentVelocity, forceDir) > 0)
            {
                // �^�[�Q�b�g�t�߂ő��x���ɂ߂铙�̏��������邩�A
                // ���邢�͂��̂܂ܒʂ�߂�������i�^�[�U���A�N�V�����Ȃ�ʂ�߂���̂������j
            }

            // �d�͂𖳌���
            if (gravityProvider != null) gravityProvider.ResetFallForce();


            movement.motion = currentVelocity * Time.deltaTime;


            // �ړ��̓K�p
            if (!TryQueueTransformation(movement))
            {
                Debug.LogWarning("�����Ȃ�����: �ړ��f�[�^�̓o�^(Queue)�Ɏ��s���܂����B");
            }


        }
    }

    // �t�b�N������̊����ړ�
    void ProcessMomentumMovement()
    {
        // ���R���[�V�����̏���
        if (!TryPrepareLocomotion())
        {
            Debug.LogWarning(" �t�b�N������Locomotion�̏���(Prepare)�Ɏ��s���܂����B");
            return;
        }

        // ���R���[�V�����̊J�n�i�����̎擾�j
        if (!TryStartLocomotionImmediately())
        {
            //Debug.LogWarning(" �t�b�N������Locomotion�̊J�n(Start)�Ɏ��s���܂����B���̈ړ��@�\�iContinuous Move�Ȃǁj���ז����Ă���\��������܂��B");
            return;
        }
        // �d�͂����O�ŉ��Z
        currentVelocity += Physics.gravity * Time.deltaTime;

            // ��C��R
            currentVelocity *= (1f - (drag * 0.5f) * Time.deltaTime);

            movement.motion = currentVelocity * Time.deltaTime;
        if (!TryQueueTransformation(movement))
        {
            Debug.LogWarning("�����Ȃ�����: �ړ��f�[�^�̓o�^(Queue)�Ɏ��s���܂����B");
        }
        // �ڒn�����犵�����[�h�I��
        if (characterController != null && characterController.isGrounded)
            {
                // ���n�����̂Œʏ�̑���ɖ߂�
                ResetHookState();
            }
            else
            {
                // �󒆂Ȃ̂�GravityProvider�̊���h��
                if (gravityProvider != null) gravityProvider.ResetFallForce();
            }
        
    }

    void UpdateRopeVisual(Vector3 targetPos)
    {
        if (lineRenderer != null && firePoint != null)
        {
            lineRenderer.SetPosition(0, firePoint.position);
            lineRenderer.SetPosition(1, targetPos);
        }
    }
}