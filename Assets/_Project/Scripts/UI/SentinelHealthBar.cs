using UnityEngine;
using UnityEngine.UI;

public class SentinelHealthBar : MonoBehaviour
{
    [Header("Posição")]
    [Min(0.05f)] public float width = 0.9f;
    [Min(0.02f)] public float height = 0.12f;
    [Min(0f)] public float headPadding = 0.18f;

    private Health health;
    private Canvas canvas;
    private RectTransform canvasRect;
    private Slider slider;

    private void Awake()
    {
        RemoveOldHealthBars();

        health = GetComponent<Health>();
        if (health == null)
        {
            Debug.LogError("SentinelHealthBar precisa de um componente Health.", this);
            enabled = false;
            return;
        }

        CreateHealthBar();
        health.OnChanged.AddListener(UpdateBar);
        UpdateBar(health.Current, health.maxHealth);
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.OnChanged.RemoveListener(UpdateBar);
        }
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.OnChanged.RemoveListener(UpdateBar);
        }
    }

    private void LateUpdate()
    {
        if (canvasRect == null)
        {
            return;
        }

        Vector3 headPosition = GetHeadPosition();
        canvasRect.position = headPosition;

        if (Camera.main != null)
        {
            canvasRect.rotation = Quaternion.LookRotation(
                Camera.main.transform.position - canvasRect.position,
                Vector3.up);
        }

        canvas.enabled = health.Current > 0;
    }

    private void RemoveOldHealthBars()
    {
        foreach (Transform child in transform)
        {
            if (child.name == "SentinelaHealthBarCanvas" ||
                child.name == "HealthBarCanvas")
            {
                Destroy(child.gameObject);
            }
        }

        SentinelHealthBar[] bars = GetComponentsInChildren<SentinelHealthBar>(true);
        foreach (SentinelHealthBar bar in bars)
        {
            if (bar != this)
            {
                Destroy(bar);
            }
        }
    }

    private void CreateHealthBar()
    {
        GameObject canvasObject = new GameObject(
            "SentinelaHealthBarCanvas",
            typeof(RectTransform),
            typeof(Canvas));
        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        canvas.sortingOrder = 100;

        canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(width, height);
        canvasRect.localScale = Vector3.one;

        GameObject sliderObject = CreateUiObject("HealthBar", canvasObject.transform);
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        Stretch(sliderRect, Vector2.zero, Vector2.one);

        GameObject backgroundObject = CreateUiObject("Background", sliderObject.transform);
        RectTransform backgroundRect = backgroundObject.GetComponent<RectTransform>();
        Stretch(backgroundRect, Vector2.zero, Vector2.one);
        Image background = backgroundObject.AddComponent<Image>();
        background.color = new Color(0.04f, 0.04f, 0.04f, 0.95f);
        background.raycastTarget = false;

        GameObject fillAreaObject = CreateUiObject("Fill Area", sliderObject.transform);
        RectTransform fillAreaRect = fillAreaObject.GetComponent<RectTransform>();
        Stretch(
            fillAreaRect,
            new Vector2(0.025f, 0.15f),
            new Vector2(0.975f, 0.85f));

        GameObject fillObject = CreateUiObject("Fill", fillAreaObject.transform);
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        Stretch(fillRect, Vector2.zero, Vector2.one);
        Image fill = fillObject.AddComponent<Image>();
        fill.color = new Color(1f, 0.12f, 0.08f, 1f);
        fill.raycastTarget = false;

        slider = sliderObject.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.fillRect = fillRect;
        slider.targetGraphic = background;
        slider.handleRect = null;
    }

    private Vector3 GetHeadPosition()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            return transform.position + Vector3.up * 2f;
        }

        Bounds bounds = new Bounds(renderers[0].bounds.center, renderers[0].bounds.size);
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return new Vector3(bounds.center.x, bounds.max.y + headPadding, bounds.center.z);
    }

    private void UpdateBar(int current, int maximum)
    {
        if (slider != null)
        {
            slider.value = maximum > 0
                ? Mathf.Clamp01((float)current / maximum)
                : 0f;
        }
    }

    private static GameObject CreateUiObject(string objectName, Transform parent)
    {
        GameObject uiObject = new GameObject(
            objectName,
            typeof(RectTransform));
        uiObject.transform.SetParent(parent, false);
        return uiObject;
    }

    private static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
    }
}
