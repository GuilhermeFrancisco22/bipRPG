using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BossHealthBar : MonoBehaviour
{
    [Header("Referências")]
    public BossController boss;
    public Health playerHealth;
    public GameObject panel;
    public TMP_Text bossNameText;
    public Slider healthSlider;

    private bool encounterShown;
    private bool runEnded;
    private bool isSubscribed;

    private void Start()
    {
        if (boss == null ||
            boss.health == null ||
            playerHealth == null ||
            panel == null ||
            bossNameText == null ||
            healthSlider == null)
        {
            Debug.LogError("BossHealthBar precisa do boss, das duas vidas e de todos os elementos da interface.", this);
            enabled = false;
            return;
        }

        panel.SetActive(false);
        bossNameText.text = boss.gameObject.name;
        healthSlider.minValue = 0f;
        healthSlider.maxValue = 1f;
        healthSlider.wholeNumbers = false;

        boss.health.OnChanged.AddListener(UpdateHealth);
        boss.health.OnDeath.AddListener(EndRun);
        playerHealth.OnDeath.AddListener(EndRun);
        isSubscribed = true;

        UpdateHealth(boss.health.Current, boss.health.maxHealth);
        if (boss.health.Current <= 0 || playerHealth.Current <= 0)
        {
            EndRun();
        }
    }

    private void Update()
    {
        if (runEnded)
        {
            return;
        }

        if (boss == null ||
            boss.health == null ||
            playerHealth == null ||
            boss.health.Current <= 0 ||
            playerHealth.Current <= 0)
        {
            EndRun();
            return;
        }

        if (!encounterShown && boss.wakeUp)
        {
            encounterShown = true;
            panel.SetActive(true);
        }
    }

    private void OnDestroy()
    {
        if (!isSubscribed)
        {
            return;
        }

        if (boss != null && boss.health != null)
        {
            boss.health.OnChanged.RemoveListener(UpdateHealth);
            boss.health.OnDeath.RemoveListener(EndRun);
        }

        if (playerHealth != null)
        {
            playerHealth.OnDeath.RemoveListener(EndRun);
        }
    }

    private void UpdateHealth(int current, int maximum)
    {
        if (healthSlider != null)
        {
            healthSlider.value = maximum > 0
                ? Mathf.Clamp01((float)current / maximum)
                : 0f;
        }
    }

    private void EndRun()
    {
        runEnded = true;
        if (panel != null)
        {
            panel.SetActive(false);
        }
    }
}
