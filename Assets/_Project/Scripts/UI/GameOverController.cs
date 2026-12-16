using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameOverController : MonoBehaviour
{
    [Header("Referências")]
    public Health playerHealth;
    public PlayerMovement playerMovement;
    public PlayerCombat playerCombat;
    public GameObject gameOverPanel;
    public TMP_Text gameOverText;
    public Button mainMenuButton;

    [Header("Reinício")]
    [Min(0f)] public float restartDelay = 3f;

    private bool gameOverStarted;
    private bool isSubscribed;

    private void Awake()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(MainMenu.LoadMainMenu);
        }
    }

    private void Start()
    {
        if (playerHealth == null || gameOverPanel == null || gameOverText == null)
        {
            Debug.LogError("GameOverController precisa da vida do Bip, do painel e do texto Game Over.", this);
            enabled = false;
            return;
        }

        playerHealth.OnDeath.AddListener(HandlePlayerDeath);
        isSubscribed = true;

        if (playerHealth.Current <= 0)
        {
            HandlePlayerDeath();
        }
    }

    private void OnDisable()
    {
        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveListener(MainMenu.LoadMainMenu);
        }
    }

    private void OnDestroy()
    {
        if (isSubscribed && playerHealth != null)
        {
            playerHealth.OnDeath.RemoveListener(HandlePlayerDeath);
        }
    }

    private void HandlePlayerDeath()
    {
        if (gameOverStarted)
        {
            return;
        }

        gameOverStarted = true;
        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        if (playerCombat != null)
        {
            playerCombat.enabled = false;
        }

        gameOverText.text = "GAME OVER";
        gameOverPanel.SetActive(true);
        Time.timeScale = 0f;
        StartCoroutine(RestartSceneAfterDelay());
    }

    private IEnumerator RestartSceneAfterDelay()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, restartDelay));

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded || activeScene.buildIndex < 0)
        {
            Time.timeScale = 1f;
            Debug.LogError("Não foi possível reiniciar: a cena ativa não está incluída nas Build Settings.", this);
            yield break;
        }

        QuestFlags.ResetForNewRun();
        Time.timeScale = 1f;
        SceneManager.LoadScene(activeScene.buildIndex);
    }
}
