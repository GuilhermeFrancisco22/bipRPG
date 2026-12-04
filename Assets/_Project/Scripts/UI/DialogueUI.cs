using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class DialogueUI : MonoBehaviour
{
    private const string InteractActionPath = "Player/Interact";

    public static DialogueUI Instance { get; private set; }

    [Header("Interface")]
    public GameObject dialoguePanel;
    public TMP_Text nameText;
    public TMP_Text lineText;

    [Header("Player")]
    public PlayerMovement playerMovement;

    private InputAction interactAction;
    private DialogueData currentDialogue;
    private PlayerMovement movementToRestore;
    private int currentLineIndex;
    private int stateChangedFrame = int.MinValue;
    private bool enabledInteractAction;
    private bool restorePlayerMovement;
    private bool isOpen;

    public bool Busy =>
        isOpen ||
        (dialoguePanel != null && dialoguePanel.activeInHierarchy) ||
        Time.frameCount == stateChangedFrame;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Já existe uma instância ativa de DialogueUI na cena.", this);
            enabled = false;
            return;
        }

        Instance = this;
        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Já existe uma instância ativa de DialogueUI na cena.", this);
            enabled = false;
            return;
        }

        Instance = this;
        InputActionAsset actions = InputSystem.actions;
        if (actions == null)
        {
            Debug.LogError("Não há um Input Actions Asset configurado no projeto.", this);
            return;
        }

        interactAction = actions.FindAction(InteractActionPath, false);
        if (interactAction == null)
        {
            Debug.LogError("A ação Player/Interact precisa existir no Input Actions Asset.", this);
            return;
        }

        if (!interactAction.enabled)
        {
            interactAction.Enable();
            enabledInteractAction = true;
        }
    }

    private void OnDisable()
    {
        if (interactAction != null && enabledInteractAction)
        {
            interactAction.Disable();
            enabledInteractAction = false;
        }

        if (isOpen)
        {
            CloseDialogue(false);
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (isOpen &&
            interactAction != null &&
            Time.frameCount != stateChangedFrame &&
            interactAction.WasPressedThisFrame())
        {
            Advance();
        }
    }

    public void Open(DialogueData dialogue)
    {
        if (dialogue == null)
        {
            Debug.LogError("Não é possível abrir um diálogo nulo.", this);
            return;
        }

        if (dialogue.lines == null || dialogue.lines.Count == 0)
        {
            Debug.LogError("O diálogo precisa conter ao menos uma fala.", dialogue);
            return;
        }

        if (dialoguePanel == null || nameText == null || lineText == null || playerMovement == null)
        {
            Debug.LogError("DialogueUI precisa do painel, dos dois textos TMP e do PlayerMovement vinculados.", this);
            return;
        }

        if (interactAction == null)
        {
            Debug.LogError("DialogueUI não encontrou a ação Player/Interact.", this);
            return;
        }

        if (!isOpen)
        {
            movementToRestore = playerMovement;
            restorePlayerMovement = movementToRestore.enabled;
            if (restorePlayerMovement)
            {
                movementToRestore.enabled = false;
            }
        }

        currentDialogue = dialogue;
        currentLineIndex = 0;
        isOpen = true;
        stateChangedFrame = Time.frameCount;
        nameText.text = dialogue.speakerName ?? string.Empty;
        lineText.text = dialogue.lines[currentLineIndex] ?? string.Empty;
        dialoguePanel.SetActive(true);
    }

    private void Advance()
    {
        if (currentLineIndex + 1 < currentDialogue.lines.Count)
        {
            currentLineIndex++;
            lineText.text = currentDialogue.lines[currentLineIndex] ?? string.Empty;
            return;
        }

        CloseDialogue(true);
    }

    private void CloseDialogue(bool completed)
    {
        DialogueData finishedDialogue = currentDialogue;
        isOpen = false;
        stateChangedFrame = Time.frameCount;
        currentDialogue = null;

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }

        if (restorePlayerMovement && movementToRestore != null)
        {
            movementToRestore.enabled = true;
        }

        movementToRestore = null;
        restorePlayerMovement = false;

        if (completed && finishedDialogue != null && finishedDialogue.unlocksLightPulse)
        {
            QuestFlags.HasLightPulse = true;
        }
    }
}
