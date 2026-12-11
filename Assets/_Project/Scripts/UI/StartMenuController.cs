using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class StartMenuController : MonoBehaviour
{
    [Header("Referências")]
    public GameObject titlePanel;
    public GameObject instructionsPanel;
    public Button playButton;
    public Button startGameButton;

    private bool gameStarted;

    private void Start()
    {
        ResolveReferences();

        List<string> missingReferences = new List<string>();
        if (titlePanel == null)
        {
            missingReferences.Add("TitlePanel");
        }

        if (instructionsPanel == null)
        {
            missingReferences.Add("InstructionsPanel");
        }

        if (playButton == null)
        {
            missingReferences.Add("PlayButton");
        }

        if (startGameButton == null)
        {
            missingReferences.Add("StartGameButton");
        }

        if (missingReferences.Count > 0)
        {
            Debug.LogError(
                $"StartMenuController não encontrou: {string.Join(", ", missingReferences)}. " +
                "Execute BipRPG > Configurar Menu Como Jogar na cena ativa e salve a cena.",
                this);
            enabled = false;
            return;
        }

        titlePanel.SetActive(true);
        instructionsPanel.SetActive(false);
        Time.timeScale = 0f;
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(playButton.gameObject);
        }

        playButton.onClick.AddListener(ShowInstructions);
        startGameButton.onClick.AddListener(StartGame);
    }

    private void ResolveReferences()
    {
        Transform[] hierarchy = transform.root.GetComponentsInChildren<Transform>(true);
        Button[] buttons = transform.root.GetComponentsInChildren<Button>(true);

        if (titlePanel == null)
        {
            titlePanel = FindObjectInHierarchy(hierarchy, "TitlePanel");
        }

        if (instructionsPanel == null)
        {
            instructionsPanel = FindObjectInHierarchy(hierarchy, "InstructionsPanel");
        }

        if (playButton == null)
        {
            playButton = FindButton(buttons, "PlayButton");
        }

        if (startGameButton == null)
        {
            startGameButton = FindButton(buttons, "StartGameButton");
        }
    }

    private static GameObject FindObjectInHierarchy(Transform[] hierarchy, string objectName)
    {
        foreach (Transform item in hierarchy)
        {
            if (item.name == objectName)
            {
                return item.gameObject;
            }
        }

        return null;
    }

    private static Button FindButton(Button[] buttons, string objectName)
    {
        foreach (Button button in buttons)
        {
            if (button.gameObject.name == objectName)
            {
                return button;
            }
        }

        return null;
    }

    private void OnDestroy()
    {
        if (playButton != null)
        {
            playButton.onClick.RemoveListener(ShowInstructions);
        }

        if (startGameButton != null)
        {
            startGameButton.onClick.RemoveListener(StartGame);
        }

        if (!gameStarted && Time.timeScale == 0f)
        {
            Time.timeScale = 1f;
        }
    }

    private void ShowInstructions()
    {
        if (gameStarted)
        {
            return;
        }

        titlePanel.SetActive(false);
        instructionsPanel.SetActive(true);
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(startGameButton.gameObject);
        }
    }

    private void StartGame()
    {
        if (gameStarted)
        {
            return;
        }

        gameStarted = true;
        Time.timeScale = 1f;
        titlePanel.SetActive(false);
        instructionsPanel.SetActive(false);
    }
}
