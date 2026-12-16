using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class GameOverSetup
{
    private const string CanvasName = "GameOverCanvas";
    private const string PanelName = "GameOverPanel";
    private const string TextName = "GameOverText";

    [MenuItem("BipRPG/Configurar Tela Game Over")]
    private static void ConfigurarTelaGameOver()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Abra uma cena e saia do Play Mode antes de configurar a tela Game Over.");
            return;
        }

        GameObject player = FindPlayer(scene);
        if (player == null)
        {
            Debug.LogError("Não foi encontrado o Bip (tag Player) na cena aberta.");
            return;
        }

        Health playerHealth = player.GetComponent<Health>();
        if (playerHealth == null)
        {
            playerHealth = player.GetComponentInChildren<Health>(true);
        }

        PlayerMovement playerMovement = player.GetComponentInChildren<PlayerMovement>(true);
        if (playerHealth == null || playerMovement == null)
        {
            Debug.LogError("O Bip precisa dos componentes Health e PlayerMovement.", player);
            return;
        }

        PlayerCombat playerCombat = player.GetComponentInChildren<PlayerCombat>(true);
        TMP_FontAsset font = FindFontAsset();
        if (font == null)
        {
            Debug.LogError("Nenhuma fonte TMP encontrada. Importe os recursos em Window > TextMeshPro > Import TMP Essential Resources.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar tela Game Over");

        GameObject canvasObject = FindSceneObject(scene, CanvasName);
        if (canvasObject == null)
        {
            canvasObject = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Criar Canvas Game Over");
        }

        Canvas canvas = GetOrAddComponent<Canvas>(canvasObject, "Configurar Canvas Game Over");
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = GetOrAddComponent<CanvasScaler>(canvasObject, "Configurar escala Game Over");
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        GetOrAddComponent<GraphicRaycaster>(canvasObject, "Configurar raycaster Game Over");

        GameObject panel = GetOrCreateUiObject(canvasObject.transform, PanelName);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        Undo.RecordObject(panelRect, "Expandir painel Game Over");
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image panelImage = GetOrAddComponent<Image>(panel, "Configurar fundo Game Over");
        panelImage.color = new Color(0.015f, 0.01f, 0.02f, 0.92f);
        panelImage.raycastTarget = false;

        GameObject textObject = GetOrCreateUiObject(panel.transform, TextName);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        Undo.RecordObject(textRect, "Centralizar texto Game Over");
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(24f, 24f);
        textRect.offsetMax = new Vector2(-24f, -24f);

        TextMeshProUGUI gameOverText = GetOrAddComponent<TextMeshProUGUI>(
            textObject,
            "Configurar texto Game Over");
        gameOverText.font = font;
        gameOverText.fontSize = 76f;
        gameOverText.fontStyle = FontStyles.Bold;
        gameOverText.color = Color.white;
        gameOverText.alignment = TextAlignmentOptions.Center;
        gameOverText.raycastTarget = false;
        gameOverText.text = "GAME OVER";

        Button mainMenuButton = CreateMainMenuButton(panel.transform, font);
        GameOverController controller = GetOrAddComponent<GameOverController>(
            canvasObject,
            "Vincular reinício após Game Over");
        controller.playerHealth = playerHealth;
        controller.playerMovement = playerMovement;
        controller.playerCombat = playerCombat;
        controller.gameOverPanel = panel;
        controller.gameOverText = gameOverText;
        controller.mainMenuButton = mainMenuButton;
        controller.restartDelay = 3f;
        controller.enabled = true;
        Undo.RecordObject(panel, "Ocultar painel Game Over inicialmente");
        panel.SetActive(false);
        Undo.RecordObject(canvasObject, "Ativar Canvas Game Over");
        canvasObject.SetActive(true);

        EditorUtility.SetDirty(canvas);
        EditorUtility.SetDirty(scaler);
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(playerHealth);
        EditorUtility.SetDirty(panel);
        EditorUtility.SetDirty(gameOverText);
        EditorUtility.SetDirty(mainMenuButton);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Tela Game Over configurada: ao zerar a vida do Bip, a cena reinicia e os poderes voltam a exigir o diálogo com Lumen.", controller);
    }

    [MenuItem("BipRPG/Configurar Tela Game Over", true)]
    private static bool CanConfigureGameOver()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return false;
        }

        GameObject player = FindPlayer(scene);
        if (player == null)
        {
            return false;
        }

        Health health = player.GetComponent<Health>();
        if (health == null)
        {
            health = player.GetComponentInChildren<Health>(true);
        }

        return health != null && player.GetComponentInChildren<PlayerMovement>(true) != null;
    }

    private static GameObject FindPlayer(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                if (item.GetComponentInParent<TrainingDummy>() == null &&
                    (item.name == "Bip" || item.CompareTag("Player")))
                {
                    return item.gameObject;
                }
            }
        }

        return null;
    }

    private static Button CreateMainMenuButton(Transform parent, TMP_FontAsset font)
    {
        GameObject buttonObject = GetOrCreateUiObject(parent, "MainMenuButton");
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        Undo.RecordObject(buttonRect, "Posicionar botão Menu inicial");
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = new Vector2(0f, -390f);
        buttonRect.sizeDelta = new Vector2(360f, 76f);

        Image image = GetOrAddComponent<Image>(buttonObject, "Configurar botão Menu inicial");
        image.color = new Color(0.72f, 0.08f, 0.1f, 1f);
        image.raycastTarget = true;

        Button button = GetOrAddComponent<Button>(buttonObject, "Configurar botão Menu inicial");
        button.targetGraphic = image;
        button.interactable = true;

        GameObject labelObject = GetOrCreateUiObject(buttonObject.transform, "Label");
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        Undo.RecordObject(labelRect, "Expandir texto do botão Menu inicial");
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.pivot = new Vector2(0.5f, 0.5f);
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        TextMeshProUGUI label = GetOrAddComponent<TextMeshProUGUI>(
            labelObject,
            "Configurar texto do botão Menu inicial");
        label.font = font;
        label.fontSize = 30f;
        label.fontStyle = FontStyles.Bold;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.text = "Menu inicial";
        buttonObject.SetActive(true);
        return button;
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
}
