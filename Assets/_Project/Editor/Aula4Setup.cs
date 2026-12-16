using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public static class Aula4Setup
{
    private const string ArenaObjectName = "Arena_Forja_30m";

    [MenuItem("BipRPG/Aula 4/Montar Boss")]
    public static void MontarBoss()
    {
        GameObject bossGo = Selection.activeGameObject;
        if (!IsValidBossTarget(bossGo))
        {
            Debug.LogError("Selecione o modelo do boss com Animator, não o chão Arena_Forja_30m.");
            return;
        }

        MontarBoss(bossGo);
    }

    [MenuItem("BipRPG/Aula 4/Montar Boss", true)]
    private static bool ValidarMontarBoss()
    {
        return IsValidBossTarget(Selection.activeGameObject);
    }

    internal static bool MontarBoss(GameObject bossGo)
    {
        if (!IsValidBossTarget(bossGo))
        {
            Debug.LogError(
                "O objeto selecionado não é um modelo válido do boss. Arena_Forja_30m não pode receber BossController.",
                bossGo);
            return false;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Montar Boss");

        NavMeshAgent agent = bossGo.GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            agent = Undo.AddComponent<NavMeshAgent>(bossGo);
        }

        if (agent == null)
        {
            Debug.LogError("Não foi possível adicionar NavMeshAgent ao boss.", bossGo);
            Undo.CollapseUndoOperations(undoGroup);
            return false;
        }

        Undo.RecordObject(agent, "Configurar NavMeshAgent do boss");
        agent.speed = 3.5f;

        Health hp = bossGo.GetComponent<Health>();
        if (hp == null)
        {
            hp = Undo.AddComponent<Health>(bossGo);
        }

        if (hp == null)
        {
            Debug.LogError("Não foi possível adicionar Health ao boss.", bossGo);
            Undo.CollapseUndoOperations(undoGroup);
            return false;
        }

        Undo.RecordObject(hp, "Configurar vida do boss");
        hp.maxHealth = 500;

        CapsuleCollider col = bossGo.GetComponent<CapsuleCollider>();
        if (col == null)
        {
            col = Undo.AddComponent<CapsuleCollider>(bossGo);
        }

        if (col == null)
        {
            Debug.LogError("Não foi possível adicionar CapsuleCollider ao boss.", bossGo);
            Undo.CollapseUndoOperations(undoGroup);
            return false;
        }

        Undo.RecordObject(col, "Configurar colisão do boss");
        if (!ConfigureBossHitbox(bossGo, col))
        {
            Undo.CollapseUndoOperations(undoGroup);
            return false;
        }

        BossController controller = bossGo.GetComponent<BossController>();
        if (controller == null)
        {
            controller = Undo.AddComponent<BossController>(bossGo);
        }

        if (controller == null)
        {
            Debug.LogError("Não foi possível adicionar BossController ao boss.", bossGo);
            Undo.CollapseUndoOperations(undoGroup);
            return false;
        }

        Undo.RecordObject(controller, "Configurar BossController");
        controller.animator = bossGo.GetComponentInChildren<Animator>(true);
        controller.health = hp;
        controller.agent = agent;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player) controller.player = player.transform;

        controller.spikePrefab = CriarSpikeMarkerPrefab();
        controller.guardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Sentinela.prefab");

        controller.summonPoints = CriarSummonPoints();

        controller.animator.runtimeAnimatorController = CriarBossAnimator();

        var surface = GameObject.FindAnyObjectByType<NavMeshSurface>();
        if (surface) surface.BuildNavMesh();

        EditorSceneManager.MarkSceneDirty(bossGo.scene);
        EditorUtility.SetDirty(agent);
        EditorUtility.SetDirty(hp);
        EditorUtility.SetDirty(col);
        EditorUtility.SetDirty(controller);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Boss montado com sucesso! Verifique os clips de animação no Animator.");
        return true;
    }

    internal static bool AtualizarHitbox(GameObject bossGo)
    {
        CapsuleCollider collider = bossGo.GetComponent<CapsuleCollider>();
        if (collider == null)
        {
            collider = Undo.AddComponent<CapsuleCollider>(bossGo);
        }

        if (collider == null)
        {
            Debug.LogError("Não foi possível adicionar CapsuleCollider ao boss.", bossGo);
            return false;
        }

        return ConfigureBossHitbox(bossGo, collider);
    }

    private static bool ConfigureBossHitbox(GameObject bossGo, CapsuleCollider collider)
    {
        Renderer[] renderers = bossGo.GetComponentsInChildren<Renderer>(true);
        bool hasBounds = false;
        Bounds localBounds = default;

        foreach (Renderer renderer in renderers)
        {
            Bounds worldBounds = renderer.bounds;
            Vector3 min = worldBounds.min;
            Vector3 max = worldBounds.max;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 worldCorner = new Vector3(
                    (corner & 1) == 0 ? min.x : max.x,
                    (corner & 2) == 0 ? min.y : max.y,
                    (corner & 4) == 0 ? min.z : max.z);
                Vector3 localCorner = bossGo.transform.InverseTransformPoint(worldCorner);
                if (!hasBounds)
                {
                    localBounds = new Bounds(localCorner, Vector3.zero);
                    hasBounds = true;
                }
                else
                {
                    localBounds.Encapsulate(localCorner);
                }
            }
        }

        if (!hasBounds)
        {
            Debug.LogError("Não foi possível calcular a hitbox: o boss não possui Renderer.", bossGo);
            return false;
        }

        Undo.RecordObject(collider, "Ajustar hitbox do Imperador Rubro");
        float radius = Mathf.Max(localBounds.extents.x, localBounds.extents.z) * 0.9f;
        collider.direction = 1;
        collider.center = localBounds.center;
        collider.radius = Mathf.Max(0.1f, radius);
        collider.height = Mathf.Max(localBounds.size.y * 0.95f, collider.radius * 2f);
        collider.isTrigger = false;
        EditorUtility.SetDirty(collider);
        return true;
    }

    private static bool IsValidBossTarget(GameObject bossGo)
    {
        if (bossGo == null || !bossGo.scene.IsValid() || !bossGo.scene.isLoaded)
        {
            return false;
        }

        if (bossGo.name == ArenaObjectName)
        {
            return false;
        }

        return bossGo.GetComponentInChildren<Renderer>(true) != null &&
            bossGo.GetComponentInChildren<Animator>(true) != null;
    }

    private static GameObject CriarSpikeMarkerPrefab()
    {
        string path = "Assets/_Project/Prefabs/SpikeMarker.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing) return existing;

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = "SpikeMarker";
        Object.DestroyImmediate(marker.GetComponent<Collider>());
        marker.transform.localScale = new Vector3(2.4f, 0.05f, 2.4f);
        marker.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Standard"));
        marker.GetComponent<Renderer>().sharedMaterial.color = new Color(1, 0, 0, 0.5f);

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.name = "Spikes";
        visual.transform.SetParent(marker.transform);
        visual.transform.localPosition = new Vector3(0, 10, 0); // Fica alto
        visual.transform.localScale = new Vector3(0.5f, 20f, 0.5f);
        visual.SetActive(false);

        var script = marker.AddComponent<SpikeMarker>();
        script.spikesVisual = visual;

        if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs")) AssetDatabase.CreateFolder("Assets/_Project", "Prefabs");
        return PrefabUtility.SaveAsPrefabAsset(marker, path);
    }

    private static Transform[] CriarSummonPoints()
    {
        Transform[] points = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            GameObject p = new GameObject("SummonPoint_" + i);
            Undo.RegisterCreatedObjectUndo(p, "Criar ponto de invocação");
            p.transform.position = new Vector3(i == 0 ? -10 : 10, 0, 10);
            points[i] = p.transform;
        }
        return points;
    }

    private static AnimatorController CriarBossAnimator()
    {
        string path = "Assets/_Project/Art/Animations/Boss.controller";
        AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (existing) return existing;

        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        var rootLayer = controller.layers[0];

        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        string[] triggers = { "Awaken", "Strike", "Charge", "Stunned", "Roar", "Slam", "Summon", "Death" };
        foreach (var t in triggers)
        {
            controller.AddParameter(t, AnimatorControllerParameterType.Trigger);
            var state = rootLayer.stateMachine.AddState(t);
            var trans = rootLayer.stateMachine.AddAnyStateTransition(state);
            trans.AddCondition(AnimatorConditionMode.If, 0f, t);
            Debug.LogWarning($"Estado {t} criado sem clipe. Atribua o clipe do FBX manualmente.");
        }
        return controller;
    }
}