using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class Interactable : MonoBehaviour
{
    private const string InteractActionPath = "Player/Interact";
    private const string PromptObjectName = "LumenInteractPrompt";

    [Header("Interação")]
    public TMP_Text promptText;
    public DialogueData dialogue;

    private readonly HashSet<Collider> playerColliders = new HashSet<Collider>();
    private InputAction interactAction;
    private bool enabledInteractAction;

    private void Awake()
    {
        if (promptText == null)
        {
            promptText = FindPromptText();
            if (promptText == null)
            {
                Debug.LogError(
                    $"Interactable em '{name}' precisa de um texto de aviso TMP. Execute BipRPG > Aula 2 > Configurar Lumen.",
                    this);
            }
        }

        if (dialogue == null)
        {
            Debug.LogError("Interactable precisa de um asset DialogueData.", this);
        }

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
        }
    }

    private void OnEnable()
    {
        if (interactAction != null && !interactAction.enabled)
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

        playerColliders.Clear();
        SetPromptVisible(false);
    }

    private TMP_Text FindPromptText()
    {
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            foreach (TMP_Text candidate in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (candidate.gameObject.name == PromptObjectName)
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    private void Update()
    {
        playerColliders.RemoveWhere(collider => collider == null || !collider.enabled);

        DialogueUI dialogueUI = DialogueUI.Instance;
        bool canInteract = playerColliders.Count > 0 &&
            dialogueUI != null &&
            !dialogueUI.Busy &&
            promptText != null &&
            dialogue != null;
        SetPromptVisible(canInteract);

        if (!canInteract || interactAction == null || !interactAction.WasPressedThisFrame())
        {
            return;
        }

        SetPromptVisible(false);
        dialogueUI.Open(dialogue);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsPlayer(other))
        {
            playerColliders.Add(other);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        playerColliders.Remove(other);
    }

    private static bool IsPlayer(Collider other)
    {
        if (other.GetComponentInParent<TrainingDummy>() != null)
        {
            return false;
        }

        return other.CompareTag("Player") || other.transform.root.CompareTag("Player");
    }

    private void SetPromptVisible(bool visible)
    {
        if (promptText != null && promptText.gameObject.activeSelf != visible)
        {
            promptText.gameObject.SetActive(visible);
        }
    }
}
