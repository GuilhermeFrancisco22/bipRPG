using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Aula4AddBoss
{
    private const string ModelPath = "Assets/_Project/Art/Characters/Imperador_Rubro.glb";
    private const string ArenaName = "Arena_Forja_30m";
    private const string BossName = "Imperador Rubro";
    private const string AnimatorFolder = "Assets/_Project/Art/Animations";

    [MenuItem("BipRPG/Aula 4/Adicionar Imperador Rubro na Arena")]
    private static void AddBossToArena()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de adicionar o Imperador Rubro.");
            return;
        }

        Transform existingBoss = FindInScene(scene, BossName);
        if (existingBoss != null)
        {
            Transform existingArena = FindInScene(scene, ArenaName);
            BossController existingController = existingBoss.GetComponent<BossController>();
            if (existingArena == null ||
                !TryGetBounds(existingArena.gameObject, out Bounds existingArenaBounds))
            {
                Debug.LogError("Não foi encontrada a Arena_Forja_30m com Renderer na cena aberta.");
                return;
            }

            if (existingController == null)
            {
                Debug.LogError("Imperador Rubro está na cena sem BossController. Monte o boss antes de reparar o gatilho.", existingBoss);
                return;
            }

            if (!Aula4Setup.AtualizarHitbox(existingBoss.gameObject))
            {
                return;
            }

            ConfigureArena(existingController, existingArenaBounds);
            if (!AddWakeTrigger(existingBoss, existingController))
            {
                return;
            }

            ConfigureBossHealthBarIfPlayerReady(scene, existingController);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Imperador Rubro já estava na cena; o gatilho de entrada foi criado ou reativado.", existingBoss);
            return;
        }

        Transform arena = FindInScene(scene, ArenaName);
        if (arena == null || !TryGetBounds(arena.gameObject, out Bounds arenaBounds))
        {
            Debug.LogError("Não foi encontrada a Arena_Forja_30m com Renderer na cena aberta.");
            return;
        }

        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer < 0)
        {
            Debug.LogError("A camada Enemy não existe. Configure-a antes de adicionar o boss.");
            return;
        }

        if (!Aula1AddBip.UseGltfImporter(ModelPath, "Imperador_Rubro.glb"))
        {
            return;
        }

        AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceSynchronousImport);
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null)
        {
            Debug.LogError("Imperador_Rubro.glb não foi importado. Aguarde o glTFast e tente novamente.");
            return;
        }

        if (!EnsureAssetFolder(AnimatorFolder))
        {
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Adicionar Imperador Rubro à arena");

        GameObject boss = PrefabUtility.InstantiatePrefab(model, scene) as GameObject;
        if (boss == null)
        {
            Debug.LogError("Não foi possível instanciar Imperador_Rubro.glb na cena.");
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        Undo.RegisterCreatedObjectUndo(boss, "Adicionar Imperador Rubro");
        boss.name = BossName;
        Aula1AddBip.SetLayerRecursively(boss.transform, enemyLayer);

        if (!TryGetBounds(boss, out Bounds modelBounds))
        {
            Debug.LogError("O modelo do Imperador Rubro não contém Renderer com limites válidos.");
            Undo.DestroyObjectImmediate(boss);
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        Undo.RecordObject(boss.transform, "Posicionar Imperador Rubro");
        Vector3 floorCenter = new Vector3(arenaBounds.center.x, arenaBounds.max.y, arenaBounds.center.z);
        Vector3 modelBottomCenter = new Vector3(modelBounds.center.x, modelBounds.min.y, modelBounds.center.z);
        boss.transform.position += floorCenter - modelBottomCenter;

        if (boss.GetComponentInChildren<Animator>(true) == null)
        {
            Undo.AddComponent<Animator>(boss);
        }

        if (!Aula4Setup.MontarBoss(boss))
        {
            Undo.DestroyObjectImmediate(boss);
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        BossController controller = boss.GetComponent<BossController>();
        if (controller == null)
        {
            Debug.LogError("A montagem do BossController falhou; consulte o Console do Unity.");
            Undo.DestroyObjectImmediate(boss);
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        PositionSummonPoints(controller, boss.transform.position);
        ConfigureArena(controller, arenaBounds);
        if (!AddWakeTrigger(boss.transform, controller))
        {
            Undo.DestroyObjectImmediate(boss);
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        ConfigureBossHealthBarIfPlayerReady(scene, controller);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Selection.activeGameObject = boss;
        Debug.Log("Imperador Rubro adicionado ao centro da Arena da Forja. Os clips de animação ainda precisam ser atribuídos.", boss);
    }

    private static void ConfigureBossHealthBarIfPlayerReady(Scene scene, BossController boss)
    {
        if (Aula4BossHealthBarSetup.HasPlayerHealth(scene))
        {
            Aula4BossHealthBarSetup.Configurar(scene, boss);
            return;
        }

        Debug.Log(
            "Boss montado sem barra de vida: adicione o Bip e configure a vida antes de executar " +
            "BipRPG > Aula 4 > Configurar Barra de Vida do Boss.",
            boss);
    }

    private static Transform FindInScene(Scene scene, string targetName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                if (item.name == targetName) return item;
            }
        }

        return null;
    }

    private static bool TryGetBounds(GameObject target, out Bounds bounds)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        bool hasBounds = false;
        bounds = default;

        foreach (Renderer renderer in renderers)
        {
            if (renderer.bounds.size.sqrMagnitude <= 0.0001f) continue;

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

    private static void PositionSummonPoints(BossController controller, Vector3 center)
    {
        if (controller.summonPoints == null) return;

        for (int i = 0; i < controller.summonPoints.Length; i++)
        {
            Transform point = controller.summonPoints[i];
            if (point == null) continue;

            Undo.RecordObject(point, "Posicionar ponto de invocação");
            point.position = center + new Vector3(i == 0 ? -8f : 8f, 0f, 8f);
        }
    }

    private static bool AddWakeTrigger(Transform bossTransform, BossController controller)
    {
        Transform existingTrigger = bossTransform.Find("WakeTrigger");
        GameObject triggerObject;
        if (existingTrigger == null)
        {
            triggerObject = new GameObject("WakeTrigger");
            Undo.RegisterCreatedObjectUndo(triggerObject, "Criar gatilho de despertar");
            Undo.SetTransformParent(triggerObject.transform, bossTransform, "Anexar gatilho ao boss");
        }
        else
        {
            triggerObject = existingTrigger.gameObject;
            Undo.RecordObject(triggerObject, "Reativar gatilho de despertar");
            Undo.RecordObject(triggerObject.transform, "Posicionar gatilho de despertar");
        }

        Undo.RecordObject(triggerObject.transform, "Posicionar gatilho de despertar");
        triggerObject.transform.localPosition = Vector3.zero;
        Undo.RecordObject(triggerObject, "Definir camada do gatilho de despertar");
        triggerObject.layer = bossTransform.gameObject.layer;

        SphereCollider trigger = triggerObject.GetComponent<SphereCollider>();
        if (trigger == null)
        {
            trigger = Undo.AddComponent<SphereCollider>(triggerObject);
        }

        if (trigger == null)
        {
            Debug.LogError("Não foi possível adicionar SphereCollider ao WakeTrigger.", triggerObject);
            return false;
        }

        Undo.RecordObject(trigger, "Configurar colisor de despertar");
        trigger.isTrigger = true;
        trigger.center = Vector3.up;
        trigger.radius = Mathf.Clamp(controller.wakeRadius, 1f, 8f);
        trigger.enabled = true;

        Rigidbody body = triggerObject.GetComponent<Rigidbody>();
        if (body == null)
        {
            body = Undo.AddComponent<Rigidbody>(triggerObject);
        }

        if (body == null)
        {
            Debug.LogError("Não foi possível adicionar Rigidbody ao WakeTrigger.", triggerObject);
            return false;
        }

        Undo.RecordObject(body, "Configurar corpo do gatilho de despertar");
        body.isKinematic = true;
        body.useGravity = false;

        BossWakeTrigger wakeTrigger = triggerObject.GetComponent<BossWakeTrigger>();
        if (wakeTrigger == null)
        {
            wakeTrigger = Undo.AddComponent<BossWakeTrigger>(triggerObject);
        }

        if (wakeTrigger == null)
        {
            Debug.LogError("Não foi possível adicionar BossWakeTrigger ao WakeTrigger.", triggerObject);
            return false;
        }

        Undo.RecordObject(wakeTrigger, "Configurar gatilho de despertar");
        wakeTrigger.boss = controller;
        wakeTrigger.enabled = true;
        return true;
    }

    private static void ConfigureArena(BossController controller, Bounds arenaBounds)
    {
        Undo.RecordObject(controller, "Limitar boss à Arena da Forja");
        controller.arenaCenter = arenaBounds.center;
        controller.arenaRadius = Mathf.Min(arenaBounds.extents.x, arenaBounds.extents.z);
        controller.wakeRadius = Mathf.Clamp(controller.wakeRadius, 1f, 8f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
        EditorUtility.SetDirty(controller);
    }

    private static bool EnsureAssetFolder(string folderPath)
    {
        string[] parts = folderPath.Split('/');
        string currentPath = parts[0];

        for (int i = 1; i < parts.Length; i++)
        {
            string nextPath = currentPath + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(nextPath))
            {
                string guid = AssetDatabase.CreateFolder(currentPath, parts[i]);
                if (string.IsNullOrEmpty(guid) && !AssetDatabase.IsValidFolder(nextPath))
                {
                    Debug.LogError("Não foi possível criar a pasta de assets: " + nextPath);
                    return false;
                }
            }

            currentPath = nextPath;
        }

        return true;
    }
}
