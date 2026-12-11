using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VictoryScreenSetup
{
    private const string CanvasName = "VictoryCanvas";
    private const string PanelName = "VictoryPanel";
    private const string TextName = "VictoryText";

    [MenuItem("BipRPG/Configurar Tela de Vitória")]
    private static void ConfigureVictoryScreen()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Abra a cena da arena e saia do Play Mode antes de configurar a tela de vitória.");
            return;
        }

        BossController boss = FindBoss(scene);
        if (boss == null)
        {
            Debug.LogError("Não foi encontrado um BossController na cena ativa.");
            return;
        }

        Configure(scene, boss);
    }

    internal static bool Configure(Scene scene, BossController boss)
    {
        if (!scene.IsValid() || !scene.isLoaded || boss == null || boss.gameObject.scene != scene)
        {
            Debug.LogError("A tela de vitória precisa de uma cena carregada e do boss dessa cena.", boss);
            return false;
        }

        Health bossHealth = boss.health != null ? boss.health : boss.GetComponent<Health>();
        if (bossHealth == null)
        {
            Debug.LogError("O Imperador Rubro precisa de um componente Health.", boss);
            return false;
        }

        GameObject player = FindPlayer(scene);
        if (player == null)
        {
            Debug.LogError("Não foi encontrado o Bip (tag Player) na cena ativa.");
            return false;
        }

        Health playerHealth = player.GetComponentInParent<Health>();
        if (playerHealth == null)
        {
            playerHealth = player.GetComponentInChildren<Health>(true);
        }

        if (playerHealth == null)
        {
            Debug.LogError("O Bip precisa de um componente Health para configurar a tela de vitória.", player);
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
        Undo.SetCurrentGroupName("Configurar tela de vitória");

        Undo.RecordObject(boss, "Vincular vida do Imperador Rubro");
        boss.health = bossHealth;
        PrefabUtility.RecordPrefabInstancePropertyModifications(boss);

        GameObject canvasObject = FindSceneObject(scene, CanvasName);
        if (canvasObject == null)
        {
            canvasObject = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Criar Canvas de vitória");
        }

        Canvas canvas = GetOrAddComponent<Canvas>(canvasObject, "Configurar Canvas de vitória");
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 120;

        CanvasScaler scaler = GetOrAddComponent<CanvasScaler>(canvasObject, "Configurar escala da vitória");
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        GetOrAddComponent<GraphicRaycaster>(canvasObject, "Configurar raycaster da vitória");

        GameObject panel = GetOrCreateUiObject(canvasObject.transform, PanelName);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        Undo.RecordObject(panelRect, "Expandir painel de vitória");
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image panelImage = GetOrAddComponent<Image>(panel, "Configurar fundo da vitória");
        panelImage.color = new Color(0.015f, 0.04f, 0.025f, 0.94f);
        panelImage.raycastTarget = false;

        GameObject textObject = GetOrCreateUiObject(panel.transform, TextName);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        Undo.RecordObject(textRect, "Centralizar texto de vitória");
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(48f, 48f);
        textRect.offsetMax = new Vector2(-48f, -48f);

        TextMeshProUGUI victoryText = GetOrAddComponent<TextMeshProUGUI>(
            textObject,
            "Configurar mensagem de vitória");
        victoryText.font = font;
        victoryText.fontSize = 68f;
        victoryText.fontStyle = FontStyles.Bold;
        victoryText.color = Color.white;
        victoryText.alignment = TextAlignmentOptions.Center;
        victoryText.raycastTarget = false;
        victoryText.text = "VOCÊ VENCEU O IMPERADOR RUBRO!\nTODOS ESTÃO A SALVO";

        VictoryController controller = GetOrAddComponent<VictoryController>(
            canvasObject,
            "Vincular fluxo de vitória");
        controller.boss = boss;
        controller.playerHealth = playerHealth;
        controller.playerMovement = player.GetComponentInParent<PlayerMovement>();
        if (controller.playerMovement == null)
        {
            controller.playerMovement = player.GetComponentInChildren<PlayerMovement>(true);
        }

        controller.playerCombat = player.GetComponentInParent<PlayerCombat>();
        if (controller.playerCombat == null)
        {
            controller.playerCombat = player.GetComponentInChildren<PlayerCombat>(true);
        }

        controller.victoryPanel = panel;
        controller.victoryText = victoryText;
        controller.restartDelay = 5f;
        controller.enabled = true;

        Undo.RecordObject(panel, "Ocultar painel de vitória inicialmente");
        panel.SetActive(false);
        Undo.RecordObject(canvasObject, "Ativar Canvas de vitória");
        canvasObject.SetActive(true);

        EditorUtility.SetDirty(canvas);
        EditorUtility.SetDirty(scaler);
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(boss);
        EditorUtility.SetDirty(bossHealth);
        EditorUtility.SetDirty(playerHealth);
        EditorUtility.SetDirty(panel);
        EditorUtility.SetDirty(victoryText);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Tela de vitória configurada: ao derrotar o Imperador Rubro, a cena reinicia no menu inicial.", controller);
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
