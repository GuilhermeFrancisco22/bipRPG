using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [Header("Referências")]
    public Slider slider;
    public Health health;

    private bool isSubscribed;

    private void OnEnable()
    {
        if (slider == null)
            slider = GetComponent<Slider>();

        if (health == null)
            health = GetComponentInParent<Health>();

        if (slider == null || health == null)
        {
            Debug.LogError("HealthBar precisa de um Slider e de um Health.", this);
            enabled = false;
            return;
        }

        slider.minValue = 0f;
        slider.maxValue = 1f;

        health.OnChanged.AddListener(UpdateBar);
        isSubscribed = true;

        UpdateBar(health.Current, health.maxHealth);
    }

    private void OnDisable()
    {
        if (isSubscribed && health != null)
        {
            health.OnChanged.RemoveListener(UpdateBar);
            isSubscribed = false;
        }
    }

    private void UpdateBar(int current, int maximum)
    {
        if (slider != null)
        {
            slider.value = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0f;
        }
    }
}
