using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInputReader))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float sprintSpeed = 7f;
    [SerializeField] private float rotationSpeed = 12f;

    [Header("Salto y gravedad")]
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float gravity = -9.81f;
    [SerializeField] private bool checkGround = true;

    [Header("Multi-Idle aleatorio")]
    [SerializeField, Min(1)] private int idleVariantCount = 3;
    [SerializeField, Min(0.5f)] private float minIdleChangeTime = 3f;
    [SerializeField, Min(0.5f)] private float maxIdleChangeTime = 6f;

    [Header("Referencias")]
    [SerializeField] private Animator animator;
    [SerializeField] private Transform cameraTransform;

    [Header("Debug FSM")]
    [SerializeField] private bool logStateTransitions = false;
    [SerializeField] private string currentStateName;

    public static readonly int IsIdleHash = Animator.StringToHash("isIdle");
    public static readonly int IsWalkingHash = Animator.StringToHash("isWalking");
    public static readonly int IsRunningHash = Animator.StringToHash("isRunning");
    public static readonly int IsJumpingHash = Animator.StringToHash("isJumping");
    public static readonly int IsFallingHash = Animator.StringToHash("isFalling");
    public static readonly int IsGroundedHash = Animator.StringToHash("isGrounded");
    public static readonly int IdleIndexHash = Animator.StringToHash("idleIndex");

    private CharacterController controller;
    private PlayerInputReader inputReader;
    private StateMachine machine;
    private Vector2 moveInput;
    private float verticalVelocity;

    public IdleState IdleState { get; private set; }
    public WalkingState WalkingState { get; private set; }
    public RunningState RunningState { get; private set; }
    public JumpState JumpState { get; private set; }
    public FallingState FallingState { get; private set; }

    public float MoveSpeed => moveSpeed;
    public float SprintSpeed => sprintSpeed;
    public int IdleVariantCount => idleVariantCount;
    public bool HasMoveInput => moveInput.sqrMagnitude > 0.01f;
    public bool IsSprinting => inputReader != null && inputReader.IsSprinting;
    public bool IsGrounded => controller != null && controller.isGrounded;
    public float VerticalVelocity => verticalVelocity;
    public string CurrentStateName => machine?.currentState?.GetType().Name ?? "None";

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        inputReader = GetComponent<PlayerInputReader>();

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        machine = new StateMachine(logStateTransitions);
        IdleState = new IdleState(this, machine);
        WalkingState = new WalkingState(this, machine);
        RunningState = new RunningState(this, machine);
        JumpState = new JumpState(this, machine);
        FallingState = new FallingState(this, machine);
    }

    private void Start()
    {
        machine.ChangeState(IdleState);
        currentStateName = CurrentStateName;
    }

    private void Update()
    {
        moveInput = Vector2.ClampMagnitude(inputReader.MoveInput, 1f);

        machine.Tick();

        if (animator != null)
        {
            animator.SetBool(IsGroundedHash, controller.isGrounded);
        }

        currentStateName = CurrentStateName;
    }

    public bool CanJump()
    {
        bool groundOk = !checkGround || controller.isGrounded;
        return inputReader.JumpPressed && groundOk;
    }

    public void ApplyJumpImpulse()
    {
        verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
    }

    public void ResetVerticalVelocityOnGround()
    {
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }
    }

    public IState GetGroundedState()
    {
        if (!HasMoveInput) return IdleState;
        return IsSprinting ? RunningState : WalkingState;
    }

    public void MoveCharacter(float horizontalSpeed)
    {
        Vector3 direction = GetCameraRelativeDirection(moveInput);

        if (HasMoveInput && direction.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        verticalVelocity += gravity * Time.deltaTime;
        Vector3 velocity = direction * horizontalSpeed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }

    public float GetRandomIdleInterval()
    {
        float min = Mathf.Min(minIdleChangeTime, maxIdleChangeTime);
        float max = Mathf.Max(minIdleChangeTime, maxIdleChangeTime);
        return Random.Range(min, max);
    }

    public void SetAnimatorBool(int parameterHash, bool value)
    {
        if (animator != null)
        {
            animator.SetBool(parameterHash, value);
        }
    }

    public void SetAnimatorInt(int parameterHash, int value)
    {
        if (animator != null)
        {
            animator.SetInteger(parameterHash, value);
        }
    }

    private Vector3 GetCameraRelativeDirection(Vector2 input)
    {
        if (cameraTransform == null)
        {
            return new Vector3(input.x, 0f, input.y);
        }

        Vector3 forward = cameraTransform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 right = cameraTransform.right;
        right.y = 0f;
        right.Normalize();

        return forward * input.y + right * input.x;
    }
}
