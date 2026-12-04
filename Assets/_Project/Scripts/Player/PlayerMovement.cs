using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    private static readonly int SpeedParameter = Animator.StringToHash("Speed");
    private const string MoveActionPath = "Player/Move";
    private const string JumpActionPath = "Player/Jump";
    private const float RotationDegreesPerSecond = 720f;
    private const float AnimatorDampTime = 0.1f;

    [Header("Movimento")]
    public float speed = 5f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Referências")]
    public Camera cam;
    public Animator animator;

    private CharacterController characterController;
    private InputAction moveAction;
    private InputAction jumpAction;
    private float verticalVelocity;
    private bool enabledMoveAction;
    private bool enabledJumpAction;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        if (characterController == null)
        {
            Debug.LogError("PlayerMovement precisa de um CharacterController.", this);
            enabled = false;
            return;
        }

        if (cam == null)
        {
            cam = Camera.main;
        }

        if (cam == null)
        {
            Debug.LogWarning("PlayerMovement não encontrou Camera.main; usará a orientação do Bip.", this);
        }

        InputActionAsset actions = InputSystem.actions;
        if (actions == null)
        {
            Debug.LogError("Não há um Input Actions Asset configurado no projeto.", this);
            enabled = false;
            return;
        }

        moveAction = actions.FindAction(MoveActionPath, false);
        jumpAction = actions.FindAction(JumpActionPath, false);
        if (moveAction == null || jumpAction == null)
        {
            Debug.LogError("As ações Player/Move e Player/Jump precisam existir no Input Actions Asset do projeto.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        EnableAction(moveAction, ref enabledMoveAction);
        EnableAction(jumpAction, ref enabledJumpAction);
    }

    private void OnDisable()
    {
        DisableAction(moveAction, ref enabledMoveAction);
        DisableAction(jumpAction, ref enabledJumpAction);
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        Vector2 input = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
        float cameraYaw = cam != null ? cam.transform.eulerAngles.y : transform.eulerAngles.y;
        Vector3 movement = Quaternion.Euler(0f, cameraYaw, 0f) * new Vector3(input.x, 0f, input.y);

        if (movement.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(movement);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                RotationDegreesPerSecond * deltaTime);
        }

        bool grounded = characterController.isGrounded;
        if (grounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        if (grounded && jumpAction.WasPressedThisFrame())
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        characterController.Move((movement * speed + Vector3.up * verticalVelocity) * deltaTime);
        verticalVelocity += gravity * deltaTime;

        if (animator != null)
        {
            Vector3 horizontalVelocity = characterController.velocity;
            horizontalVelocity.y = 0f;
            float animationSpeed = Mathf.Abs(speed) > 0.0001f
                ? Mathf.Clamp01(horizontalVelocity.magnitude / Mathf.Abs(speed))
                : 0f;
            animator.SetFloat(SpeedParameter, animationSpeed, AnimatorDampTime, deltaTime);
        }
    }

    private static void EnableAction(InputAction action, ref bool enabledByThisComponent)
    {
        if (action != null && !action.enabled)
        {
            action.Enable();
            enabledByThisComponent = true;
        }
    }

    private static void DisableAction(InputAction action, ref bool enabledByThisComponent)
    {
        if (action != null && enabledByThisComponent)
        {
            action.Disable();
            enabledByThisComponent = false;
        }
    }
}
