using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    private static readonly int SpeedParameter = Animator.StringToHash("Speed");
    private const string MoveActionPath = "Player/Move";
    private const string JumpActionPath = "Player/Jump";
    private const string SprintActionPath = "Player/Sprint";
    private const string DashActionPath = "Player/Dash";
    private const float RotationDegreesPerSecond = 720f;
    private const float AnimatorDampTime = 0.1f;

    [Header("Movimento")]
    public float speed = 5f;
    [Min(1f)] public float sprintMultiplier = 1.7f;
    [Min(0.1f)] public float dashSpeed = 14f;
    [Min(0.05f)] public float dashDuration = 0.27f;
    [Min(0f)] public float dashCooldown = 0.8f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Referências")]
    public Camera cam;
    public Animator animator;

    private CharacterController characterController;
    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction sprintAction;
    private InputAction dashAction;
    private float verticalVelocity;
    private float dashTimeRemaining;
    private float nextDashTime;
    private Vector3 dashDirection;
    private bool enabledMoveAction;
    private bool enabledJumpAction;
    private bool enabledSprintAction;
    private bool enabledDashAction;
    private bool hasSpeedParameter;

    private void Awake()
    {
        if (GetComponentInParent<TrainingDummy>() != null || !IsPlayerHierarchy())
        {
            Debug.LogError("PlayerMovement só pode ser usado no Bip.", this);
            enabled = false;
            return;
        }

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

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>(true);
        }

        hasSpeedParameter = HasFloatParameter(animator, SpeedParameter);
        if (animator != null && !hasSpeedParameter)
        {
            Debug.LogWarning("O Animator do Bip precisa do parâmetro float Speed para reproduzir a animação de movimento.", animator);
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
        sprintAction = actions.FindAction(SprintActionPath, false);
        dashAction = actions.FindAction(DashActionPath, false);
        if (moveAction == null || jumpAction == null || sprintAction == null || dashAction == null)
        {
            Debug.LogError(
                "As ações Player/Move, Player/Jump, Player/Sprint e Player/Dash precisam existir no Input Actions Asset.",
                this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        EnableAction(moveAction, ref enabledMoveAction);
        EnableAction(jumpAction, ref enabledJumpAction);
        EnableAction(sprintAction, ref enabledSprintAction);
        EnableAction(dashAction, ref enabledDashAction);
    }

    private void OnDisable()
    {
        DisableAction(moveAction, ref enabledMoveAction);
        DisableAction(jumpAction, ref enabledJumpAction);
        DisableAction(sprintAction, ref enabledSprintAction);
        DisableAction(dashAction, ref enabledDashAction);
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        Vector2 input = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
        float cameraYaw = cam != null ? cam.transform.eulerAngles.y : transform.eulerAngles.y;
        Vector3 movement = Quaternion.Euler(0f, cameraYaw, 0f) * new Vector3(input.x, 0f, input.y);

        if (dashAction.WasPressedThisFrame() && Time.time >= nextDashTime)
        {
            dashDirection = movement.sqrMagnitude > 0.0001f
                ? movement.normalized
                : transform.forward;
            dashTimeRemaining = Mathf.Max(0.05f, dashDuration);
            nextDashTime = Time.time + Mathf.Max(0f, dashCooldown);
        }

        Vector3 facingDirection = dashTimeRemaining > 0f ? dashDirection : movement;
        if (facingDirection.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(facingDirection);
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

        float currentSpeed = speed * (sprintAction.IsPressed() ? Mathf.Max(1f, sprintMultiplier) : 1f);
        Vector3 horizontalMovement = movement * currentSpeed;
        if (dashTimeRemaining > 0f)
        {
            horizontalMovement = dashDirection * Mathf.Max(0.1f, dashSpeed);
            dashTimeRemaining = Mathf.Max(0f, dashTimeRemaining - deltaTime);
        }

        characterController.Move((horizontalMovement + Vector3.up * verticalVelocity) * deltaTime);
        verticalVelocity += gravity * deltaTime;

        if (animator != null && hasSpeedParameter)
        {
            Vector3 horizontalVelocity = characterController.velocity;
            horizontalVelocity.y = 0f;
            float animationSpeed = Mathf.Abs(speed) > 0.0001f
                ? Mathf.Clamp01(horizontalVelocity.magnitude / Mathf.Abs(speed))
                : 0f;
            animator.SetFloat(SpeedParameter, animationSpeed, AnimatorDampTime, deltaTime);
        }
    }

    private static bool HasFloatParameter(Animator targetAnimator, int parameterHash)
    {
        if (targetAnimator == null)
        {
            return false;
        }

        foreach (AnimatorControllerParameter parameter in targetAnimator.parameters)
        {
            if (parameter.nameHash == parameterHash &&
                parameter.type == AnimatorControllerParameterType.Float)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsPlayerHierarchy()
    {
        Transform ancestor = transform;
        while (ancestor != null)
        {
            if (ancestor.CompareTag("Player") || ancestor.name == "Bip")
            {
                return true;
            }

            ancestor = ancestor.parent;
        }

        return false;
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
