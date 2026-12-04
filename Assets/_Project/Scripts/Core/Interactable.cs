using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class Interactable : MonoBehaviour
{
    private const string InteractActionPath = "Player/Interact";

    [Header("Interação")]
    public TMP_Text promptText;
    public DialogueData dialogue;

    private readonly HashSet<Collider> playerColliders = new HashSet<Collider>();
    private InputAction interactAction;

    private void Awake()
    {
        if (promptText == null)
        {
            Debug.LogError("Interactable precisa de um texto de aviso TMP.", this);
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

    private void OnDisable()
    {
        playerColliders.Clear();
        SetPromptVisible(false);
    }

    private static bool IsPlayer(Collider other)
    {
        return other.CompareTag("Player") || other.GetComponentInParent<PlayerMovement>() != null;
    }

    private void SetPromptVisible(bool visible)
    {
        if (promptText != null && promptText.gameObject.activeSelf != visible)
        {
            promptText.gameObject.SetActive(visible);
        }
    }
}
