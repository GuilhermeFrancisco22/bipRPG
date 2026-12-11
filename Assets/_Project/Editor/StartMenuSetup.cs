using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class StartMenuSetup
{
    private const string CanvasName = "StartMenuCanvas";
    private const string LegacyPanelName = "StartMenuPanel";
    private const string TitlePanelName = "TitlePanel";
    private const string InstructionsPanelName = "InstructionsPanel";
    private const string TitleName = "Title";
    private const string InstructionsTitleName = "InstructionsTitle";
    private const string ControlsName = "Controls";
    private const string PlayButtonName = "PlayButton";
    private const string PlayButtonLabelName = "Label";
    private const string StartGameButtonName = "StartGameButton";
    private const string StartGameButtonLabelName = "Label";

    [MenuItem("BipRPG/Configurar Menu Como Jogar")]
    private static void ConfigureStartMenu()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Abra uma cena e saia do Play Mode antes de configurar o menu inicial.");
            return;
        }

        TMP_FontAsset font = FindFontAsset();
        if (font == null)
        {
            Debug.LogError("Nenhuma fonte TMP encontrada. Importe os recursos em Window > TextMeshPro > Import TMP Essential Resources.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar menu Como Jogar");

        GameObject canvasObject = FindSceneObject(scene, CanvasName);
        if (canvasObject == null)
        {
            canvasObject = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Criar menu inicial");
        }

        Canvas canvas = GetOrAddComponent<Canvas>(canvasObject, "Configurar Canvas do menu");
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 150;

        CanvasScaler scaler = GetOrAddComponent<CanvasScaler>(canvasObject, "Configurar escala do menu");
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        GetOrAddComponent<GraphicRaycaster>(canvasObject, "Configurar raycaster do menu");

        GameObject legacyPanel = FindSceneObject(scene, LegacyPanelName);
        if (legacyPanel != null)
        {
            Undo.RecordObject(legacyPanel, "Desativar menu antigo");
            legacyPanel.SetActive(false);
        }

        GameObject titlePanel = GetOrCreateUiObject(canvasObject.transform, TitlePanelName);
        ConfigurePanel(titlePanel, "Configurar painel de título");
        GameObject instructionsPanel = GetOrCreateUiObject(canvasObject.transform, InstructionsPanelName);
        ConfigurePanel(instructionsPanel, "Configurar painel de instruções");

        GameObject titleObject = GetOrCreateUiObject(titlePanel.transform, TitleName);
        RectTransform titleRect = titleObject.GetComponent<RectTransform>();
        Undo.RecordObject(titleRect, "Posicionar nome do jogo");
        titleRect.anchorMin = new Vector2(0.5f, 0.5f);
        titleRect.anchorMax = new Vector2(0.5f, 0.5f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.sizeDelta = new Vector2(900f, 180f);
        titleRect.anchoredPosition = new Vector2(0f, 120f);
        ConfigureText(
            GetOrAddComponent<TextMeshProUGUI>(titleObject, "Configurar nome do jogo"),
            font,
            64f,
            FontStyles.Bold,
            TextAlignmentOptions.Center,
            "BIP a última centelha");

        Button playButton = ConfigureButton(
            titlePanel.transform,
            PlayButtonName,
            PlayButtonLabelName,
            "JOGAR",
            font);

        GameObject instructionsTitleObject = GetOrCreateUiObject(
            instructionsPanel.transform,
            InstructionsTitleName);
        RectTransform instructionsTitleRect = instructionsTitleObject.GetComponent<RectTransform>();
        Undo.RecordObject(instructionsTitleRect, "Posicionar título das instruções");
        instructionsTitleRect.anchorMin = new Vector2(0.5f, 1f);
        instructionsTitleRect.anchorMax = new Vector2(0.5f, 1f);
        instructionsTitleRect.pivot = new Vector2(0.5f, 1f);
        instructionsTitleRect.sizeDelta = new Vector2(760f, 100f);
        instructionsTitleRect.anchoredPosition = new Vector2(0f, -55f);
        ConfigureText(
            GetOrAddComponent<TextMeshProUGUI>(instructionsTitleObject, "Configurar título das instruções"),
            font,
            54f,
            FontStyles.Bold,
            TextAlignmentOptions.Center,
            "COMO JOGAR");

        GameObject controlsObject = GetOrCreateUiObject(instructionsPanel.transform, ControlsName);
        RectTransform controlsRect = controlsObject.GetComponent<RectTransform>();
        Undo.RecordObject(controlsRect, "Posicionar comandos do menu");
        controlsRect.anchorMin = Vector2.zero;
        controlsRect.anchorMax = Vector2.one;
        controlsRect.offsetMin = new Vector2(70f, 170f);
        controlsRect.offsetMax = new Vector2(-70f, -185f);
        ConfigureText(
            GetOrAddComponent<TextMeshProUGUI>(controlsObject, "Configurar comandos do menu"),
            font,
            30f,
            FontStyles.Normal,
            TextAlignmentOptions.Center,
            "MOVIMENTAÇÃO: WASD\n\nCORRER: SHIFT (segurar)\n\nDASH: CTRL\n\nPULAR: ESPAÇO\n\nDISPARAR: Q ou botão direito do mouse");

        Button startGameButton = ConfigureButton(
            instructionsPanel.transform,
            StartGameButtonName,
            StartGameButtonLabelName,
            "COMEÇAR",
            font);

        StartMenuController controller = GetOrAddComponent<StartMenuController>(
            canvasObject,
            "Vincular menu inicial");
        controller.titlePanel = titlePanel;
        controller.instructionsPanel = instructionsPanel;
        controller.playButton = playButton;
        controller.startGameButton = startGameButton;
        controller.enabled = true;

        EventSystem eventSystem = EnsureEventSystem(scene);
        Undo.RecordObject(eventSystem, "Selecionar botão inicial do menu");
        eventSystem.firstSelectedGameObject = playButton.gameObject;
        Undo.RecordObject(titlePanel, "Ativar tela de título");
        titlePanel.SetActive(true);
        Undo.RecordObject(instructionsPanel, "Desativar tela de instruções");
        instructionsPanel.SetActive(false);
        Undo.RecordObject(canvasObject, "Ativar menu inicial");
        canvasObject.SetActive(true);

        EditorUtility.SetDirty(canvas);
        EditorUtility.SetDirty(scaler);
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(titlePanel);
        EditorUtility.SetDirty(instructionsPanel);
        EditorUtility.SetDirty(playButton);
        EditorUtility.SetDirty(startGameButton);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Menu inicial configurado: Jogar abre as instruções, e Começar inicia a partida.", controller);
    }

    private static void ConfigurePanel(GameObject panel, string undoName)
    {
        RectTransform rect = panel.GetComponent<RectTransform>();
        Undo.RecordObject(rect, undoName);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = GetOrAddComponent<Image>(panel, undoName);
        image.color = new Color(0.018f, 0.025f, 0.055f, 0.96f);
        image.raycastTarget = true;
    }

    private static Button ConfigureButton(
        Transform parent,
        string buttonName,
        string labelName,
        string label,
        TMP_FontAsset font)
    {
        GameObject buttonObject = GetOrCreateUiObject(parent, buttonName);
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        Undo.RecordObject(buttonRect, "Posicionar botão do menu");
        buttonRect.anchorMin = new Vector2(0.5f, 0f);
        buttonRect.anchorMax = new Vector2(0.5f, 0f);
        buttonRect.pivot = new Vector2(0.5f, 0f);
        buttonRect.sizeDelta = new Vector2(300f, 76f);
        buttonRect.anchoredPosition = new Vector2(0f, 52f);

        Image buttonImage = GetOrAddComponent<Image>(buttonObject, "Configurar visual do botão");
        buttonImage.color = new Color(0.72f, 0.08f, 0.1f, 1f);
        buttonImage.raycastTarget = true;
        Button button = GetOrAddComponent<Button>(buttonObject, "Configurar botão do menu");
        button.targetGraphic = buttonImage;
        button.interactable = true;

        GameObject labelObject = GetOrCreateUiObject(buttonObject.transform, labelName);
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        Undo.RecordObject(labelRect, "Expandir texto do botão");
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        ConfigureText(
            GetOrAddComponent<TextMeshProUGUI>(labelObject, "Configurar texto do botão"),
            font,
            30f,
            FontStyles.Bold,
            TextAlignmentOptions.Center,
            label);
        return button;
    }

    private static EventSystem EnsureEventSystem(Scene scene)
    {
        EventSystem eventSystem = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            eventSystem = root.GetComponentInChildren<EventSystem>(true);
            if (eventSystem != null)
            {
                break;
            }
        }

        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
            Undo.RegisterCreatedObjectUndo(eventSystemObject, "Criar EventSystem");
            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }

        InputSystemUIInputModule inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
        {
            StandaloneInputModule legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (legacyModule != null)
            {
                Undo.RecordObject(legacyModule, "Desativar módulo de UI antigo");
                legacyModule.enabled = false;
            }

            inputModule = Undo.AddComponent<InputSystemUIInputModule>(eventSystem.gameObject);
            inputModule.AssignDefaultActions();
        }

        if (!eventSystem.gameObject.activeSelf)
        {
            Undo.RecordObject(eventSystem.gameObject, "Ativar EventSystem");
            eventSystem.gameObject.SetActive(true);
        }

        Undo.RecordObject(eventSystem, "Ativar EventSystem");
        eventSystem.enabled = true;
        EditorUtility.SetDirty(eventSystem);
        EditorUtility.SetDirty(inputModule);
        return eventSystem;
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

    private static void ConfigureText(
        TextMeshProUGUI text,
        TMP_FontAsset font,
        float size,
        FontStyles style,
        TextAlignmentOptions alignment,
        string value)
    {
        text.font = font;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = Color.white;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.text = value;
        EditorUtility.SetDirty(text);
    }
}
