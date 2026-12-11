using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DialogueUI : MonoBehaviour
{
    private const string InteractActionPath = "Player/Interact";
    private const string DialoguePanelName = "DialoguePanel";
    private const string NameTextName = "NameText";
    private const string LineTextName = "LineText";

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
            // Se já existe uma instância ativa em outro objeto, esta é uma duplicata
            if (Instance.gameObject != null && Instance.gameObject.activeInHierarchy)
            {
                Debug.LogWarning($"[DialogueUI] Duplicata detectada em '{gameObject.name}'. Já existe uma instância ativa em '{Instance.gameObject.name}'. Desativando esta para evitar conflitos.", this);
                enabled = false;
                return;
            }
        }

        Instance = this;
        ResolveReferences();

        // Garante que o painel comece fechado para não dar falso positivo no DialogueUI.Busy
        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        // Se já existe outra instância ativa, não fazemos nada
        if (Instance != null && Instance != this && Instance.gameObject.activeInHierarchy)
        {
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

        ResolveReferences();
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
            QuestFlags.HasCombat = true;
            QuestFlags.HasLightPulse = true;
        }
    }

    private void ResolveReferences()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            canvas = FindOverlayCanvas();
            if (canvas != null && transform.parent != canvas.transform)
            {
                transform.SetParent(canvas.transform, false);
            }
        }

        if (dialoguePanel == null && canvas != null)
        {
            Transform panel = canvas.transform.Find(DialoguePanelName);
            if (panel != null)
            {
                dialoguePanel = panel.gameObject;
            }
        }

        if (dialoguePanel != null)
        {
            if (nameText == null)
            {
                Transform nameTransform = dialoguePanel.transform.Find(NameTextName);
                if (nameTransform != null)
                {
                    nameText = nameTransform.GetComponent<TMP_Text>();
                }
            }

            if (lineText == null)
            {
                Transform lineTransform = dialoguePanel.transform.Find(LineTextName);
                if (lineTransform != null)
                {
                    lineText = lineTransform.GetComponent<TMP_Text>();
                }
            }
        }

        if (playerMovement == null ||
            playerMovement.GetComponentInParent<TrainingDummy>() != null)
        {
            playerMovement = FindPlayerMovement();
        }
    }

    private Canvas FindOverlayCanvas()
    {
        foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
            {
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    return canvas;
                }
            }
        }
        return null;
    }

    private PlayerMovement FindPlayerMovement()
    {
        foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (PlayerMovement candidate in root.GetComponentsInChildren<PlayerMovement>(true))
            {
                if (candidate.GetComponentInParent<TrainingDummy>() != null)
                {
                    continue;
                }

                Transform ancestor = candidate.transform;
                while (ancestor != null)
                {
                    if (ancestor.name == "Bip" || ancestor.CompareTag("Player"))
                    {
                        return candidate;
                    }

                    ancestor = ancestor.parent;
                }
            }
        }
        return null;
    }
}
