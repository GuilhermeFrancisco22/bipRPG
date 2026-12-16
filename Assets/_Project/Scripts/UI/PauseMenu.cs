using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    private const string PauseActionPath = "UI/Cancel";

    [Header("Interface")]
    public GameObject pausePanel;
    public Button continueButton;
    public Button mainMenuButton;
    public Button quitButton;

    [Header("Jogo")]
    public PlayerMovement playerMovement;
    public PlayerCombat playerCombat;
    public PlayerCameraOrbit playerCameraOrbit;
    public DialogueUI dialogueUI;
    public GameObject victoryPanel;
    public GameObject defeatPanel;
    public PlayableDirector[] cutscenes;

    private bool isPaused;
    private bool movementWasEnabled;
    private bool combatWasEnabled;
    private InputAction pauseAction;
    private bool enabledPauseAction;

    private void Awake()
    {
        InputActionAsset actions = InputSystem.actions;
        if (actions == null)
        {
            Debug.LogError("PauseMenu não encontrou o Input Actions Asset do projeto.", this);
            enabled = false;
            return;
        }

        pauseAction = actions.FindAction(PauseActionPath, false);
        if (pauseAction == null)
        {
            Debug.LogError("PauseMenu precisa da ação UI/Cancel no Input Actions Asset.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (pauseAction != null && !pauseAction.enabled)
        {
            pauseAction.Enable();
            enabledPauseAction = true;
        }

        if (continueButton != null)
        {
            continueButton.onClick.AddListener(Resume);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(MainMenu.LoadMainMenu);
        }

        if (quitButton != null)
        {
            quitButton.onClick.AddListener(MainMenu.QuitGame);
        }
    }

    private void OnDisable()
    {
        if (enabledPauseAction && pauseAction != null)
        {
            pauseAction.Disable();
            enabledPauseAction = false;
        }

        if (continueButton != null)
        {
            continueButton.onClick.RemoveListener(Resume);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveListener(MainMenu.LoadMainMenu);
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveListener(MainMenu.QuitGame);
        }
    }

    private void Start()
    {
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (pauseAction == null || !pauseAction.WasPressedThisFrame())
        {
            return;
        }

        if (isPaused)
        {
            Resume();
        }
        else if (CanPause())
        {
            Pause();
        }
    }

    private bool CanPause()
    {
        if (Time.timeScale <= 0f)
        {
            return false;
        }

        DialogueUI activeDialogue = dialogueUI != null ? dialogueUI : DialogueUI.Instance;
        if (activeDialogue != null && activeDialogue.Busy)
        {
            return false;
        }

        if (IsPanelVisible(victoryPanel) || IsPanelVisible(defeatPanel))
        {
            return false;
        }

        if (cutscenes != null)
        {
            foreach (PlayableDirector cutscene in cutscenes)
            {
                if (cutscene != null && cutscene.state == PlayState.Playing)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool IsPanelVisible(GameObject panel)
    {
        return panel != null && panel.activeInHierarchy;
    }

    private void Pause()
    {
        if (pausePanel == null)
        {
            Debug.LogError("PauseMenu precisa do painel de pausa vinculado.", this);
            return;
        }

        movementWasEnabled = playerMovement != null && playerMovement.enabled;
        combatWasEnabled = playerCombat != null && playerCombat.enabled;

        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        if (playerCombat != null)
        {
            playerCombat.enabled = false;
        }

        isPaused = true;
        Time.timeScale = 0f;
        SetCursorLocked(false);
        pausePanel.SetActive(true);

        if (continueButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(continueButton.gameObject);
        }
    }

    public void Resume()
    {
        if (!isPaused)
        {
            return;
        }

        Time.timeScale = 1f;
        isPaused = false;
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        if (playerMovement != null)
        {
            playerMovement.enabled = movementWasEnabled;
        }

        if (playerCombat != null)
        {
            playerCombat.enabled = combatWasEnabled;
        }

        SetCursorLocked(true);
    }

    private void SetCursorLocked(bool locked)
    {
        if (playerCameraOrbit != null)
        {
            playerCameraOrbit.SetCursorLock(locked);
            return;
        }

        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
