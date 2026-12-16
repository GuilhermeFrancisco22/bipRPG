using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class VictoryController : MonoBehaviour
{
    [Header("Referências")]
    public BossController boss;
    public Health playerHealth;
    public PlayerMovement playerMovement;
    public PlayerCombat playerCombat;
    public GameObject victoryPanel;
    public TMP_Text victoryText;
    public Button mainMenuButton;

    [Header("Tempo para reiniciar")]
    [Min(0f)] public float restartDelay = 5f;

    private bool victoryStarted;
    private bool isSubscribed;

    private void Awake()
    {
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(false);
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
        if (boss == null || boss.health == null || victoryPanel == null || victoryText == null)
        {
            Debug.LogError(
                "VictoryController precisa do boss, do painel e do texto. " +
                "Execute BipRPG > Configurar Tela de Vitória e salve a cena.",
                this);
            enabled = false;
            return;
        }

        boss.health.OnDeath.AddListener(HandleBossDeath);
        isSubscribed = true;

        if (boss.health.Current <= 0)
        {
            HandleBossDeath();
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
        if (isSubscribed && boss != null && boss.health != null)
        {
            boss.health.OnDeath.RemoveListener(HandleBossDeath);
        }
    }

    private void HandleBossDeath()
    {
        if (victoryStarted)
        {
            return;
        }

        victoryStarted = true;
        QuestFlags.BossDefeated = true;

        if (playerHealth != null)
        {
            playerHealth.invulnerable = true;
        }

        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        if (playerCombat != null)
        {
            playerCombat.enabled = false;
        }

        victoryText.text = "VOCÊ VENCEU O IMPERADOR RUBRO!\nTODOS ESTÃO A SALVO";
        victoryPanel.SetActive(true);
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
