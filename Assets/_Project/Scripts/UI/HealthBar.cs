using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [Header("Referências")]
    public Slider slider;
    public Health health;

    [Header("Exibição")]
    public bool faceCamera;

    private Canvas worldCanvas;
    private Camera viewCamera;

    private void OnEnable()
    {
        if (slider == null || health == null)
        {
            Debug.LogError("HealthBar precisa de um Slider e de um Health.", this);
            return;
        }

        if (faceCamera)
        {
            worldCanvas = GetComponentInParent<Canvas>();
            if (worldCanvas == null)
            {
                Debug.LogError("HealthBar com faceCamera precisa estar dentro de um Canvas.", this);
                return;
            }

            viewCamera = Camera.main;
        }

        slider.minValue = 0f;
        slider.maxValue = 1f;
        health.OnChanged.AddListener(UpdateBar);
        UpdateBar(health.Current, health.maxHealth);
    }

    private void LateUpdate()
    {
        if (!faceCamera || worldCanvas == null)
        {
            return;
        }

        if (viewCamera == null)
        {
            viewCamera = Camera.main;
        }

        if (viewCamera != null)
        {
            worldCanvas.transform.LookAt(viewCamera.transform.position, viewCamera.transform.up);
        }
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.OnChanged.RemoveListener(UpdateBar);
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
