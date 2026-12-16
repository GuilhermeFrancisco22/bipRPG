using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Aula4BossHealthBarSetup
{
    private const string CanvasName = "BossHUDCanvas";
    private const string PanelName = "BossHealthPanel";
    private const string NameTextName = "BossNameText";
    private const string SliderName = "BossHealthSlider";

    [MenuItem("BipRPG/Aula 4/Configurar Barra de Vida do Boss")]
    private static void ConfigurarBarraDeVidaDoBoss()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Abra a cena da arena e saia do Play Mode antes de configurar a barra do boss.");
            return;
        }

        BossController boss = FindBoss(scene);
        if (boss == null)
        {
            Debug.LogError("Não foi encontrado um BossController na cena aberta.");
            return;
        }

        Configurar(scene, boss);
    }

    [MenuItem("BipRPG/Aula 4/Configurar Barra de Vida do Boss", true)]
    private static bool CanConfigureBossHealthBar()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return false;
        }

        BossController boss = FindBoss(scene);
        return boss != null &&
               (boss.health != null || boss.GetComponent<Health>() != null) &&
               FindPlayerHealth(scene) != null;
    }

    internal static bool Configurar(Scene scene, BossController boss)
    {
        if (!scene.IsValid() || !scene.isLoaded || boss == null || boss.gameObject.scene != scene)
        {
            Debug.LogError("A barra do boss precisa de uma cena carregada e de um boss pertencente a ela.", boss);
            return false;
        }

        Health bossHealth = boss.health != null ? boss.health : boss.GetComponent<Health>();
        if (bossHealth == null)
        {
            Debug.LogError("O Imperador Rubro precisa de um componente Health antes de criar a barra.", boss);
            return false;
        }

        Health playerHealth = FindPlayerHealth(scene);
        if (playerHealth == null)
        {
            Debug.LogError("O Bip precisa de um componente Health na cena para ocultar a barra ao morrer.");
            return false;
        }

        TMP_FontAsset font = FindFontAsset();
        if (font == null)
        {
            Debug.LogError("Nenhuma fonte TMP encontrada. Importe os recursos em Window > TextMeshPro > Import TMP Essential Resources.");
            return false;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar barra de vida do boss");

        GameObject canvasObject = FindSceneObject(scene, CanvasName);
        if (canvasObject == null)
        {
            canvasObject = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Criar Canvas da barra do boss");
        }

        Canvas canvas = GetOrAddComponent<Canvas>(canvasObject, "Configurar Canvas da barra do boss");
        if (canvas == null)
        {
            Undo.CollapseUndoOperations(undoGroup);
            Debug.LogError("Não foi possível criar o Canvas da barra do boss.", canvasObject);
            return false;
        }

        Undo.RecordObject(canvas, "Configurar Canvas da barra do boss");
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 20;

        CanvasScaler scaler = GetOrAddComponent<CanvasScaler>(canvasObject, "Configurar escala da barra do boss");
        if (scaler == null)
        {
            Undo.CollapseUndoOperations(undoGroup);
            Debug.LogError("Não foi possível criar o CanvasScaler da barra do boss.", canvasObject);
            return false;
        }

        Undo.RecordObject(scaler, "Configurar escala da barra do boss");
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (GetOrAddComponent<GraphicRaycaster>(canvasObject, "Configurar raycaster da barra do boss") == null)
        {
            Undo.CollapseUndoOperations(undoGroup);
            Debug.LogError("Não foi possível criar o GraphicRaycaster da barra do boss.", canvasObject);
            return false;
        }

        GameObject panel = GetOrCreateUiObject(canvasObject.transform, PanelName);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        Undo.RecordObject(panelRect, "Posicionar barra do boss");
        panelRect.anchorMin = new Vector2(0.5f, 0f);
        panelRect.anchorMax = new Vector2(0.5f, 0f);
        panelRect.pivot = new Vector2(0.5f, 0f);
        panelRect.anchoredPosition = new Vector2(0f, 32f);
        panelRect.sizeDelta = new Vector2(620f, 96f);

        Image panelImage = GetOrAddComponent<Image>(panel, "Configurar fundo da barra do boss");
        if (panelImage == null)
        {
            Undo.CollapseUndoOperations(undoGroup);
            Debug.LogError("Não foi possível criar o fundo da barra do boss.", panel);
            return false;
        }

        Undo.RecordObject(panelImage, "Configurar fundo da barra do boss");
        panelImage.color = new Color(0.025f, 0.035f, 0.055f, 0.88f);
        panelImage.raycastTarget = false;

        GameObject nameObject = GetOrCreateUiObject(panel.transform, NameTextName);
        RectTransform nameRect = nameObject.GetComponent<RectTransform>();
        Undo.RecordObject(nameRect, "Posicionar nome do boss");
        nameRect.anchorMin = new Vector2(0f, 0.55f);
        nameRect.anchorMax = new Vector2(1f, 1f);
        nameRect.offsetMin = new Vector2(18f, 0f);
        nameRect.offsetMax = new Vector2(-18f, -2f);

        TextMeshProUGUI nameText = GetOrAddComponent<TextMeshProUGUI>(
            nameObject,
            "Configurar nome do boss");
        if (nameText == null)
        {
            Undo.CollapseUndoOperations(undoGroup);
            Debug.LogError("Não foi possível criar o texto do nome do boss.", nameObject);
            return false;
        }

        Undo.RecordObject(nameText, "Configurar nome do boss");
        nameText.font = font;
        nameText.fontSize = 25f;
        nameText.fontStyle = FontStyles.Bold;
        nameText.color = Color.white;
        nameText.alignment = TextAlignmentOptions.Center;
        nameText.raycastTarget = false;
        nameText.text = boss.gameObject.name;

        GameObject sliderObject = GetOrCreateUiObject(panel.transform, SliderName);
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        Undo.RecordObject(sliderRect, "Posicionar barra de vida do boss");
        sliderRect.anchorMin = new Vector2(0f, 0.08f);
        sliderRect.anchorMax = new Vector2(1f, 0.48f);
        sliderRect.offsetMin = new Vector2(20f, 0f);
        sliderRect.offsetMax = new Vector2(-20f, 0f);

        GameObject backgroundObject = GetOrCreateUiObject(sliderObject.transform, "Background");
        RectTransform backgroundRect = backgroundObject.GetComponent<RectTransform>();
        Undo.RecordObject(backgroundRect, "Ajustar fundo da vida do boss");
        StretchToParent(backgroundRect, Vector2.zero, Vector2.zero);
        Image background = GetOrAddComponent<Image>(backgroundObject, "Configurar fundo da vida do boss");
        if (background == null)
        {
            Undo.CollapseUndoOperations(undoGroup);
            Debug.LogError("Não foi possível criar o fundo do Slider do boss.", backgroundObject);
            return false;
        }

        Undo.RecordObject(background, "Colorir fundo da vida do boss");
        background.color = new Color(0.08f, 0.025f, 0.035f, 1f);
        background.raycastTarget = false;

        GameObject fillAreaObject = GetOrCreateUiObject(sliderObject.transform, "Fill Area");
        RectTransform fillAreaRect = fillAreaObject.GetComponent<RectTransform>();
        Undo.RecordObject(fillAreaRect, "Ajustar preenchimento da vida do boss");
        StretchToParent(fillAreaRect, new Vector2(3f, 3f), new Vector2(-3f, -3f));

        GameObject fillObject = GetOrCreateUiObject(fillAreaObject.transform, "Fill");
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        Undo.RecordObject(fillRect, "Ajustar preenchimento da vida do boss");
        StretchToParent(fillRect, Vector2.zero, Vector2.zero);
        Image fill = GetOrAddComponent<Image>(fillObject, "Configurar preenchimento da vida do boss");
        if (fill == null)
        {
            Undo.CollapseUndoOperations(undoGroup);
            Debug.LogError("Não foi possível criar o preenchimento do Slider do boss.", fillObject);
            return false;
        }

        Undo.RecordObject(fill, "Colorir preenchimento da vida do boss");
        fill.color = new Color(0.8f, 0.035f, 0.06f, 1f);
        fill.raycastTarget = false;

        Slider slider = GetOrAddComponent<Slider>(sliderObject, "Configurar Slider do boss");
        if (slider == null)
        {
            Undo.CollapseUndoOperations(undoGroup);
            Debug.LogError("Não foi possível criar o Slider do boss.", sliderObject);
            return false;
        }

        Undo.RecordObject(slider, "Configurar Slider do boss");
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.wholeNumbers = false;
        slider.direction = Slider.Direction.LeftToRight;
        slider.interactable = false;
        slider.handleRect = null;
        slider.fillRect = fillRect;
        slider.targetGraphic = background;

        BossHealthBar bossHealthBar = GetOrAddComponent<BossHealthBar>(
            canvasObject,
            "Vincular barra de vida do boss");
        if (bossHealthBar == null)
        {
            Undo.CollapseUndoOperations(undoGroup);
            Debug.LogError("Não foi possível criar o controlador da barra do boss.", canvasObject);
            return false;
        }

        Undo.RecordObject(bossHealthBar, "Vincular barra de vida do boss");
        Undo.RecordObject(boss, "Vincular vida do boss");
        boss.health = bossHealth;
        bossHealthBar.boss = boss;
        bossHealthBar.playerHealth = playerHealth;
        bossHealthBar.panel = panel;
        bossHealthBar.bossNameText = nameText;
        bossHealthBar.healthSlider = slider;
        bossHealthBar.enabled = true;
        panel.SetActive(false);
        canvasObject.SetActive(true);

        EditorUtility.SetDirty(canvas);
        EditorUtility.SetDirty(scaler);
        EditorUtility.SetDirty(boss);
        EditorUtility.SetDirty(bossHealthBar);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Barra do boss criada: ela aparece ao despertar e encerra na morte do boss ou do Bip.", boss);
        return true;
    }

    private static BossController FindBoss(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            BossController boss = root.GetComponentInChildren<BossController>(true);
            if (boss != null)
            {
                return boss;
            }
        }

        return null;
    }

    private static Health FindPlayerHealth(Scene scene)
    {
        GameObject player = FindPlayer(scene);
        if (player == null)
        {
            return null;
        }

        Health health = player.GetComponentInParent<Health>();
        return health != null ? health : player.GetComponentInChildren<Health>(true);
    }

    internal static bool HasPlayerHealth(Scene scene)
    {
        return FindPlayerHealth(scene) != null;
    }

    private static GameObject FindPlayer(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                if (item.GetComponentInParent<TrainingDummy>() == null &&
                    (item.name == "Bip" ||
                     item.CompareTag("Player") ||
                     item.GetComponent<PlayerMovement>() != null))
                {
                    return item.gameObject;
                }
            }
        }

        return null;
    }

    private static TMP_FontAsset FindFontAsset()
    {
        TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;
        if (defaultFont != null)
        {
            return defaultFont;
        }

        foreach (string guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                AssetDatabase.GUIDToAssetPath(guid));
            if (font != null)
            {
                return font;
            }
        }

        return null;
    }

    private static GameObject FindSceneObject(Scene scene, string targetName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                if (item.name == targetName)
                {
                    return item.gameObject;
                }
            }
        }

        return null;
    }

    private static GameObject GetOrCreateUiObject(Transform parent, string objectName)
    {
        Transform existing = parent.Find(objectName);
        if (existing != null)
        {
            return existing.gameObject;
        }

        GameObject created = new GameObject(objectName, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(created, "Criar " + objectName);
        Undo.SetTransformParent(created.transform, parent, "Organizar " + objectName);
        return created;
    }

    private static T GetOrAddComponent<T>(GameObject target, string undoName)
        where T : Component
    {
        T component = target.GetComponent<T>();
        if (component == null)
        {
            component = Undo.AddComponent<T>(target);
        }
        else
        {
            Undo.RecordObject(component, undoName);
        }

        return component;
    }

    private static void StretchToParent(
        RectTransform rectTransform,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = offsetMin;
        rectTransform.offsetMax = offsetMax;
    }
}
