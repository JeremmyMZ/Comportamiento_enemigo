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

    [Header("Referencias")]
    [SerializeField] private Animator animator;
    [SerializeField] private Transform cameraTransform;

    private CharacterController controller;
    private PlayerInputReader inputReader;
    private float verticalVelocity;
    private float currentSpeed;
    private bool isRunning;

    private static readonly int IsWalkingHash = Animator.StringToHash("isWalking");
    private static readonly int IsRunningHash = Animator.StringToHash("isRunning");
    private static readonly int IsGroundedHash = Animator.StringToHash("isGrounded");
    private static readonly int JumpHash = Animator.StringToHash("Jump");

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

        currentSpeed = moveSpeed;
    }

    private void Update()
    {
        Vector2 moveInput = Vector2.ClampMagnitude(inputReader.MoveInput, 1f);
        bool isMoving = moveInput.sqrMagnitude > 0.01f;

        Sprint(isMoving);
        Jump();

        Vector3 direction = GetCameraRelativeDirection(moveInput);
        if (isMoving)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        verticalVelocity += gravity * Time.deltaTime;
        Vector3 velocity = direction * currentSpeed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        if (animator != null)
        {
            animator.SetBool(IsWalkingHash, isMoving);
            animator.SetBool(IsRunningHash, isRunning);
            animator.SetBool(IsGroundedHash, controller.isGrounded);
        }
    }

    private void Sprint(bool isMoving)
    {
        isRunning = isMoving && inputReader.IsSprinting;
        currentSpeed = isRunning ? sprintSpeed : moveSpeed;
    }

    private void Jump()
    {
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        bool canJump = !checkGround || controller.isGrounded;
        if (inputReader.JumpPressed && canJump)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

            if (animator != null)
            {
                animator.SetTrigger(JumpHash);
            }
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
