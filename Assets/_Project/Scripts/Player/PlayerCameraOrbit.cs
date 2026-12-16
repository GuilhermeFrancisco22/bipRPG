using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCameraOrbit : MonoBehaviour
{
    [Header("Órbita")]
    public CinemachineOrbitalFollow orbitalFollow;
    public bool lockCursor = true;

    [Header("Sensibilidade")]
    [Min(0.01f)] public float mouseSensitivity = 0.12f;
    [Min(0f)] public float stickSensitivity = 180f;

    private InputAction lookAction;
    private bool enabledLookAction;
    private bool cursorLocked;

    private void Awake()
    {
        if (orbitalFollow == null)
        {
            orbitalFollow = GetComponent<CinemachineOrbitalFollow>();
        }

        InputActionAsset actions = InputSystem.actions;
        if (actions == null)
        {
            Debug.LogError("PlayerCameraOrbit não encontrou o Input Actions Asset do projeto.", this);
            enabled = false;
            return;
        }

        lookAction = actions.FindAction("Player/Look", false);
        if (orbitalFollow == null || lookAction == null)
        {
            Debug.LogError(
                "PlayerCameraOrbit precisa de CinemachineOrbitalFollow e da ação Player/Look.",
                this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (lookAction != null && !lookAction.enabled)
        {
            lookAction.Enable();
            enabledLookAction = true;
        }
    }

    private void OnDisable()
    {
        if (enabledLookAction && lookAction != null)
        {
            lookAction.Disable();
            enabledLookAction = false;
        }

        SetCursorLocked(false);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            SetCursorLocked(false);
            return;
        }

        SetCursorLocked(lockCursor);
        Vector2 look = lookAction.ReadValue<Vector2>();
        if (Mathf.Abs(look.x) <= 0.0001f)
        {
            return;
        }

        bool mouseInput = lookAction.activeControl != null &&
            lookAction.activeControl.device is Mouse;
        float sensitivity = mouseInput
            ? mouseSensitivity
            : stickSensitivity * Time.unscaledDeltaTime;

        InputAxis horizontal = orbitalFollow.HorizontalAxis;
        horizontal.Value = horizontal.ClampValue(horizontal.Value + look.x * sensitivity);
        orbitalFollow.HorizontalAxis = horizontal;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus || Time.timeScale <= 0f)
        {
            SetCursorLocked(false);
        }
        else
        {
            SetCursorLocked(lockCursor);
        }
    }

    public void SetCursorLock(bool shouldLock)
    {
        SetCursorLocked(shouldLock && lockCursor);
    }

    private void SetCursorLocked(bool shouldLock)
    {
        if (cursorLocked == shouldLock)
        {
            return;
        }

        cursorLocked = shouldLock;
        Cursor.lockState = shouldLock ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !shouldLock;
    }
}
