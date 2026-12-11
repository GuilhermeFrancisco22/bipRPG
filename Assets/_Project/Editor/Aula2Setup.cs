using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public static class Aula2Setup
{
    private const string MenuPath = "BipRPG/Aula 2/Criar Barra de Vida";
    private const string DialogueMenuPath = "BipRPG/Aula 2/Criar Falas do Lumen";
    private const string DialogueBoxMenuPath = "BipRPG/Aula 2/Criar Caixa de Diálogo";
    private const string ConfigureLumenMenuPath = "BipRPG/Aula 2/Configurar Lumen";
    private const string AddLumenMenuPath = "BipRPG/Aula 2/Adicionar Lumen ao lado da praça";
    private const string PrepareCombatMenuPath = "BipRPG/Aula 2/Preparar Combate";
    private const string CreateDummyMenuPath = "BipRPG/Aula 2/Criar Dummy";
    private const string RestorePlayerMovementMenuPath = "BipRPG/Aula 1/Restaurar Movimento do Bip";
    private const string CanvasName = "HealthBarCanvas";
    private const string SliderName = "HealthBar";
    private const string DummyHealthBarCanvasName = "DummyHealthBarCanvas";
    private const string DialogueCanvasName = "DialogueCanvas";
    private const string DialoguePanelName = "DialoguePanel";
    private const string DialogueUIName = "DialogueUI";
    private const string InteractPromptName = "LumenInteractPrompt";
    private const string InteractPromptMessage = "Pressione E para conversar";
    private const string DialogueAssetPath = "Assets/_Project/Data/Lumen_Intro.asset";
    private const string LumenModelPath = "Assets/_Project/Art/Characters/Arcano_Lumen.glb";
    private const string LightPulsePrefabPath = "Assets/_Project/Prefabs/LightPulse.prefab";
    private const string LightPulseMaterialPath = "Assets/_Project/Materials/LightPulse_Cyan.mat";
    private const string DummyName = "Dummy";
    private const string AnimationFolderPath = "Assets/_Project/Animations";
    private const string AttackClipPath = AnimationFolderPath + "/Bip_Attack.anim";
    private const string CombatControllerPath = AnimationFolderPath + "/BipCombat.controller";
    private const string AttackParameterName = "Attack";
    private const string MovementParameterName = "Speed";
    private const string RunningClipAssetPath = "Assets/FBX_Animados/Bip_Animation/Meshy_AI_Cute_Explorer_Robot_20261127_animated_unity_humanoid_Running.fbx";
    private const string LumenSceneName = "Arcano Lumen";
    private const string GreyboxRootName = "Greybox_Aula1_Generated";

    [MenuItem(MenuPath)]
    private static void CriarBarraDeVida()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de criar a barra de vida.");
            return;
        }

        if (!Aula1AddBip.EnsurePlayerTagAndLayer(out _))
        {
            return;
        }

        GameObject player = FindPlayer(scene);
        if (player == null)
        {
            Debug.LogError("Não foi encontrado um objeto com a tag Player na cena aberta.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Criar barra de vida");

        Health health = player.GetComponent<Health>();
        if (health == null)
        {
            health = Undo.AddComponent<Health>(player);
        }

        GameObject existingCanvas = FindGeneratedCanvas(scene);
        if (existingCanvas != null)
        {
            Undo.DestroyObjectImmediate(existingCanvas);
        }

        GameObject canvasObject = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas));
        Undo.RegisterCreatedObjectUndo(canvasObject, "Criar Canvas da barra de vida");

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        Undo.RecordObject(canvas, "Configurar Canvas da barra de vida");
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler canvasScaler = Undo.AddComponent<CanvasScaler>(canvasObject);
        Undo.RecordObject(canvasScaler, "Configurar escala do Canvas");
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
        Undo.AddComponent<GraphicRaycaster>(canvasObject);

        GameObject sliderObject = CreateUiObject(SliderName, canvasObject.transform);
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        Undo.RecordObject(sliderRect, "Posicionar barra de vida");
        sliderRect.anchorMin = new Vector2(0f, 1f);
        sliderRect.anchorMax = new Vector2(0f, 1f);
        sliderRect.pivot = new Vector2(0f, 1f);
        sliderRect.anchoredPosition = new Vector2(24f, -24f);
        sliderRect.sizeDelta = new Vector2(280f, 24f);

        GameObject backgroundObject = CreateUiObject("Background", sliderObject.transform);
        RectTransform backgroundRect = backgroundObject.GetComponent<RectTransform>();
        Undo.RecordObject(backgroundRect, "Ajustar fundo da barra");
        StretchToParent(backgroundRect, Vector2.zero, Vector2.zero);
        Image background = Undo.AddComponent<Image>(backgroundObject);
        Undo.RecordObject(background, "Colorir fundo da barra");
        background.color = new Color(0.06f, 0.1f, 0.13f, 0.9f);

        GameObject fillAreaObject = CreateUiObject("Fill Area", sliderObject.transform);
        RectTransform fillAreaRect = fillAreaObject.GetComponent<RectTransform>();
        Undo.RecordObject(fillAreaRect, "Ajustar área de preenchimento");
        StretchToParent(
            fillAreaRect,
            new Vector2(3f, 3f),
            new Vector2(-3f, -3f));

        GameObject fillObject = CreateUiObject("Fill", fillAreaObject.transform);
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        Undo.RecordObject(fillRect, "Ajustar preenchimento da barra");
        StretchToParent(fillRect, Vector2.zero, Vector2.zero);
        Image fill = Undo.AddComponent<Image>(fillObject);
        Undo.RecordObject(fill, "Colorir preenchimento da barra");
        fill.color = Color.red;

        Slider slider = Undo.AddComponent<Slider>(sliderObject);
        Undo.RecordObject(slider, "Configurar Slider de vida");
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.wholeNumbers = false;
        slider.direction = Slider.Direction.LeftToRight;
        slider.interactable = false;
        slider.handleRect = null;
        slider.fillRect = fillRect;
        slider.targetGraphic = background;

        HealthBar healthBar = Undo.AddComponent<HealthBar>(sliderObject);
        Undo.RecordObject(healthBar, "Vincular HealthBar");
        healthBar.slider = slider;
        healthBar.health = health;

        EditorUtility.SetDirty(health);
        EditorUtility.SetDirty(canvasScaler);
        EditorUtility.SetDirty(slider);
        EditorUtility.SetDirty(healthBar);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Barra de vida criada e vinculada ao Health do Player.", sliderObject);
    }

    [MenuItem(DialogueMenuPath)]
    private static void CriarFalasDoLumen()
    {
        DialogueData dialogue = GetOrCreateLumenDialogue(true);
        if (dialogue != null)
        {
            Debug.Log("Asset de diálogo do Arcano Lumen criado ou atualizado.", dialogue);
        }
    }

    private static DialogueData GetOrCreateLumenDialogue(bool resetContent)
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Data"))
        {
            Debug.LogError("A pasta Assets/_Project/Data não existe.");
            return null;
        }

        UnityEngine.Object existingAsset = AssetDatabase.LoadMainAssetAtPath(DialogueAssetPath);
        if (existingAsset != null && !(existingAsset is DialogueData))
        {
            Debug.LogError("Já existe um asset com o nome Lumen_Intro que não é DialogueData.");
            return null;
        }

        DialogueData dialogue = existingAsset as DialogueData;
        if (dialogue != null && !resetContent)
        {
            return dialogue;
        }

        bool createAsset = dialogue == null;
        if (createAsset)
        {
            dialogue = ScriptableObject.CreateInstance<DialogueData>();
            dialogue.name = "Lumen_Intro";
        }
        else
        {
            Undo.RecordObject(dialogue, "Atualizar falas do Lumen");
        }

        dialogue.speakerName = "Arcano Lumen";
        dialogue.lines = new List<string>
        {
            "Bip! Você ainda brilha azul.",
            "O Imperador Rubro roubou o Núcleo Aurora.",
            "Leve o Pulso de Luz. Use quando ele baixar a guarda."
        };
        dialogue.unlocksLightPulse = true;

        if (createAsset)
        {
            AssetDatabase.CreateAsset(dialogue, DialogueAssetPath);
        }

        EditorUtility.SetDirty(dialogue);
        AssetDatabase.SaveAssets();
        return dialogue;
    }

    [MenuItem(DialogueBoxMenuPath)]
    private static void CriarCaixaDeDialogo()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de criar a caixa de diálogo.");
            return;
        }

        GameObject player = FindPlayer(scene);
        if (player == null)
        {
            Debug.LogError("Não foi encontrado um objeto com a tag Player na cena aberta.");
            return;
        }

        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        if (movement == null)
        {
            Debug.LogError("O Player precisa de PlayerMovement. Execute primeiro BipRPG > Aula 1 > Configurar Bip.", player);
            return;
        }

        TMP_FontAsset font = FindDialogueFontAsset();
        if (font == null)
        {
            Debug.LogError("Nenhuma fonte TMP encontrada. Importe os recursos em Window > TextMeshPro > Import TMP Essential Resources.");
            return;
        }

        Canvas canvas = FindOverlayCanvas(scene);
        Transform existingUITransform = canvas != null ? canvas.transform.Find(DialogueUIName) : null;
        if (existingUITransform != null && existingUITransform.GetComponent<DialogueUI>() == null)
        {
            Debug.LogError("Já existe um objeto DialogueUI no Canvas sem o componente DialogueUI.", existingUITransform.gameObject);
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Criar caixa de diálogo");

        if (canvas == null)
        {
            canvas = CreateDialogueCanvas();
        }

        Transform existingPanel = canvas.transform.Find(DialoguePanelName);
        if (existingPanel != null)
        {
            Undo.DestroyObjectImmediate(existingPanel.gameObject);
        }

        GameObject panelObject = CreateUiObject(DialoguePanelName, canvas.transform);
        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        Undo.RecordObject(panelRect, "Posicionar painel de diálogo");
        panelRect.anchorMin = new Vector2(0f, 0f);
        panelRect.anchorMax = new Vector2(1f, 0f);
        panelRect.pivot = new Vector2(0.5f, 0f);
        panelRect.anchoredPosition = new Vector2(0f, 28f);
        panelRect.sizeDelta = new Vector2(0f, 230f);

        Image panelImage = Undo.AddComponent<Image>(panelObject);
        panelImage.color = new Color(0.025f, 0.04f, 0.07f, 0.92f);
        panelImage.raycastTarget = false;

        GameObject nameObject = CreateUiObject("NameText", panelObject.transform);
        RectTransform nameRect = nameObject.GetComponent<RectTransform>();
        Undo.RecordObject(nameRect, "Posicionar nome do diálogo");
        nameRect.anchorMin = new Vector2(0f, 1f);
        nameRect.anchorMax = new Vector2(1f, 1f);
        nameRect.pivot = new Vector2(0.5f, 1f);
        nameRect.anchoredPosition = new Vector2(0f, -24f);
        nameRect.sizeDelta = new Vector2(-72f, 48f);
        TextMeshProUGUI nameText = Undo.AddComponent<TextMeshProUGUI>(nameObject);
        ConfigureDialogueText(nameText, font, 32f, FontStyles.Bold, "Nome");

        GameObject lineObject = CreateUiObject("LineText", panelObject.transform);
        RectTransform lineRect = lineObject.GetComponent<RectTransform>();
        Undo.RecordObject(lineRect, "Posicionar fala do diálogo");
        StretchToParent(lineRect, new Vector2(36f, 24f), new Vector2(-36f, -72f));
        TextMeshProUGUI lineText = Undo.AddComponent<TextMeshProUGUI>(lineObject);
        ConfigureDialogueText(lineText, font, 27f, FontStyles.Normal, "Fala");

        Transform dialogueUITransform = canvas.transform.Find(DialogueUIName);
        GameObject dialogueUIObject = dialogueUITransform != null
            ? dialogueUITransform.gameObject
            : CreateUiObject(DialogueUIName, canvas.transform);
        DialogueUI dialogueUI = dialogueUIObject.GetComponent<DialogueUI>();
        if (dialogueUI == null)
        {
            dialogueUI = Undo.AddComponent<DialogueUI>(dialogueUIObject);
        }

        Undo.RecordObject(dialogueUI, "Vincular caixa de diálogo");
        dialogueUI.dialoguePanel = panelObject;
        dialogueUI.nameText = nameText;
        dialogueUI.lineText = lineText;
        dialogueUI.playerMovement = movement;
        panelObject.SetActive(false);

        EditorUtility.SetDirty(nameText);
        EditorUtility.SetDirty(lineText);
        EditorUtility.SetDirty(dialogueUI);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Caixa de diálogo criada e vinculada ao PlayerMovement do Bip.", dialogueUIObject);
    }

    [MenuItem(ConfigureLumenMenuPath)]
    private static void ConfigurarLumen()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de configurar o Arcano Lumen.");
            return;
        }

        GameObject selected = FindLumenInScene(scene);
        if (selected == null)
        {
            Debug.LogError("Não foi encontrado o Arcano Lumen na cena aberta.");
            return;
        }

        if (!HasConfiguredDialogueUI(scene))
        {
            Debug.LogError("Crie primeiro a caixa de diálogo em BipRPG > Aula 2 > Criar Caixa de Diálogo.");
            return;
        }

        TMP_FontAsset font = FindDialogueFontAsset();
        if (font == null)
        {
            Debug.LogError("Nenhuma fonte TMP encontrada. Importe os recursos em Window > TextMeshPro > Import TMP Essential Resources.");
            return;
        }

        DialogueData dialogue = GetOrCreateLumenDialogue(false);
        if (dialogue == null)
        {
            return;
        }

        Canvas canvas = FindOverlayCanvas(scene);
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar Arcano Lumen");

        if (canvas == null)
        {
            canvas = CreateDialogueCanvas();
        }

        Transform existingPrompt = canvas.transform.Find(InteractPromptName);
        if (existingPrompt != null)
        {
            Undo.DestroyObjectImmediate(existingPrompt.gameObject);
        }

        GameObject promptObject = CreateUiObject(InteractPromptName, canvas.transform);
        RectTransform promptRect = promptObject.GetComponent<RectTransform>();
        Undo.RecordObject(promptRect, "Posicionar aviso do Lumen");
        promptRect.anchorMin = new Vector2(0.5f, 0f);
        promptRect.anchorMax = new Vector2(0.5f, 0f);
        promptRect.pivot = new Vector2(0.5f, 0f);
        promptRect.anchoredPosition = new Vector2(0f, 28f);
        promptRect.sizeDelta = new Vector2(600f, 52f);

        TextMeshProUGUI promptText = Undo.AddComponent<TextMeshProUGUI>(promptObject);
        ConfigureDialogueText(
            promptText,
            font,
            26f,
            FontStyles.Bold,
            InteractPromptMessage);
        promptText.alignment = TextAlignmentOptions.Center;
        promptObject.SetActive(false);

        SphereCollider trigger = FindLumenTrigger(selected);
        if (trigger == null)
        {
            trigger = Undo.AddComponent<SphereCollider>(selected);
        }

        Undo.RecordObject(trigger, "Configurar trigger do Lumen");
        trigger.radius = 2.5f;
        trigger.isTrigger = true;
        trigger.enabled = true;

        Interactable interactable = selected.GetComponent<Interactable>();
        if (interactable == null)
        {
            interactable = Undo.AddComponent<Interactable>(selected);
        }

        Undo.RecordObject(interactable, "Vincular interação do Lumen");
        interactable.promptText = promptText;
        interactable.dialogue = dialogue;

        GameObject player = FindPlayer(scene);
        Interactable playerInteractable = player != null
            ? player.GetComponent<Interactable>()
            : null;
        if (playerInteractable != null)
        {
            Undo.DestroyObjectImmediate(playerInteractable);
        }

        EditorUtility.SetDirty(promptText);
        EditorUtility.SetDirty(trigger);
        EditorUtility.SetDirty(interactable);
        if (player != null)
        {
            EditorUtility.SetDirty(player);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Arcano Lumen configurado com trigger, aviso TMP e diálogo.", selected);
    }

    [MenuItem(AddLumenMenuPath)]
    private static void AdicionarLumenAoLadoDaPraca()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de adicionar o Arcano Lumen.");
            return;
        }

        if (!TryGetVillageBounds(scene, out Transform village, out Bounds plazaBounds, out Bounds floorBounds))
        {
            Debug.LogError("Não foi encontrada a Praca_Central e o Chao_Vila no greybox da cena aberta.");
            return;
        }

        GameObject lumen = FindLumenInScene(scene);
        GameObject model = null;
        bool created = false;
        if (lumen == null)
        {
            if (!Aula1AddBip.UseGltfImporter(LumenModelPath, "Arcano_Lumen.glb"))
            {
                return;
            }

            AssetDatabase.ImportAsset(LumenModelPath, ImportAssetOptions.ForceSynchronousImport);
            model = AssetDatabase.LoadAssetAtPath<GameObject>(LumenModelPath);
            if (model == null)
            {
                Debug.LogError("O Arcano_Lumen.glb ainda não foi importado. Aguarde o glTFast terminar de importar o modelo.");
                return;
            }
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Adicionar Arcano Lumen à praça");

        if (lumen == null)
        {
            lumen = PrefabUtility.InstantiatePrefab(model, scene) as GameObject;
            if (lumen == null)
            {
                Debug.LogError("Não foi possível instanciar Arcano_Lumen.glb na cena.");
                Undo.CollapseUndoOperations(undoGroup);
                return;
            }

            Undo.RegisterCreatedObjectUndo(lumen, "Adicionar Arcano Lumen");
            created = true;
        }

        if (!TryGetRendererBounds(lumen, out Bounds lumenBounds))
        {
            Debug.LogError("Não foi possível obter os limites visíveis do Arcano Lumen.", lumen);
            if (created)
            {
                Undo.DestroyObjectImmediate(lumen);
            }

            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        float targetMinX = plazaBounds.max.x + 0.5f;
        float targetMaxX = floorBounds.max.x - 0.5f;
        if (targetMinX + lumenBounds.size.x > targetMaxX)
        {
            Debug.LogError("Não há espaço livre ao lado da praça para posicionar o Arcano Lumen.", lumen);
            if (created)
            {
                Undo.DestroyObjectImmediate(lumen);
            }

            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        Vector3 targetBoundsCenter = new Vector3(
            targetMinX + lumenBounds.extents.x,
            floorBounds.max.y + lumenBounds.extents.y,
            plazaBounds.center.z);
        Vector3 positionOffset = targetBoundsCenter - lumenBounds.center;

        Undo.RecordObject(lumen, "Nomear Arcano Lumen");
        Undo.RecordObject(lumen.transform, "Posicionar Arcano Lumen");
        lumen.name = LumenSceneName;
        Undo.SetTransformParent(lumen.transform, village, "Agrupar Arcano Lumen na vila");
        lumen.transform.position += positionOffset;

        Selection.activeGameObject = lumen;
        EditorUtility.SetDirty(lumen);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Arcano Lumen posicionado ao lado da Praca_Central e selecionado. Execute Configurar Lumen em seguida.", lumen);
    }

    [MenuItem(PrepareCombatMenuPath)]
    private static void PrepararCombate()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de preparar o combate.");
            return;
        }

        GameObject player = FindPlayer(scene);
        if (player == null)
        {
            Debug.LogError("Não foi encontrado um objeto com a tag Player na cena aberta.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Preparar combate do Bip");

        Animator animator = player.GetComponentInChildren<Animator>(true);
        if (animator == null)
        {
            animator = Undo.AddComponent<Animator>(player);
            Debug.LogWarning("O Bip não tinha Animator. Foi adicionado um Animator sem controller; configure um controller para reproduzir animações de ataque.", player);
        }

        if (!EnsureEnemyLayer(out int enemyLayer))
        {
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        GameObject lightPulsePrefab = GetOrCreateLightPulsePrefab();
        if (lightPulsePrefab == null)
        {
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        Transform hitPoint = GetOrCreateCombatPoint(
            player.transform,
            "HitPoint",
            new Vector3(0f, 1.2f, 1f));
        Transform firePoint = GetOrCreateCombatPoint(
            player.transform,
            "FirePoint",
            new Vector3(0.25f, 0.08f, 0.18f));

        PlayerCombat combat = animator.GetComponent<PlayerCombat>();
        if (combat == null)
        {
            combat = Undo.AddComponent<PlayerCombat>(animator.gameObject);
        }

        Undo.RecordObject(combat, "Vincular combate do Bip");
        combat.animator = animator;
        combat.hitPoint = hitPoint;
        combat.enemyLayers = 1 << enemyLayer;
        combat.meleeRadius = 0.8f;
        combat.meleeDamage = 20;
        combat.firePoint = firePoint;
        combat.lightPulsePrefab = lightPulsePrefab;
        combat.pulseCooldown = 0.5f;
        combat.pulseSpeed = 36f;

        EditorUtility.SetDirty(combat);
        EditorUtility.SetDirty(player);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Combate do Bip preparado com o disparo saindo da mão direita. Configure os inimigos na camada Enemy.", combat);
    }

    [MenuItem(RestorePlayerMovementMenuPath)]
    private static void RestaurarMovimentoDoBip()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de restaurar o movimento do Bip.");
            return;
        }

        GameObject player = FindPlayer(scene);
        if (player == null)
        {
            Debug.LogError("Não foi encontrado um objeto com a tag Player na cena aberta.");
            return;
        }

        Animator animator = player.GetComponentInChildren<Animator>(true);
        if (animator == null)
        {
            Debug.LogError("O Bip precisa de um Animator para configurar a animação de movimento.", player);
            return;
        }

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CombatControllerPath);
        if (controller == null)
        {
            Debug.LogError("O Animator Controller de combate do Bip não foi encontrado.", player);
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Restaurar movimento do Bip");

        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        if (movement == null)
        {
            movement = Undo.AddComponent<PlayerMovement>(player);
        }

        Undo.RecordObject(movement, "Restaurar configurações de movimento do Bip");
        movement.speed = 5f;
        movement.dashDuration = 0.27f;
        movement.enabled = true;
        movement.animator = animator;
        if (movement.cam == null)
        {
            movement.cam = Camera.main;
        }

        if (!ConfigureMovementAnimator(controller))
        {
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        Undo.RecordObject(animator, "Vincular Animator Controller de movimento do Bip");
        animator.runtimeAnimatorController = controller;
        EditorUtility.SetDirty(movement);
        EditorUtility.SetDirty(animator);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Movimento do Bip restaurado: velocidade 5 e estado de corrida configurado.", player);
    }

    [MenuItem(CreateDummyMenuPath)]
    private static void CriarDummy()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de criar o Dummy.");
            return;
        }

        if (!TryGetVillageBounds(scene, out Transform village, out Bounds plazaBounds, out Bounds floorBounds))
        {
            Debug.LogError("Não foi encontrada a Praca_Central e o Chao_Vila no greybox da cena aberta.");
            return;
        }

        if (!EnsureEnemyLayer(out int enemyLayer))
        {
            return;
        }

        GameObject player = FindPlayer(scene);
        if (player == null)
        {
            Debug.LogError("Não foi encontrado um objeto com a tag Player na cena aberta.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Criar Dummy de treino");

        Animator animator = player.GetComponentInChildren<Animator>(true);
        if (animator == null)
        {
            animator = Undo.AddComponent<Animator>(player);
        }

        Transform hitPoint = GetOrCreateCombatPoint(
            player.transform,
            "HitPoint",
            new Vector3(0f, 1.2f, 1f));
        Transform firePoint = GetOrCreateCombatPoint(
            player.transform,
            "FirePoint",
            new Vector3(0.25f, 0.08f, 0.18f));
        if (!ConfigureAttackAnimator(animator, hitPoint, firePoint))
        {
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        Transform existingDummy = village.Find(DummyName);
        GameObject dummy;
        if (existingDummy != null)
        {
            dummy = existingDummy.gameObject;
            Undo.RecordObject(dummy, "Reativar Dummy de treino");
            dummy.SetActive(true);
        }
        else
        {
            dummy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Undo.RegisterCreatedObjectUndo(dummy, "Criar Dummy de treino");
            Undo.SetTransformParent(dummy.transform, village, "Organizar Dummy na Vila");
        }

        Undo.RecordObject(dummy, "Configurar Dummy de treino");
        Undo.RecordObject(dummy.transform, "Posicionar Dummy na Vila");
        dummy.name = DummyName;
        ConfigureStaticDummy(dummy, enemyLayer);
        Vector3 dummyPosition = player.transform.position + player.transform.forward * 2f;
        dummy.transform.position = new Vector3(
            Mathf.Clamp(dummyPosition.x, floorBounds.min.x + 0.5f, floorBounds.max.x - 0.5f),
            Mathf.Max(plazaBounds.max.y, floorBounds.max.y) + 1f,
            Mathf.Clamp(dummyPosition.z, floorBounds.min.z + 0.5f, floorBounds.max.z - 0.5f));

        Health health = dummy.GetComponent<Health>();
        if (health == null)
        {
            health = Undo.AddComponent<Health>(dummy);
        }

        Undo.RecordObject(health, "Configurar vida do Dummy");
        health.maxHealth = 60;
        health.invulnerable = false;

        TrainingDummy trainingDummy = dummy.GetComponent<TrainingDummy>();
        if (trainingDummy == null)
        {
            Undo.AddComponent<TrainingDummy>(dummy);
        }

        CreateDummyHealthBar(dummy, health);

        EditorUtility.SetDirty(dummy);
        EditorUtility.SetDirty(health);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = dummy;
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Dummy criado na Vila com 60 de vida e barra vinculada. Animator do Bip configurado com trigger Attack.", dummy);
    }

    private static void ConfigureStaticDummy(GameObject dummy, int enemyLayer)
    {
        foreach (Transform item in dummy.GetComponentsInChildren<Transform>(true))
        {
            Undo.RecordObject(item.gameObject, "Manter Dummy estático e fora da equipe Player");
            item.gameObject.tag = "Untagged";
            item.gameObject.layer = enemyLayer;
            EditorUtility.SetDirty(item.gameObject);
        }

        RemoveDummyComponents<PlayerMovement>(dummy);
        RemoveDummyComponents<PlayerCombat>(dummy);
        RemoveDummyComponents<Animator>(dummy);
        RemoveDummyComponents<CharacterController>(dummy);
        RemoveDummyComponents<Rigidbody>(dummy);
    }

    private static void RemoveDummyComponents<T>(GameObject dummy)
        where T : Component
    {
        foreach (T component in dummy.GetComponentsInChildren<T>(true))
        {
            Undo.DestroyObjectImmediate(component);
        }
    }

    private static void CreateDummyHealthBar(GameObject dummy, Health health)
    {
        CreateWorldSpaceHealthBar(
            dummy,
            health,
            DummyHealthBarCanvasName,
            new Vector2(0.9f, 0.12f),
            dummy.transform.TransformPoint(Vector3.up * 1.25f));
    }

    internal static void CreateWorldSpaceHealthBar(
        GameObject target,
        Health health,
        string canvasName,
        Vector2 size,
        Vector3 worldPosition)
    {
        Transform existingCanvas = target.transform.Find(canvasName);
        if (existingCanvas != null)
        {
            Undo.DestroyObjectImmediate(existingCanvas.gameObject);
        }

        GameObject canvasObject = new GameObject(
            canvasName,
            typeof(RectTransform),
            typeof(Canvas));
        Undo.RegisterCreatedObjectUndo(canvasObject, "Criar barra de vida de " + target.name);
        Undo.SetTransformParent(canvasObject.transform, target.transform, "Anexar barra de vida a " + target.name);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        Undo.RecordObject(canvas, "Configurar Canvas da vida de " + target.name);
        canvas.renderMode = RenderMode.WorldSpace;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        Undo.RecordObject(canvasRect, "Posicionar barra de vida de " + target.name);
        canvasRect.sizeDelta = size;
        canvasRect.position = worldPosition;
        canvasRect.localRotation = Quaternion.identity;
        canvasRect.localScale = Vector3.one;

        GameObject sliderObject = CreateUiObject(SliderName, canvasObject.transform);
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        Undo.RecordObject(sliderRect, "Dimensionar barra de vida de " + target.name);
        StretchToParent(sliderRect, Vector2.zero, Vector2.zero);

        GameObject backgroundObject = CreateUiObject("Background", sliderObject.transform);
        RectTransform backgroundRect = backgroundObject.GetComponent<RectTransform>();
        Undo.RecordObject(backgroundRect, "Ajustar fundo da vida de " + target.name);
        StretchToParent(backgroundRect, Vector2.zero, Vector2.zero);
        Image background = Undo.AddComponent<Image>(backgroundObject);
        Undo.RecordObject(background, "Colorir fundo da vida de " + target.name);
        background.color = new Color(0.06f, 0.1f, 0.13f, 0.9f);

        GameObject fillAreaObject = CreateUiObject("Fill Area", sliderObject.transform);
        RectTransform fillAreaRect = fillAreaObject.GetComponent<RectTransform>();
        Undo.RecordObject(fillAreaRect, "Ajustar área de preenchimento de " + target.name);
        StretchToParent(fillAreaRect, new Vector2(0.015f, 0.012f), new Vector2(-0.015f, -0.012f));

        GameObject fillObject = CreateUiObject("Fill", fillAreaObject.transform);
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        Undo.RecordObject(fillRect, "Ajustar preenchimento da vida de " + target.name);
        StretchToParent(fillRect, Vector2.zero, Vector2.zero);
        Image fill = Undo.AddComponent<Image>(fillObject);
        Undo.RecordObject(fill, "Colorir vida de " + target.name);
        fill.color = Color.red;

        Slider slider = Undo.AddComponent<Slider>(sliderObject);
        Undo.RecordObject(slider, "Configurar Slider de vida de " + target.name);
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.wholeNumbers = false;
        slider.direction = Slider.Direction.LeftToRight;
        slider.interactable = false;
        slider.handleRect = null;
        slider.fillRect = fillRect;
        slider.targetGraphic = background;

        HealthBar healthBar = Undo.AddComponent<HealthBar>(sliderObject);
        Undo.RecordObject(healthBar, "Vincular vida de " + target.name);
        healthBar.slider = slider;
        healthBar.health = health;
        

        EditorUtility.SetDirty(canvas);
        EditorUtility.SetDirty(slider);
        EditorUtility.SetDirty(healthBar);
    }

    private static bool ConfigureAttackAnimator(Animator animator, Transform hitPoint, Transform firePoint)
    {
        if (!hitPoint.IsChildOf(animator.transform) || !firePoint.IsChildOf(animator.transform))
        {
            Debug.LogError("HitPoint e FirePoint precisam ser filhos do objeto que contém o Animator.", animator);
            return false;
        }

        if (!AssetDatabase.IsValidFolder(AnimationFolderPath))
        {
            AssetDatabase.CreateFolder("Assets/_Project", "Animations");
        }

        AnimationClip attackClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AttackClipPath);
        if (attackClip == null)
        {
            attackClip = new AnimationClip { name = "Bip_Attack", frameRate = 30f };
            AssetDatabase.CreateAsset(attackClip, AttackClipPath);
        }

        Undo.RecordObject(attackClip, "Criar clipe de ataque do Bip");
        attackClip.frameRate = 30f;
        AnimationUtility.SetEditorCurve(
            attackClip,
            EditorCurveBinding.FloatCurve(
                AnimationUtility.CalculateTransformPath(hitPoint, animator.transform),
                typeof(Transform),
                "m_LocalPosition.z"),
            CreateThrustCurve(hitPoint.localPosition.z, 0.35f));
        AnimationUtility.SetEditorCurve(
            attackClip,
            EditorCurveBinding.FloatCurve(
                AnimationUtility.CalculateTransformPath(firePoint, animator.transform),
                typeof(Transform),
                "m_LocalPosition.z"),
            CreateThrustCurve(firePoint.localPosition.z, 0.18f));
        AnimationUtility.SetEditorCurve(
            attackClip,
            EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalScale.x"),
            CreateScaleCurve(animator.transform.localScale.x, 1.04f));
        AnimationUtility.SetEditorCurve(
            attackClip,
            EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalScale.y"),
            CreateScaleCurve(animator.transform.localScale.y, 0.96f));
        AnimationUtility.SetEditorCurve(
            attackClip,
            EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalScale.z"),
            CreateScaleCurve(animator.transform.localScale.z, 1.08f));
        AnimationClipSettings clipSettings = AnimationUtility.GetAnimationClipSettings(attackClip);
        clipSettings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(attackClip, clipSettings);
        EditorUtility.SetDirty(attackClip);

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CombatControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(CombatControllerPath);
        }

        if (controller == null || controller.layers.Length == 0)
        {
            Debug.LogError("Não foi possível criar o Animator Controller de combate do Bip.");
            return false;
        }

        Undo.RecordObject(controller, "Configurar Animator Controller do Bip");
        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        Undo.RecordObject(stateMachine, "Configurar estados de combate do Bip");

        AnimatorState idleState = stateMachine.defaultState;
        if (idleState == null)
        {
            idleState = stateMachine.AddState("Idle");
            stateMachine.defaultState = idleState;
        }

        if (!ConfigureMovementAnimator(controller))
        {
            return false;
        }

        AnimatorState attackState = null;
        foreach (ChildAnimatorState childState in stateMachine.states)
        {
            if (childState.state.name == "Attack")
            {
                attackState = childState.state;
                break;
            }
        }

        if (attackState == null)
        {
            attackState = stateMachine.AddState("Attack");
        }

        attackState.motion = attackClip;
        AnimatorControllerParameter attackParameter = null;
        foreach (AnimatorControllerParameter parameter in controller.parameters)
        {
            if (parameter.name == AttackParameterName)
            {
                attackParameter = parameter;
                break;
            }
        }

        if (attackParameter != null && attackParameter.type != AnimatorControllerParameterType.Trigger)
        {
            Debug.LogError("O parâmetro Attack do Animator Controller precisa ser do tipo Trigger.", controller);
            return false;
        }

        if (attackParameter == null)
        {
            controller.AddParameter(AttackParameterName, AnimatorControllerParameterType.Trigger);
        }

        AnimatorStateTransition attackTransition = null;
        foreach (AnimatorStateTransition transition in stateMachine.anyStateTransitions)
        {
            if (transition.destinationState == attackState)
            {
                attackTransition = transition;
                break;
            }
        }

        if (attackTransition == null)
        {
            attackTransition = stateMachine.AddAnyStateTransition(attackState);
        }

        attackTransition.hasExitTime = false;
        attackTransition.duration = 0.05f;
        bool hasAttackCondition = false;
        foreach (AnimatorCondition condition in attackTransition.conditions)
        {
            if (condition.parameter == AttackParameterName && condition.mode == AnimatorConditionMode.If)
            {
                hasAttackCondition = true;
                break;
            }
        }

        if (!hasAttackCondition)
        {
            attackTransition.AddCondition(AnimatorConditionMode.If, 0f, AttackParameterName);
        }

        AnimatorStateTransition returnTransition = null;
        foreach (AnimatorStateTransition transition in attackState.transitions)
        {
            if (transition.destinationState == idleState)
            {
                returnTransition = transition;
                break;
            }
        }

        if (returnTransition == null)
        {
            returnTransition = attackState.AddTransition(idleState);
        }

        returnTransition.hasExitTime = true;
        returnTransition.exitTime = 1f;
        returnTransition.duration = 0.05f;

        Undo.RecordObject(animator, "Vincular Animator Controller de combate");
        animator.runtimeAnimatorController = controller;
        EditorUtility.SetDirty(animator);
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(stateMachine);
        AssetDatabase.SaveAssets();
        return true;
    }

    private static bool ConfigureMovementAnimator(AnimatorController controller)
    {
        if (controller == null || controller.layers.Length == 0)
        {
            Debug.LogError("Não foi possível configurar o Animator Controller de movimento do Bip.", controller);
            return false;
        }

        AnimationClip runningClip = FindRunningClip();
        if (runningClip == null)
        {
            Debug.LogError("Não foi encontrado um clipe de corrida na animação FBX do Bip.", controller);
            return false;
        }

        Undo.RecordObject(controller, "Configurar movimento no Animator Controller do Bip");
        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        Undo.RecordObject(stateMachine, "Configurar estados de movimento do Bip");

        AnimatorState idleState = stateMachine.defaultState;
        if (idleState == null)
        {
            idleState = stateMachine.AddState("Idle");
            stateMachine.defaultState = idleState;
        }

        AnimatorState runState = null;
        foreach (ChildAnimatorState childState in stateMachine.states)
        {
            if (childState.state.name == "Run")
            {
                runState = childState.state;
                break;
            }
        }

        if (runState == null)
        {
            runState = stateMachine.AddState("Run");
        }

        Undo.RecordObject(idleState, "Configurar estado parado do Bip");
        Undo.RecordObject(runState, "Configurar estado de corrida do Bip");
        runState.motion = runningClip;

        AnimatorControllerParameter speedParameter = null;
        foreach (AnimatorControllerParameter parameter in controller.parameters)
        {
            if (parameter.name == MovementParameterName)
            {
                speedParameter = parameter;
                break;
            }
        }

        if (speedParameter != null && speedParameter.type != AnimatorControllerParameterType.Float)
        {
            Debug.LogError("O parâmetro Speed do Animator Controller precisa ser do tipo Float.", controller);
            return false;
        }

        if (speedParameter == null)
        {
            controller.AddParameter(MovementParameterName, AnimatorControllerParameterType.Float);
        }

        ConfigureMovementTransition(idleState, runState, AnimatorConditionMode.Greater);
        ConfigureMovementTransition(runState, idleState, AnimatorConditionMode.Less);
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(stateMachine);
        EditorUtility.SetDirty(idleState);
        EditorUtility.SetDirty(runState);
        return true;
    }

    private static AnimationClip FindRunningClip()
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(RunningClipAssetPath);
        AnimationClip fallbackClip = null;
        foreach (UnityEngine.Object asset in assets)
        {
            AnimationClip clip = asset as AnimationClip;
            if (clip == null ||
                clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (clip.name.IndexOf("running", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return clip;
            }

            if (fallbackClip == null)
            {
                fallbackClip = clip;
            }
        }

        return fallbackClip;
    }

    private static void ConfigureMovementTransition(
        AnimatorState source,
        AnimatorState destination,
        AnimatorConditionMode conditionMode)
    {
        AnimatorStateTransition transition = null;
        foreach (AnimatorStateTransition existingTransition in source.transitions)
        {
            if (existingTransition.destinationState == destination)
            {
                transition = existingTransition;
                break;
            }
        }

        if (transition == null)
        {
            transition = source.AddTransition(destination);
        }

        Undo.RecordObject(transition, "Configurar transição de movimento do Bip");
        transition.hasExitTime = false;
        transition.duration = 0.1f;
        for (int i = transition.conditions.Length - 1; i >= 0; i--)
        {
            transition.RemoveCondition(transition.conditions[i]);
        }

        transition.AddCondition(conditionMode, 0.1f, MovementParameterName);
        EditorUtility.SetDirty(transition);
    }

    private static AnimationCurve CreateThrustCurve(float startPosition, float distance)
    {
        return new AnimationCurve(
            new Keyframe(0f, startPosition),
            new Keyframe(0.18f, startPosition),
            new Keyframe(0.28f, startPosition + distance),
            new Keyframe(0.4f, startPosition + distance),
            new Keyframe(0.7f, startPosition));
    }

    private static AnimationCurve CreateScaleCurve(float baseScale, float multiplier)
    {
        return new AnimationCurve(
            new Keyframe(0f, baseScale),
            new Keyframe(0.18f, baseScale),
            new Keyframe(0.28f, baseScale * multiplier),
            new Keyframe(0.4f, baseScale * multiplier),
            new Keyframe(0.7f, baseScale));
    }

    private static bool EnsureEnemyLayer(out int enemyLayer)
    {
        enemyLayer = -1;
        UnityEngine.Object[] tagManagers = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (tagManagers.Length == 0)
        {
            Debug.LogError("Não foi possível carregar ProjectSettings/TagManager.asset.");
            return false;
        }

        UnityEngine.Object tagManagerAsset = tagManagers[0];
        SerializedObject tagManager = new SerializedObject(tagManagerAsset);
        SerializedProperty layers = tagManager.FindProperty("layers");
        if (layers == null)
        {
            Debug.LogError("O TagManager não contém a lista de camadas esperada.");
            return false;
        }

        int availableLayer = -1;
        for (int i = 8; i < layers.arraySize; i++)
        {
            string layerName = layers.GetArrayElementAtIndex(i).stringValue;
            if (layerName == "Enemy")
            {
                enemyLayer = i;
                return true;
            }

            if (availableLayer < 0 && string.IsNullOrEmpty(layerName))
            {
                availableLayer = i;
            }
        }

        if (availableLayer < 0)
        {
            Debug.LogError("Não há uma camada de usuário disponível para criar a camada Enemy.");
            return false;
        }

        Undo.RecordObject(tagManagerAsset, "Criar camada Enemy");
        layers.GetArrayElementAtIndex(availableLayer).stringValue = "Enemy";
        tagManager.ApplyModifiedProperties();
        EditorUtility.SetDirty(tagManagerAsset);
        AssetDatabase.SaveAssetIfDirty(tagManagerAsset);
        enemyLayer = availableLayer;
        return true;
    }

    private static Transform GetOrCreateCombatPoint(Transform parent, string pointName, Vector3 localPosition)
    {
        Transform point = parent.Find(pointName);
        if (point == null)
        {
            GameObject pointObject = new GameObject(pointName);
            Undo.RegisterCreatedObjectUndo(pointObject, "Criar " + pointName);
            Undo.SetTransformParent(pointObject.transform, parent, "Organizar " + pointName);
            point = pointObject.transform;
        }
        else
        {
            Undo.RecordObject(point, "Posicionar " + pointName);
        }

        point.localPosition = localPosition;
        point.localRotation = Quaternion.identity;
        point.localScale = Vector3.one;
        EditorUtility.SetDirty(point);
        return point;
    }

    private static GameObject GetOrCreateLightPulsePrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LightPulsePrefabPath);
        if (prefab != null)
        {
            SphereCollider existingCollider = prefab.GetComponent<SphereCollider>();
            if (prefab.GetComponent<Rigidbody>() == null ||
                prefab.GetComponent<LightPulse>() == null ||
                existingCollider == null ||
                !existingCollider.isTrigger)
            {
                Debug.LogError("O prefab LightPulse existente precisa ter LightPulse, Rigidbody e SphereCollider trigger.", prefab);
                return null;
            }

            return prefab;
        }

        Material material = GetOrCreateLightPulseMaterial();
        if (material == null)
        {
            return null;
        }

        GameObject pulse = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        try
        {
            pulse.name = "LightPulse";
            pulse.transform.localScale = Vector3.one * 0.4f;
            pulse.GetComponent<SphereCollider>().isTrigger = true;
            pulse.GetComponent<MeshRenderer>().sharedMaterial = material;

            Rigidbody body = pulse.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            pulse.AddComponent<LightPulse>();

            prefab = PrefabUtility.SaveAsPrefabAsset(pulse, LightPulsePrefabPath);
            if (prefab == null)
            {
                Debug.LogError("Não foi possível salvar o prefab LightPulse.", pulse);
            }

            return prefab;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(pulse);
        }
    }

    private static Material GetOrCreateLightPulseMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        if (shader == null)
        {
            Debug.LogError("Não foi encontrado um shader compatível para o material do LightPulse.");
            return null;
        }

        Material material = AssetDatabase.LoadAssetAtPath<Material>(LightPulseMaterialPath);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, LightPulseMaterialPath);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
        }

        Color cyan = Color.cyan;
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", cyan);
        }

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", cyan);
        }

        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", cyan * 3f);
        }
        else
        {
            Debug.LogError("O shader do material do LightPulse não suporta emissão.", material);
            return null;
        }

        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }

    private static SphereCollider FindLumenTrigger(GameObject target)
    {
        foreach (SphereCollider collider in target.GetComponents<SphereCollider>())
        {
            if (collider.isTrigger && Mathf.Approximately(collider.radius, 2.5f))
            {
                return collider;
            }
        }

        return null;
    }

    private static GameObject FindLumenInScene(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
            {
                if (candidate.name == LumenSceneName || candidate.name == "Arcano_Lumen")
                {
                    GameObject prefabRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(candidate.gameObject);
                    return prefabRoot != null ? prefabRoot : candidate.gameObject;
                }
            }
        }

        return null;
    }

    private static bool TryGetVillageBounds(
        Scene scene,
        out Transform village,
        out Bounds plazaBounds,
        out Bounds floorBounds)
    {
        village = null;
        plazaBounds = default;
        floorBounds = default;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name != GreyboxRootName)
            {
                continue;
            }

            village = root.transform.Find("Zona1_Vila");
            Transform plaza = village != null ? village.Find("Praca_Central") : null;
            Transform floor = village != null ? village.Find("Chao_Vila") : null;
            Renderer plazaRenderer = plaza != null ? plaza.GetComponent<Renderer>() : null;
            Renderer floorRenderer = floor != null ? floor.GetComponent<Renderer>() : null;
            if (plazaRenderer == null || floorRenderer == null)
            {
                village = null;
                return false;
            }

            plazaBounds = plazaRenderer.bounds;
            floorBounds = floorRenderer.bounds;
            return true;
        }

        return false;
    }

    private static bool TryGetRendererBounds(GameObject target, out Bounds bounds)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        bool hasBounds = false;
        bounds = default;
        foreach (Renderer renderer in renderers)
        {
            if (renderer.bounds.size.sqrMagnitude <= 0.0001f)
            {
                continue;
            }

            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return hasBounds;
    }

    private static GameObject FindPlayer(Scene scene)
    {
        GameObject fallback = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
            {
                if (candidate.GetComponentInParent<TrainingDummy>() != null ||
                    candidate.gameObject.tag != "Player")
                {
                    continue;
                }

                if (candidate.name == "Bip")
                {
                    return candidate.gameObject;
                }

                if (fallback == null)
                {
                    fallback = candidate.gameObject;
                }
            }
        }

        return fallback;
    }

    private static bool HasConfiguredDialogueUI(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (DialogueUI dialogueUI in root.GetComponentsInChildren<DialogueUI>(true))
            {
                if (dialogueUI.dialoguePanel != null &&
                    dialogueUI.nameText != null &&
                    dialogueUI.lineText != null &&
                    dialogueUI.playerMovement != null)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static Canvas FindOverlayCanvas(Scene scene)
    {
        GameObject healthCanvasObject = FindGeneratedCanvas(scene);
        Canvas healthCanvas = healthCanvasObject != null
            ? healthCanvasObject.GetComponent<Canvas>()
            : null;
        if (healthCanvas != null && healthCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            return healthCanvas;
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
            {
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    return canvas;
                }
            }
        }

        return null;
    }

    private static Canvas CreateDialogueCanvas()
    {
        GameObject canvasObject = new GameObject(
            DialogueCanvasName,
            typeof(RectTransform),
            typeof(Canvas));
        Undo.RegisterCreatedObjectUndo(canvasObject, "Criar Canvas do diálogo");

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = Undo.AddComponent<CanvasScaler>(canvasObject);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        Undo.AddComponent<GraphicRaycaster>(canvasObject);
        return canvas;
    }

    private static TMP_FontAsset FindDialogueFontAsset()
    {
        TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;
        if (defaultFont != null)
        {
            return defaultFont;
        }

        string[] fontGuids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        foreach (string fontGuid in fontGuids)
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                AssetDatabase.GUIDToAssetPath(fontGuid));
            if (font != null)
            {
                return font;
            }
        }

        return null;
    }

    private static void ConfigureDialogueText(
        TextMeshProUGUI text,
        TMP_FontAsset font,
        float fontSize,
        FontStyles style,
        string initialText)
    {
        text.font = font;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.raycastTarget = false;
        text.text = initialText;
    }

    private static GameObject FindGeneratedCanvas(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == CanvasName)
            {
                return root;
            }
        }

        return null;
    }

    private static GameObject CreateUiObject(string objectName, Transform parent)
    {
        GameObject created = new GameObject(objectName, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(created, "Criar " + objectName);
        Undo.SetTransformParent(created.transform, parent, "Organizar " + objectName);
        return created;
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
