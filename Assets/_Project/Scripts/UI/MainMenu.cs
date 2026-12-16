using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    private const string GameplaySceneName = "SampleScene";

    [Header("Interface")]
    public Button startButton;
    public Button creditsButton;
    public Button quitButton;
    public Button closeCreditsButton;
    public GameObject creditsPanel;

    private void OnEnable()
    {
        if (startButton != null)
        {
            startButton.onClick.AddListener(StartGame);
        }

        if (creditsButton != null)
        {
            creditsButton.onClick.AddListener(OpenCredits);
        }

        if (quitButton != null)
        {
            quitButton.onClick.AddListener(QuitGame);
        }

    }

    private void OnDisable()
    {
        if (startButton != null)
        {
            startButton.onClick.RemoveListener(StartGame);
        }

        if (creditsButton != null)
        {
            creditsButton.onClick.RemoveListener(OpenCredits);
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveListener(QuitGame);
        }

    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        if (creditsPanel != null)
        {
            creditsPanel.SetActive(false);
        }

        if (startButton == null)
        {
            Debug.LogError("MainMenu precisa do botão Iniciar vinculado.", this);
            return;
        }

        if (EventSystem.current == null)
        {
            Debug.LogError("MainMenu precisa de um EventSystem ativo.", this);
            return;
        }

        EventSystem.current.SetSelectedGameObject(startButton.gameObject);
    }

    public void StartGame()
    {
        QuestFlags.ResetForNewRun();
        Checkpoint.HasPoint = false;
        SceneManager.LoadScene(GameplaySceneName);
    }

    public void OpenCredits()
    {
        SetCreditsVisible(true);
    }

    public void CloseCredits()
    {
        SetCreditsVisible(false);
    }

    public static void LoadMainMenu()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("MainMenu");
    }

    public static void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void SetCreditsVisible(bool visible)
    {
        if (creditsPanel == null)
        {
            Debug.LogError("MainMenu precisa do painel de créditos vinculado.", this);
            return;
        }

        creditsPanel.SetActive(visible);

        Button selectedButton = visible
            ? closeCreditsButton
            : creditsButton != null ? creditsButton : startButton;
        if (selectedButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(selectedButton.gameObject);
        }
    }
}
