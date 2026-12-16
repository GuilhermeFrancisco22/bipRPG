using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BetaSetup
{
    private const string SceneFolderPath = "Assets/_Project/Scenes";
    private const string MenuScenePath = SceneFolderPath + "/MainMenu.unity";
    private const string GameplayScenePath = "Assets/Scenes/SampleScene.unity";
    private const string DataFolderPath = "Assets/_Project/Data";
    private const string CreditsAssetPath = DataFolderPath + "/Credits.asset";
    private const string CanvasName = "MainMenuCanvas";
    private const string PausePanelName = "PausePanel";

    [MenuItem("BipRPG/Beta/Criar Menu Inicial")]
    private static void CreateMainMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Saia do Play Mode antes de criar a cena do menu inicial.");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScenePath) != null)
        {
            EditorUtility.DisplayDialog(
                "Cena já existe",
                "A cena MainMenu.unity já existe. Nenhum arquivo foi sobrescrito.",
                "OK");
            return;
        }

        TMP_FontAsset font = FindFontAsset();
        if (font == null)
        {
            Debug.LogError("Nenhuma fonte TMP encontrada. Importe os recursos em Window > TextMeshPro > Import TMP Essential Resources.");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GameplayScenePath) == null)
        {
            Debug.LogError("A cena Assets/Scenes/SampleScene.unity não foi encontrada.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        EnsureSceneFolder();
        EnsureDataFolder();
        CreditsData creditsData = GetOrCreateCreditsData();
        if (creditsData == null)
        {
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Criar menu inicial Beta");

        Scene scene = EditorSceneManager.NewScene(
            NewSceneSetup.EmptyScene,
            NewSceneMode.Single);
        GameObject canvasObject = CreateCanvas(scene);

        CreateBackground(canvasObject.transform);
        CreateText(
            canvasObject.transform,
            "Title",
            "BIP: A Última Centelha",
            font,
            64f,
            new Vector2(0f, 280f),
            new Vector2(1500f, 110f),
            FontStyles.Bold);
        CreateText(
            canvasObject.transform,
            "Subtitle",
            "beta 0.9",
            font,
            28f,
            new Vector2(0f, 195f),
            new Vector2(700f, 55f),
            FontStyles.Normal);

        Button startButton = CreateButton(
            canvasObject.transform,
            "StartButton",
            "Iniciar",
            font,
            new Vector2(0f, 55f));
        Button creditsButton = CreateButton(
            canvasObject.transform,
            "CreditsButton",
            "Créditos",
            font,
            new Vector2(0f, -40f));
        Button quitButton = CreateButton(
            canvasObject.transform,
            "QuitButton",
            "Sair",
            font,
            new Vector2(0f, -135f));

        GameObject creditsPanel = CreateCreditsPanel(
            canvasObject.transform,
            font,
            out Button closeCreditsButton,
            out ScrollRect creditsScrollRect,
            out RectTransform creditsContent,
            out TextMeshProUGUI creditsText);
        MainMenu mainMenu = Undo.AddComponent<MainMenu>(canvasObject);
        mainMenu.startButton = startButton;
        mainMenu.creditsButton = creditsButton;
        mainMenu.quitButton = quitButton;
        mainMenu.closeCreditsButton = closeCreditsButton;
        mainMenu.creditsPanel = creditsPanel;

        CreditsPanel creditsPanelController = Undo.AddComponent<CreditsPanel>(creditsPanel);
        creditsPanelController.creditsData = creditsData;
        creditsPanelController.mainMenu = mainMenu;
        creditsPanelController.scrollRect = creditsScrollRect;
        creditsPanelController.content = creditsContent;
        creditsPanelController.creditsText = creditsText;
        creditsPanelController.closeButton = closeCreditsButton;

        EventSystem eventSystem = CreateEventSystem(scene, startButton);

        EditorUtility.SetDirty(mainMenu);
        EditorUtility.SetDirty(creditsPanelController);
        EditorUtility.SetDirty(eventSystem);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, MenuScenePath))
        {
            Debug.LogError("Não foi possível salvar a cena do menu inicial em " + MenuScenePath + ".");
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        AddScenesToBuildSettings();
        AssetDatabase.Refresh();
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Cena do menu inicial criada em " + MenuScenePath + ".");
    }

    [MenuItem("BipRPG/Beta/Criar Menu de Pausa")]
    private static void CreatePauseMenu()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Abra uma cena e saia do Play Mode antes de criar o menu de pausa.");
            return;
        }

        if (FindSceneObject(scene, PausePanelName) != null)
        {
            Debug.LogError("A cena já contém um objeto PausePanel. Nenhum painel foi criado.");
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
        Undo.SetCurrentGroupName("Criar menu de pausa");

        Canvas canvas = FindOverlayCanvas(scene);
        if (canvas == null)
        {
            GameObject canvasObject = new GameObject(
                "PauseMenuCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Criar Canvas do menu de pausa");
            SceneManager.MoveGameObjectToScene(canvasObject, scene);
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 130;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }
        else
        {
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = Undo.AddComponent<CanvasScaler>(canvas.gameObject);
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }
            else
            {
                Undo.RecordObject(scaler, "Configurar escala do menu de pausa");
            }

            GraphicRaycaster raycaster = GetOrAddComponent<GraphicRaycaster>(
                canvas.gameObject,
                "Configurar raycaster do menu de pausa");
            raycaster.enabled = true;
        }

        GameObject panel = CreateRectObject(PausePanelName, canvas.transform);
        StretchToParent(panel.GetComponent<RectTransform>());
        Image panelImage = Undo.AddComponent<Image>(panel);
        panelImage.color = new Color(0.01f, 0.015f, 0.035f, 0.94f);
        panelImage.raycastTarget = true;

        CreateText(
            panel.transform,
            "PauseTitle",
            "Pausado",
            font,
            64f,
            new Vector2(0f, 220f),
            new Vector2(1000f, 110f),
            FontStyles.Bold);
        Button continueButton = CreateButton(
            panel.transform,
            "ContinueButton",
            "Continuar",
            font,
            new Vector2(0f, 70f));
        Button mainMenuButton = CreateButton(
            panel.transform,
            "MainMenuButton",
            "Menu inicial",
            font,
            new Vector2(0f, -30f));
        Button quitButton = CreateButton(
            panel.transform,
            "QuitButton",
            "Sair",
            font,
            new Vector2(0f, -130f));

        PauseMenu pauseMenu = GetOrAddComponent<PauseMenu>(
            canvas.gameObject,
            "Vincular menu de pausa");
        pauseMenu.pausePanel = panel;
        pauseMenu.continueButton = continueButton;
        pauseMenu.mainMenuButton = mainMenuButton;
        pauseMenu.quitButton = quitButton;
        pauseMenu.playerMovement = FindComponent<PlayerMovement>(scene);
        pauseMenu.playerCombat = FindComponent<PlayerCombat>(scene);
        pauseMenu.playerCameraOrbit = FindComponent<PlayerCameraOrbit>(scene);
        pauseMenu.dialogueUI = FindComponent<DialogueUI>(scene);

        VictoryController victoryController = FindComponent<VictoryController>(scene);
        pauseMenu.victoryPanel = victoryController != null ? victoryController.victoryPanel : null;
        GameOverController gameOverController = FindComponent<GameOverController>(scene);
        pauseMenu.defeatPanel = gameOverController != null ? gameOverController.gameOverPanel : null;

        List<PlayableDirector> cutsceneList = FindComponents<PlayableDirector>(scene);
        pauseMenu.cutscenes = cutsceneList.ToArray();

        EnsureInputSystemEventSystem(scene, continueButton);
        panel.SetActive(false);

        EditorUtility.SetDirty(pauseMenu);
        EditorUtility.SetDirty(panel);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Menu de pausa configurado na cena " + scene.name + ".", pauseMenu);
    }

    private static GameObject CreateCanvas(Scene scene)
    {
        GameObject canvasObject = new GameObject(
            CanvasName,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasObject, "Criar Canvas do menu");
        SceneManager.MoveGameObjectToScene(canvasObject, scene);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        return canvasObject;
    }

    private static void CreateBackground(Transform parent)
    {
        GameObject background = CreateRectObject("Background", parent);
        StretchToParent(background.GetComponent<RectTransform>());

        Image image = Undo.AddComponent<Image>(background);
        image.color = new Color(0.018f, 0.025f, 0.055f, 1f);
        image.raycastTarget = false;
    }

    private static GameObject CreateCreditsPanel(
        Transform parent,
        TMP_FontAsset font,
        out Button closeButton,
        out ScrollRect scrollRect,
        out RectTransform content,
        out TextMeshProUGUI creditsText)
    {
        GameObject panel = CreateRectObject("CreditsPanel", parent);
        StretchToParent(panel.GetComponent<RectTransform>());

        Image panelImage = Undo.AddComponent<Image>(panel);
        panelImage.color = new Color(0.01f, 0.015f, 0.035f, 0.98f);
        panelImage.raycastTarget = true;

        CreateText(
            panel.transform,
            "CreditsTitle",
            "Créditos",
            font,
            56f,
            new Vector2(0f, 350f),
            new Vector2(1000f, 100f),
            FontStyles.Bold);

        GameObject viewportObject = CreateRectObject("CreditsViewport", panel.transform);
        RectTransform viewport = viewportObject.GetComponent<RectTransform>();
        SetCenteredRect(viewport, new Vector2(0f, -10f), new Vector2(1100f, 560f));

        Image viewportImage = Undo.AddComponent<Image>(viewportObject);
        viewportImage.color = new Color(0.025f, 0.035f, 0.065f, 1f);
        viewportImage.raycastTarget = true;
        Undo.AddComponent<RectMask2D>(viewportObject);

        GameObject contentObject = CreateRectObject("CreditsContent", viewportObject.transform);
        content = contentObject.GetComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.offsetMin = new Vector2(24f, 0f);
        content.offsetMax = new Vector2(-24f, 0f);

        creditsText = Undo.AddComponent<TextMeshProUGUI>(contentObject);
        creditsText.font = font;
        creditsText.fontSize = 30f;
        creditsText.color = Color.white;
        creditsText.alignment = TextAlignmentOptions.TopLeft;
        creditsText.textWrappingMode = TextWrappingModes.Normal;
        creditsText.raycastTarget = false;
        creditsText.margin = new Vector4(8f, 14f, 8f, 14f);

        ContentSizeFitter contentSizeFitter = Undo.AddComponent<ContentSizeFitter>(contentObject);
        contentSizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect = Undo.AddComponent<ScrollRect>(viewportObject);
        scrollRect.viewport = viewport;
        scrollRect.content = content;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;

        closeButton = CreateButton(
            panel.transform,
            "CloseCreditsButton",
            "Voltar",
            font,
            new Vector2(0f, -360f));
        panel.SetActive(false);
        return panel;
    }

    private static CreditsData GetOrCreateCreditsData()
    {
        UnityEngine.Object existingAsset = AssetDatabase.LoadMainAssetAtPath(CreditsAssetPath);
        if (existingAsset != null)
        {
            CreditsData existingCredits = existingAsset as CreditsData;
            if (existingCredits == null)
            {
                Debug.LogError("Já existe um asset em " + CreditsAssetPath + " que não é CreditsData.");
            }

            return existingCredits;
        }

        CreditsData credits = ScriptableObject.CreateInstance<CreditsData>();
        credits.sections = new List<CreditsData.Section>
        {
            new CreditsData.Section
            {
                title = "Direção e game design",
                lines = new List<string> { "[Nome do professor]" }
            },
            new CreditsData.Section
            {
                title = "Programação",
                lines = new List<string> { "[Nomes da turma]" }
            },
            new CreditsData.Section
            {
                title = "Arte e personagens",
                lines = new List<string> { "[Nomes]" }
            },
            new CreditsData.Section
            {
                title = "Música e sons",
                lines = new List<string> { "[Nomes ou fontes]" }
            },
            new CreditsData.Section
            {
                title = "Ferramentas",
                lines = new List<string> { "Unity 6, VS Code, Claude, Gemini e ChatGPT" }
            },
            new CreditsData.Section
            {
                title = "Agradecimentos",
                lines = new List<string> { "[Nomes]" }
            }
        };

        AssetDatabase.CreateAsset(credits, CreditsAssetPath);
        EditorUtility.SetDirty(credits);
        AssetDatabase.SaveAssets();
        return credits;
    }

    private static Button CreateButton(
        Transform parent,
        string objectName,
        string label,
        TMP_FontAsset font,
        Vector2 position)
    {
        GameObject buttonObject = CreateRectObject(objectName, parent);
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        SetCenteredRect(buttonRect, position, new Vector2(360f, 72f));

        Image image = Undo.AddComponent<Image>(buttonObject);
        image.color = new Color(0.72f, 0.08f, 0.1f, 1f);
        image.raycastTarget = true;

        Button button = Undo.AddComponent<Button>(buttonObject);
        button.targetGraphic = image;
        button.interactable = true;

        GameObject labelObject = CreateRectObject("Label", buttonObject.transform);
        StretchToParent(labelObject.GetComponent<RectTransform>());
        TextMeshProUGUI labelText = Undo.AddComponent<TextMeshProUGUI>(labelObject);
        ConfigureText(labelText, label, font, 30f, FontStyles.Bold);

        return button;
    }

    private static void CreateText(
        Transform parent,
        string objectName,
        string value,
        TMP_FontAsset font,
        float fontSize,
        Vector2 position,
        Vector2 size,
        FontStyles style)
    {
        GameObject textObject = CreateRectObject(objectName, parent);
        SetCenteredRect(textObject.GetComponent<RectTransform>(), position, size);

        TextMeshProUGUI text = Undo.AddComponent<TextMeshProUGUI>(textObject);
        ConfigureText(text, value, font, fontSize, style);
    }

    private static void ConfigureText(
        TextMeshProUGUI text,
        string value,
        TMP_FontAsset font,
        float fontSize,
        FontStyles style)
    {
        text.font = font;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.text = value;
    }

    private static EventSystem CreateEventSystem(Scene scene, Button startButton)
    {
        GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
        Undo.RegisterCreatedObjectUndo(eventSystemObject, "Criar EventSystem");
        SceneManager.MoveGameObjectToScene(eventSystemObject, scene);

        EventSystem eventSystem = eventSystemObject.GetComponent<EventSystem>();
        eventSystem.firstSelectedGameObject = startButton.gameObject;

        InputSystemUIInputModule inputModule = Undo.AddComponent<InputSystemUIInputModule>(eventSystemObject);
        inputModule.AssignDefaultActions();

        return eventSystem;
    }

    private static void EnsureInputSystemEventSystem(Scene scene, Button firstButton)
    {
        EventSystem eventSystem = FindComponent<EventSystem>(scene);
        if (eventSystem == null || !eventSystem.isActiveAndEnabled)
        {
            GameObject eventSystemObject = new GameObject("PauseMenuEventSystem", typeof(EventSystem));
            Undo.RegisterCreatedObjectUndo(eventSystemObject, "Criar EventSystem do menu de pausa");
            SceneManager.MoveGameObjectToScene(eventSystemObject, scene);
            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }

        Undo.RecordObject(eventSystem, "Selecionar botão Continuar");
        eventSystem.firstSelectedGameObject = firstButton.gameObject;

        InputSystemUIInputModule inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
        {
            foreach (BaseInputModule existingModule in eventSystem.GetComponents<BaseInputModule>())
            {
                if (existingModule.enabled)
                {
                    Undo.RecordObject(existingModule, "Desativar módulo de entrada antigo");
                    existingModule.enabled = false;
                }
            }

            inputModule = Undo.AddComponent<InputSystemUIInputModule>(eventSystem.gameObject);
            inputModule.AssignDefaultActions();
        }

        if (!inputModule.enabled)
        {
            Undo.RecordObject(inputModule, "Ativar módulo de entrada do menu de pausa");
            inputModule.enabled = true;
        }
    }

    private static Canvas FindOverlayCanvas(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
            {
                if (canvas.isActiveAndEnabled &&
                    canvas.renderMode == RenderMode.ScreenSpaceOverlay &&
                    canvas.rootCanvas == canvas)
                {
                    return canvas;
                }
            }
        }

        return null;
    }

    private static GameObject FindSceneObject(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                if (item.name == objectName)
                {
                    return item.gameObject;
                }
            }
        }

        return null;
    }

    private static T FindComponent<T>(Scene scene)
        where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T component = root.GetComponentInChildren<T>(true);
            if (component != null)
            {
                return component;
            }
        }

        return null;
    }

    private static List<T> FindComponents<T>(Scene scene)
        where T : Component
    {
        List<T> components = new List<T>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            components.AddRange(root.GetComponentsInChildren<T>(true));
        }

        return components;
    }

    private static T GetOrAddComponent<T>(GameObject target, string undoName)
        where T : Component
    {
        T component = target.GetComponent<T>();
        if (component == null)
        {
            return Undo.AddComponent<T>(target);
        }

        Undo.RecordObject(component, undoName);
        return component;
    }

    private static GameObject CreateRectObject(string objectName, Transform parent)
    {
        GameObject uiObject = new GameObject(objectName, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(uiObject, "Criar " + objectName);
        Undo.SetTransformParent(uiObject.transform, parent, "Organizar " + objectName);
        return uiObject;
    }

    private static void SetCenteredRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void StretchToParent(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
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

    private static void EnsureSceneFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Project"))
        {
            AssetDatabase.CreateFolder("Assets", "_Project");
        }

        if (!AssetDatabase.IsValidFolder(SceneFolderPath))
        {
            AssetDatabase.CreateFolder("Assets/_Project", "Scenes");
        }
    }

    private static void EnsureDataFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Project"))
        {
            AssetDatabase.CreateFolder("Assets", "_Project");
        }

        if (!AssetDatabase.IsValidFolder(DataFolderPath))
        {
            AssetDatabase.CreateFolder("Assets/_Project", "Data");
        }
    }

    private static void AddScenesToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(MenuScenePath, true)
        };
        bool gameplaySceneAdded = false;

        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.path == MenuScenePath)
            {
                continue;
            }

            if (scene.path == GameplayScenePath)
            {
                scenes.Add(new EditorBuildSettingsScene(GameplayScenePath, true));
                gameplaySceneAdded = true;
            }
            else
            {
                scenes.Add(scene);
            }
        }

        if (!gameplaySceneAdded)
        {
            scenes.Add(new EditorBuildSettingsScene(GameplayScenePath, true));
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
