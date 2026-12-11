using System;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class Aula3Setup
{
    private const string MenuPath = "BipRPG/Aula 3/Gerar NavMesh";
    private const string CreateRoutesMenuPath = "BipRPG/Aula 3/Criar Rotas e Sentinelas";
    private const string LinkSentinelsMenuPath = "BipRPG/Aula 3/Ligar Sentinelas";
    private const string ConfigureSentinelsMenuPath = "BipRPG/Aula 3/Configurar Vida e Patrulha das Sentinelas";
    private const string CreateSentinelPrefabMenuPath = "BipRPG/Aula 3/Criar Prefab e Mais Sentinelas";
    private const string AlignSentinelsMenuPath = "BipRPG/Aula 3/Ajustar Sentinelas no Chão";
    private const string NavMeshObjectName = "NavMesh";
    private const string CrateNamePrefix = "Caixa_";
    private const string EnemyTag = "Enemy";
    private const string EnemyLayer = "Enemy";
    private const string PatioName = "Zona2_Patio";
    private const string SentinelModelPath = "Assets/_Project/Art/Characters/Sentinela_Rubra.glb";
    private const string SentinelPrefabPath = "Assets/_Project/Prefabs/Sentinela.prefab";

    [MenuItem(MenuPath)]
    private static void GerarNavMesh()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de gerar o NavMesh.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Gerar NavMesh");

        GameObject navMeshObject = FindSceneObject(scene, NavMeshObjectName);
        if (navMeshObject == null)
        {
            navMeshObject = new GameObject(NavMeshObjectName);
            Undo.RegisterCreatedObjectUndo(navMeshObject, "Criar objeto NavMesh");
        }

        NavMeshSurface surface = navMeshObject.GetComponent<NavMeshSurface>();
        if (surface == null)
        {
            surface = Undo.AddComponent<NavMeshSurface>(navMeshObject);
        }

        Undo.RecordObject(surface, "Configurar NavMeshSurface");
        surface.collectObjects = CollectObjects.All;

        int configuredCrates = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                if (!item.name.StartsWith(CrateNamePrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                NavMeshObstacle obstacle = item.GetComponent<NavMeshObstacle>();
                if (obstacle == null)
                {
                    obstacle = Undo.AddComponent<NavMeshObstacle>(item.gameObject);
                }

                Undo.RecordObject(obstacle, "Configurar obstáculo " + item.name);
                obstacle.carving = true;
                BoxCollider boxCollider = item.GetComponent<BoxCollider>();
                if (boxCollider != null)
                {
                    obstacle.shape = NavMeshObstacleShape.Box;
                    obstacle.center = boxCollider.center;
                    obstacle.size = boxCollider.size;
                }

                EditorUtility.SetDirty(obstacle);
                configuredCrates++;
            }
        }

        EditorUtility.SetDirty(surface);
        EditorSceneManager.MarkSceneDirty(scene);
        surface.BuildNavMesh();
        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log(
            "NavMesh gerado. " + configuredCrates + " caixa(s) configurada(s) com Carve.",
            surface);
    }

    [MenuItem(CreateRoutesMenuPath)]
    private static void CriarRotasESentinelas()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de criar as rotas.");
            return;
        }

        GameObject patioObject = FindSceneObject(scene, PatioName);
        if (patioObject == null)
        {
            Debug.LogError("Não foi encontrado Zona2_Patio na cena aberta.");
            return;
        }

        AssetDatabase.ImportAsset(SentinelModelPath, ImportAssetOptions.ForceSynchronousImport);
        GameObject sentinelModel = AssetDatabase.LoadAssetAtPath<GameObject>(SentinelModelPath);
        if (sentinelModel == null)
        {
            Debug.LogError("Não foi possível importar o modelo em " + SentinelModelPath + ".");
            return;
        }

        if (!TryGetPatioGroundY(patioObject.transform, out float groundY))
        {
            Debug.LogError("Não foi possível encontrar o chão do Zona2_Patio.");
            return;
        }

        if (!EnsureEnemyTagAndLayer(out int enemyLayer))
        {
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Criar rotas e Sentinelas");

        Transform patio = patioObject.transform;
        Transform routeA = GetOrCreateRoute(patio, "Route_A");
        Transform routeB = GetOrCreateRoute(patio, "Route_B");
        Transform[] routeAWaypoints = CreateWaypoints(
            routeA,
            new[] { "WP_A1", "WP_A2", "WP_A3", "WP_A4" },
            new[]
            {
                new Vector3(-22f, groundY, -12f),
                new Vector3(-22f, groundY, 12f),
                new Vector3(-20f, groundY, 12f),
                new Vector3(-20f, groundY, -12f)
            });
        Transform[] routeBWaypoints = CreateWaypoints(
            routeB,
            new[] { "WP_B1", "WP_B2", "WP_B3" },
            new[]
            {
                new Vector3(-8f, groundY, -5f),
                new Vector3(0f, groundY, 5f),
                new Vector3(8f, groundY, -5f)
            });

        GameObject sentinelA = GetOrCreateSentinel(scene, patio, "Sentinela_A", sentinelModel);
        GameObject sentinelB = GetOrCreateSentinel(scene, patio, "Sentinela_B", sentinelModel);
        if (sentinelA == null || sentinelB == null)
        {
            Undo.RevertAllDownToGroup(undoGroup);
            return;
        }

        ConfigureSentinel(
            sentinelA,
            "Sentinela_A",
            routeAWaypoints[0].position,
            patio,
            routeAWaypoints,
            enemyLayer);
        ConfigureSentinel(
            sentinelB,
            "Sentinela_B",
            routeBWaypoints[0].position,
            patio,
            routeBWaypoints,
            enemyLayer);

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Rotas criadas e duas Sentinelas Rubras configuradas no Zona2_Patio.", sentinelA);
    }

    [MenuItem(LinkSentinelsMenuPath)]
    private static void LigarSentinelas()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Abra uma cena e saia do Play Mode antes de ligar as Sentinelas.");
            return;
        }

        GameObject patioObject = FindSceneObject(scene, PatioName);
        if (patioObject == null)
        {
            Debug.LogError("Não foi encontrado Zona2_Patio na cena aberta.");
            return;
        }

        string[] sentinelNames = { "Sentinela_A", "Sentinela_B", "Sentinela_C", "Sentinela_D" };
        string[] routeNames = { "Route_A", "Route_B", "Route_C", "Route_D" };
        string[][] waypointNames =
        {
            new[] { "WP_A1", "WP_A2", "WP_A3", "WP_A4" },
            new[] { "WP_B1", "WP_B2", "WP_B3" },
            new[] { "WP_C1", "WP_C2", "WP_C3", "WP_C4" },
            new[] { "WP_D1", "WP_D2", "WP_D3", "WP_D4" }
        };
        GameObject[] sentinels = new GameObject[sentinelNames.Length];
        Transform[][] routes = new Transform[sentinelNames.Length][];
        Vector3[][] snappedRoutes = new Vector3[sentinelNames.Length][];
        for (int i = 0; i < sentinelNames.Length; i++)
        {
            sentinels[i] = FindSceneObject(scene, sentinelNames[i]);
            Transform route = patioObject.transform.Find(routeNames[i]);
            if (sentinels[i] == null || route == null)
            {
                Debug.LogError(
                    sentinelNames[i] + " e " + routeNames[i] +
                    " precisam existir. Rode Criar Prefab e Mais Sentinelas para criar C/D.");
                return;
            }

            routes[i] = FindRouteWaypoints(route, waypointNames[i]);
            if (routes[i] == null ||
                !TrySnapRouteToNavMesh(routes[i], routeNames[i], out snappedRoutes[i]))
            {
                return;
            }
        }

        if (!EnsureEnemyTagAndLayer(out int enemyLayer))
        {
            return;
        }

        int defaultLayer = LayerMask.NameToLayer("Default");
        if (defaultLayer < 0)
        {
            Debug.LogError("A layer Default não está disponível.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Ligar quatro Sentinelas");

        for (int i = 0; i < sentinels.Length; i++)
        {
            for (int waypointIndex = 0; waypointIndex < routes[i].Length; waypointIndex++)
            {
                Transform waypoint = routes[i][waypointIndex];
                Undo.RecordObject(waypoint, "Ajustar " + waypoint.name + " ao NavMesh");
                waypoint.position = snappedRoutes[i][waypointIndex];
                EditorUtility.SetDirty(waypoint);
            }

            GameObject sentinel = sentinels[i];
            ConfigureGuardAI(sentinel, routes[i], 1 << defaultLayer);
            Undo.RecordObject(sentinel, "Configurar camada e tag de " + sentinel.name);
            Undo.RecordObject(sentinel.transform, "Posicionar " + sentinel.name + " no primeiro waypoint");
            sentinel.tag = EnemyTag;
            SetLayerRecursively(sentinel.transform, enemyLayer);
            sentinel.transform.position = snappedRoutes[i][0];
            AlignSentinelVisualToGround(sentinel, snappedRoutes[i][0].y, true);
            AlignSentinelCapsuleToGround(sentinel, true);
            AlignSentinelAgentToGround(sentinel, true);

            NavMeshAgent agent = sentinel.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                Undo.RecordObject(agent, "Configurar NavMeshAgent de " + sentinel.name);
                agent.enabled = true;
                agent.baseOffset = 0f;
                agent.speed = 3.5f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(agent);
                EditorUtility.SetDirty(agent);
            }

            if (PrefabUtility.IsPartOfPrefabInstance(sentinel))
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(sentinel);
                PrefabUtility.RecordPrefabInstancePropertyModifications(sentinel.transform);
            }

            EditorUtility.SetDirty(sentinel);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("As quatro Sentinelas estão ligadas às rotas; obstacleMask contém somente Default.");
    }

    [MenuItem(ConfigureSentinelsMenuPath)]
    private static void ConfigurarVidaEPatrulhaDasSentinelas()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Abra a cena do Pátio e saia do Play Mode antes de configurar as Sentinelas.");
            return;
        }

        GameObject patio = FindSceneObject(scene, PatioName);
        if (patio == null)
        {
            Debug.LogError("Não foi encontrado Zona2_Patio na cena aberta.");
            return;
        }

        if (!EnsureEnemyTagAndLayer(out int enemyLayer))
        {
            return;
        }

        int defaultLayer = LayerMask.NameToLayer("Default");
        if (defaultLayer < 0)
        {
            Debug.LogError("A layer Default não está disponível.");
            return;
        }

        string[] sentinelNames = { "Sentinela_A", "Sentinela_B", "Sentinela_C", "Sentinela_D" };
        string[] routeNames = { "Route_A", "Route_B", "Route_C", "Route_D" };
        string[][] waypointNames =
        {
            new[] { "WP_A1", "WP_A2", "WP_A3", "WP_A4" },
            new[] { "WP_B1", "WP_B2", "WP_B3" },
            new[] { "WP_C1", "WP_C2", "WP_C3", "WP_C4" },
            new[] { "WP_D1", "WP_D2", "WP_D3", "WP_D4" }
        };
        GameObject[] sentinels = new GameObject[sentinelNames.Length];
        Transform[][] routes = new Transform[sentinelNames.Length][];
        Vector3[][] snappedRoutes = new Vector3[sentinelNames.Length][];

        for (int i = 0; i < sentinelNames.Length; i++)
        {
            sentinels[i] = FindSceneObject(scene, sentinelNames[i]);
            Transform route = patio.transform.Find(routeNames[i]);
            if (sentinels[i] == null || route == null)
            {
                Debug.LogError(
                    sentinelNames[i] + " e " + routeNames[i] +
                    " precisam existir. Rode Criar Prefab e Mais Sentinelas primeiro.");
                return;
            }

            routes[i] = FindRouteWaypoints(route, waypointNames[i]);
            if (routes[i] == null)
            {
                return;
            }
        }

        GerarNavMesh();
        for (int i = 0; i < routes.Length; i++)
        {
            if (!TrySnapRouteToNavMesh(routes[i], routeNames[i], out snappedRoutes[i]))
            {
                return;
            }
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar vida e patrulha das Sentinelas");

        for (int i = 0; i < sentinels.Length; i++)
        {
            GameObject sentinel = sentinels[i];
            for (int waypointIndex = 0; waypointIndex < routes[i].Length; waypointIndex++)
            {
                Transform waypoint = routes[i][waypointIndex];
                Undo.RecordObject(waypoint, "Ajustar " + waypoint.name + " ao NavMesh");
                waypoint.position = snappedRoutes[i][waypointIndex];
                EditorUtility.SetDirty(waypoint);
            }

            Undo.RecordObject(sentinel, "Configurar " + sentinel.name);
            Undo.RecordObject(sentinel.transform, "Posicionar " + sentinel.name + " na rota");
            sentinel.tag = EnemyTag;
            SetLayerRecursively(sentinel.transform, enemyLayer);
            sentinel.transform.position = snappedRoutes[i][0];

            ConfigureGuardAI(sentinel, routes[i], 1 << defaultLayer);

            NavMeshAgent agent = sentinel.GetComponent<NavMeshAgent>();
            if (agent == null)
            {
                agent = Undo.AddComponent<NavMeshAgent>(sentinel);
            }
            Undo.RecordObject(agent, "Configurar NavMeshAgent de " + sentinel.name);
            agent.enabled = true;
            agent.speed = 3.5f;
            agent.baseOffset = 0f;
            EditorUtility.SetDirty(agent);

            Health health = sentinel.GetComponent<Health>();
            if (health == null)
            {
                health = Undo.AddComponent<Health>(sentinel);
                health.maxHealth = 60;
                EditorUtility.SetDirty(health);
            }

            if (sentinel.GetComponent<SentinelHealthBar>() == null)
            {
                Undo.AddComponent<SentinelHealthBar>(sentinel);
            }

            Transform[] oldBars = new Transform[sentinel.transform.childCount];
            for (int childIndex = 0; childIndex < oldBars.Length; childIndex++)
            {
                oldBars[childIndex] = sentinel.transform.GetChild(childIndex);
            }
            foreach (Transform child in oldBars)
            {
                if (child != null &&
                    (child.name == "SentinelaHealthBarCanvas" || child.name == "HealthBarCanvas"))
                {
                    Undo.DestroyObjectImmediate(child.gameObject);
                }
            }

            PrefabUtility.RecordPrefabInstancePropertyModifications(sentinel);
            PrefabUtility.RecordPrefabInstancePropertyModifications(sentinel.transform);
            EditorUtility.SetDirty(sentinel);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log(
            "Vida e patrulha configuradas nas quatro Sentinelas. Entre no Play Mode para verificar as barras e o movimento.",
            patio);
    }

    [MenuItem(AlignSentinelsMenuPath)]
    private static void AjustarSentinelasNoChao()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Abra uma cena e saia do Play Mode antes de ajustar as Sentinelas.");
            return;
        }

        GameObject patioObject = FindSceneObject(scene, PatioName);
        if (patioObject == null || !TryGetPatioGroundY(patioObject.transform, out float localGroundY))
        {
            Debug.LogError("Não foi possível encontrar o chão do Zona2_Patio.");
            return;
        }

        float groundWorldY = patioObject.transform.TransformPoint(
            new Vector3(0f, localGroundY, 0f)).y;
        string[] sentinelNames = { "Sentinela_A", "Sentinela_B", "Sentinela_C", "Sentinela_D" };
        GameObject[] sentinels = new GameObject[sentinelNames.Length];
        int foundSentinels = 0;
        for (int i = 0; i < sentinelNames.Length; i++)
        {
            sentinels[i] = FindSceneObject(scene, sentinelNames[i]);
            if (sentinels[i] == null)
            {
                continue;
            }

            if (!TryGetSentinelVisualBounds(sentinels[i], out _, out _))
            {
                return;
            }

            foundSentinels++;
        }

        if (foundSentinels == 0)
        {
            Debug.LogError("Não foram encontradas Sentinelas A, B, C ou D na cena.");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<GameObject>(SentinelPrefabPath) != null &&
            !CorrigirPrefabSentinela())
        {
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Ajustar Sentinelas no chão");

        int adjustedSentinels = 0;
        for (int i = 0; i < sentinels.Length; i++)
        {
            GameObject sentinel = sentinels[i];
            if (sentinel == null)
            {
                continue;
            }

            Undo.RecordObject(sentinel.transform, "Posicionar " + sentinel.name + " no chão");
            Vector3 position = sentinel.transform.position;
            position.y = groundWorldY;
            sentinel.transform.position = position;

            AlignSentinelVisualToGround(sentinel, groundWorldY, true);
            AlignSentinelCapsuleToGround(sentinel, true);
            AlignSentinelAgentToGround(sentinel, true);
            if (PrefabUtility.IsPartOfPrefabInstance(sentinel))
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(sentinel.transform);
            }

            EditorUtility.SetDirty(sentinel);
            adjustedSentinels++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log(
            adjustedSentinels + " Sentinela(s) posicionada(s) com os pés no chão e o agente NavMesh na superfície.");
    }

    [MenuItem(CreateSentinelPrefabMenuPath)]
    private static void CriarPrefabEMaisSentinelas()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de criar o prefab das Sentinelas.");
            return;
        }

        GameObject patioObject = FindSceneObject(scene, PatioName);
        if (patioObject == null)
        {
            Debug.LogError("Não foi encontrado Zona2_Patio na cena aberta.");
            return;
        }

        Transform patio = patioObject.transform;
        Transform routeA = patio.Find("Route_A");
        Transform routeB = patio.Find("Route_B");
        GameObject sentinelA = FindSceneObject(scene, "Sentinela_A");
        GameObject sentinelB = FindSceneObject(scene, "Sentinela_B");
        if (routeA == null || routeB == null || sentinelA == null || sentinelB == null)
        {
            Debug.LogError("Crie Route_A, Route_B, Sentinela_A e Sentinela_B antes de continuar.");
            return;
        }

        Transform[] routeAWaypoints = FindRouteWaypoints(
            routeA,
            "WP_A1",
            "WP_A2",
            "WP_A3",
            "WP_A4");
        Transform[] routeBWaypoints = FindRouteWaypoints(
            routeB,
            "WP_B1",
            "WP_B2",
            "WP_B3");
        if (routeAWaypoints == null || routeBWaypoints == null)
        {
            return;
        }

        if (!TryGetPatioGroundY(patio, out float groundY))
        {
            Debug.LogError("Não foi possível encontrar o chão do Zona2_Patio.");
            return;
        }

        if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs"))
        {
            Debug.LogError("A pasta Assets/_Project/Prefabs não existe.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Criar prefab e mais Sentinelas");

        Transform routeC = GetOrCreateRoute(patio, "Route_C");
        Transform routeD = GetOrCreateRoute(patio, "Route_D");
        Transform[] routeCWaypoints = CreateWaypoints(
            routeC,
            new[] { "WP_C1", "WP_C2", "WP_C3", "WP_C4" },
            new[]
            {
                new Vector3(-14f, groundY, 8f),
                new Vector3(-14f, groundY, 14f),
                new Vector3(-4f, groundY, 14f),
                new Vector3(-4f, groundY, 8f)
            });
        Transform[] routeDWaypoints = CreateWaypoints(
            routeD,
            new[] { "WP_D1", "WP_D2", "WP_D3", "WP_D4" },
            new[]
            {
                new Vector3(4f, groundY, 8f),
                new Vector3(4f, groundY, 14f),
                new Vector3(14f, groundY, 14f),
                new Vector3(14f, groundY, 8f)
            });

        GuardAI guardA = AssignGuardWaypoints(sentinelA, routeAWaypoints);
        AssignGuardWaypoints(sentinelB, routeBWaypoints);

        GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SentinelPrefabPath);
        bool alreadyPrefab = prefabAsset != null &&
            PrefabUtility.GetCorrespondingObjectFromSource(sentinelA) == prefabAsset;
        if (!alreadyPrefab)
        {
            Undo.RecordObject(guardA, "Preparar prefab reutilizável da Sentinela");
            guardA.patrolWaypoints = new Transform[0];
            EditorUtility.SetDirty(guardA);

            prefabAsset = PrefabUtility.SaveAsPrefabAssetAndConnect(
                sentinelA,
                SentinelPrefabPath,
                InteractionMode.UserAction,
                out bool saveSucceeded);
            if (!saveSucceeded || prefabAsset == null)
            {
                guardA.patrolWaypoints = routeAWaypoints;
                EditorUtility.SetDirty(guardA);
                Debug.LogError("Não foi possível salvar Sentinela_A como " + SentinelPrefabPath + ".");
                Undo.RevertAllDownToGroup(undoGroup);
                return;
            }
        }

        AssignGuardWaypoints(sentinelA, routeAWaypoints);
        SetSentinelRootHeight(sentinelA, routeAWaypoints[0].position.y, true);
        AlignSentinelVisualToGround(sentinelA, routeAWaypoints[0].position.y, true);
        AlignSentinelCapsuleToGround(sentinelA, true);
        AlignSentinelAgentToGround(sentinelA, true);
        AssetDatabase.SaveAssets();

        Quaternion sentinelRotation = sentinelA.transform.rotation;
        GameObject replacementB = CreateOrReplacePrefabInstance(
            scene,
            patio,
            sentinelB,
            prefabAsset,
            "Sentinela_B",
            routeBWaypoints[0].position,
            sentinelRotation,
            routeBWaypoints);
        GameObject sentinelC = CreateOrReplacePrefabInstance(
            scene,
            patio,
            FindSceneObject(scene, "Sentinela_C"),
            prefabAsset,
            "Sentinela_C",
            routeCWaypoints[0].position,
            sentinelRotation,
            routeCWaypoints);
        GameObject sentinelD = CreateOrReplacePrefabInstance(
            scene,
            patio,
            FindSceneObject(scene, "Sentinela_D"),
            prefabAsset,
            "Sentinela_D",
            routeDWaypoints[0].position,
            sentinelRotation,
            routeDWaypoints);
        if (replacementB == null || sentinelC == null || sentinelD == null)
        {
            Undo.RevertAllDownToGroup(undoGroup);
            return;
        }

        GameObject[] sentinelsWithRoutes = { sentinelA, replacementB, sentinelC, sentinelD };
        for (int i = 0; i < sentinelsWithRoutes.Length; i++)
        {
            GameObject sentinel = sentinelsWithRoutes[i];
            Health health = sentinel.GetComponent<Health>();
            if (health == null)
            {
                Debug.LogError(sentinel.name + " não possui o componente Health.", sentinel);
                Undo.RevertAllDownToGroup(undoGroup);
                return;
            }

        }

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log(
            "Sentinela.prefab salvo; Sentinela_B substituída e Sentinela_C/D criadas nas rotas do fundo do Pátio.",
            prefabAsset);
    }

    private static Transform[] FindRouteWaypoints(Transform route, params string[] waypointNames)
    {
        Transform[] waypoints = new Transform[waypointNames.Length];
        for (int i = 0; i < waypointNames.Length; i++)
        {
            waypoints[i] = route.Find(waypointNames[i]);
            if (waypoints[i] == null)
            {
                Debug.LogError("Não foi encontrado " + waypointNames[i] + " em " + route.name + ".");
                return null;
            }
        }

        return waypoints;
    }

    private static bool TrySnapRouteToNavMesh(
        Transform[] waypoints,
        string routeName,
        out Vector3[] snappedPositions)
    {
        snappedPositions = new Vector3[waypoints.Length];
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (!NavMesh.SamplePosition(waypoints[i].position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                Debug.LogError(
                    routeName + "/" + waypoints[i].name +
                    " está fora do NavMesh. Rode BipRPG > Aula 3 > Gerar NavMesh e confira o waypoint.");
                return false;
            }

            snappedPositions[i] = hit.position;
            if (Vector3.Distance(waypoints[i].position, hit.position) > 0.25f)
            {
                Debug.LogWarning(
                    routeName + "/" + waypoints[i].name + " foi projetado para a superfície do NavMesh.",
                    waypoints[i]);
            }
        }

        for (int i = 0; i < snappedPositions.Length; i++)
        {
            int nextIndex = (i + 1) % snappedPositions.Length;
            NavMeshPath path = new NavMeshPath();
            if (!NavMesh.CalculatePath(
                    snappedPositions[i],
                    snappedPositions[nextIndex],
                    NavMesh.AllAreas,
                    path) ||
                path.status != NavMeshPathStatus.PathComplete)
            {
                Debug.LogError(
                    "Não há caminho completo no NavMesh entre " + routeName + "/" + waypoints[i].name +
                    " e " + routeName + "/" + waypoints[nextIndex].name +
                    ". Revise obstáculos e waypoints.");
                return false;
            }
        }

        return true;
    }

    private static GuardAI AssignGuardWaypoints(GameObject sentinel, Transform[] waypoints)
    {
        GuardAI guardAI = sentinel.GetComponent<GuardAI>();
        if (guardAI == null)
        {
            guardAI = Undo.AddComponent<GuardAI>(sentinel);
        }

        Undo.RecordObject(guardAI, "Ligar rota a " + sentinel.name);
        guardAI.patrolWaypoints = waypoints;
        guardAI.animator = sentinel.GetComponentInChildren<Animator>(true);
        guardAI.enabled = true;
        PrefabUtility.RecordPrefabInstancePropertyModifications(guardAI);
        EditorUtility.SetDirty(guardAI);
        EditorUtility.SetDirty(sentinel);
        return guardAI;
    }

    private static GameObject CreateOrReplacePrefabInstance(
        Scene scene,
        Transform parent,
        GameObject existing,
        GameObject prefabAsset,
        string sentinelName,
        Vector3 position,
        Quaternion rotation,
        Transform[] waypoints)
    {
        GameObject instance;
        if (existing != null &&
            PrefabUtility.GetCorrespondingObjectFromSource(existing) == prefabAsset)
        {
            instance = existing;
        }
        else
        {
            instance = PrefabUtility.InstantiatePrefab(prefabAsset, scene) as GameObject;
            if (instance == null)
            {
                Debug.LogError("Não foi possível instanciar " + SentinelPrefabPath + " para " + sentinelName + ".");
                return null;
            }

            Undo.RegisterCreatedObjectUndo(instance, "Instanciar " + sentinelName);
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
            }
        }

        if (instance.transform.parent != parent)
        {
            Undo.SetTransformParent(instance.transform, parent, "Organizar " + sentinelName);
        }

        Undo.RecordObject(instance, "Configurar nome de " + sentinelName);
        Undo.RecordObject(instance.transform, "Posicionar " + sentinelName);
        instance.name = sentinelName;
        instance.transform.position = position;
        instance.transform.rotation = rotation;
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        AlignSentinelVisualToGround(instance, position.y, true);
        AlignSentinelCapsuleToGround(instance, true);
        AlignSentinelAgentToGround(instance, true);
        AssignGuardWaypoints(instance, waypoints);
        return instance;
    }

    private static void ConfigureGuardAI(
        GameObject sentinel,
        Transform[] waypoints,
        int obstacleMask)
    {
        SentinelAI previousSentinelAI = sentinel.GetComponent<SentinelAI>();
        if (previousSentinelAI != null)
        {
            Undo.RecordObject(previousSentinelAI, "Desativar IA antiga de " + sentinel.name);
            previousSentinelAI.enabled = false;
            EditorUtility.SetDirty(previousSentinelAI);
        }

        GuardAI guardAI = sentinel.GetComponent<GuardAI>();
        if (guardAI == null)
        {
            guardAI = Undo.AddComponent<GuardAI>(sentinel);
        }

        Undo.RecordObject(guardAI, "Ligar GuardAI a " + sentinel.name);
        guardAI.patrolWaypoints = waypoints;
        guardAI.obstacleMask = obstacleMask;
        guardAI.animator = sentinel.GetComponentInChildren<Animator>(true);
        guardAI.enabled = true;
        PrefabUtility.RecordPrefabInstancePropertyModifications(guardAI);
        EditorUtility.SetDirty(guardAI);
        EditorUtility.SetDirty(sentinel);
    }

    private static Transform GetOrCreateRoute(Transform parent, string routeName)
    {
        Transform route = parent.Find(routeName);
        if (route == null)
        {
            GameObject routeObject = new GameObject(routeName);
            Undo.RegisterCreatedObjectUndo(routeObject, "Criar " + routeName);
            Undo.SetTransformParent(routeObject.transform, parent, "Organizar " + routeName);
            route = routeObject.transform;
        }
        else
        {
            Undo.RecordObject(route, "Ajustar " + routeName);
        }

        route.localPosition = Vector3.zero;
        route.localRotation = Quaternion.identity;
        route.localScale = Vector3.one;
        return route;
    }

    private static Transform[] CreateWaypoints(Transform route, string[] waypointNames, Vector3[] positions)
    {
        Transform[] waypoints = new Transform[waypointNames.Length];
        for (int i = 0; i < waypointNames.Length; i++)
        {
            Transform waypoint = route.Find(waypointNames[i]);
            if (waypoint == null)
            {
                GameObject waypointObject = new GameObject(waypointNames[i]);
                Undo.RegisterCreatedObjectUndo(waypointObject, "Criar " + waypointNames[i]);
                Undo.SetTransformParent(waypointObject.transform, route, "Organizar " + waypointNames[i]);
                waypoint = waypointObject.transform;
            }
            else
            {
                Undo.RecordObject(waypoint, "Posicionar " + waypointNames[i]);
            }

            waypoint.localPosition = positions[i];
            waypoint.localRotation = Quaternion.identity;
            waypoint.localScale = Vector3.one;
            EditorUtility.SetDirty(waypoint);
            waypoints[i] = waypoint;
        }

        return waypoints;
    }

    private static GameObject GetOrCreateSentinel(
        Scene scene,
        Transform parent,
        string sentinelName,
        GameObject modelPrefab)
    {
        GameObject sentinel = FindSceneObject(scene, sentinelName);
        if (sentinel == null)
        {
            sentinel = new GameObject(sentinelName);
            Undo.RegisterCreatedObjectUndo(sentinel, "Criar " + sentinelName);
        }

        if (sentinel.transform.parent != parent)
        {
            Undo.SetTransformParent(sentinel.transform, parent, "Organizar " + sentinelName);
        }

        if (sentinel.GetComponentInChildren<Renderer>(true) == null)
        {
            GameObject visual = PrefabUtility.InstantiatePrefab(modelPrefab, scene) as GameObject;
            if (visual == null)
            {
                Debug.LogError("Não foi possível instanciar o modelo GLB da " + sentinelName + ".", sentinel);
                return null;
            }

            Undo.RegisterCreatedObjectUndo(visual, "Adicionar modelo à " + sentinelName);
            visual.name = "Modelo";
            Undo.SetTransformParent(visual.transform, sentinel.transform, "Organizar modelo da " + sentinelName);
            Undo.RecordObject(visual.transform, "Posicionar modelo da " + sentinelName);
            visual.transform.localPosition = Vector3.zero;
        }

        return sentinel;
    }

    private static void ConfigureSentinel(
        GameObject sentinel,
        string sentinelName,
        Vector3 position,
        Transform parent,
        Transform[] patrolWaypoints,
        int enemyLayer)
    {
        Undo.RecordObject(sentinel, "Configurar " + sentinelName);
        Undo.RecordObject(sentinel.transform, "Posicionar " + sentinelName);
        if (sentinel.transform.parent != parent)
        {
            Undo.SetTransformParent(sentinel.transform, parent, "Organizar " + sentinelName);
        }

        sentinel.name = sentinelName;
        sentinel.tag = EnemyTag;
        sentinel.transform.position = position;
        SetLayerRecursively(sentinel.transform, enemyLayer);
        EnsureSentinelCollider(sentinel);
        AlignSentinelVisualToGround(sentinel, position.y, true);
        AlignSentinelCapsuleToGround(sentinel, true);

        NavMeshAgent agent = sentinel.GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            agent = Undo.AddComponent<NavMeshAgent>(sentinel);
        }
        AlignSentinelAgentToGround(sentinel, true);

        Health health = sentinel.GetComponent<Health>();
        if (health == null)
        {
            health = Undo.AddComponent<Health>(sentinel);
        }

        Undo.RecordObject(health, "Configurar vida de " + sentinelName);
        health.maxHealth = 60;
        health.invulnerable = false;

        SentinelAI previousSentinelAI = sentinel.GetComponent<SentinelAI>();
        if (previousSentinelAI != null)
        {
            Undo.RecordObject(previousSentinelAI, "Desativar IA antiga de " + sentinelName);
            previousSentinelAI.enabled = false;
            EditorUtility.SetDirty(previousSentinelAI);
        }

        GuardAI guardAI = sentinel.GetComponent<GuardAI>();
        if (guardAI == null)
        {
            guardAI = Undo.AddComponent<GuardAI>(sentinel);
        }

        Undo.RecordObject(guardAI, "Configurar IA de " + sentinelName);
        guardAI.patrolWaypoints = patrolWaypoints;
        guardAI.animator = sentinel.GetComponentInChildren<Animator>(true);
        guardAI.obstacleMask = LayerMask.GetMask("Default");

        DeactivateOnDeath deactivateOnDeath = sentinel.GetComponent<DeactivateOnDeath>();
        if (deactivateOnDeath == null)
        {
            deactivateOnDeath = Undo.AddComponent<DeactivateOnDeath>(sentinel);
        }

        EditorUtility.SetDirty(agent);
        EditorUtility.SetDirty(health);
        EditorUtility.SetDirty(guardAI);
        EditorUtility.SetDirty(deactivateOnDeath);
        EditorUtility.SetDirty(sentinel);
    }

    private static bool CorrigirPrefabSentinela()
    {
        GameObject prefabContents = PrefabUtility.LoadPrefabContents(SentinelPrefabPath);
        if (prefabContents == null)
        {
            Debug.LogError("Não foi possível abrir " + SentinelPrefabPath + " para corrigir o modelo.");
            return false;
        }

        try
        {
            SetSentinelRootHeight(prefabContents, 0f, false);
            if (!AlignSentinelVisualToGround(prefabContents, 0f, false))
            {
                return false;
            }

            AlignSentinelCapsuleToGround(prefabContents, false);
            AlignSentinelAgentToGround(prefabContents, false);
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(
                prefabContents,
                SentinelPrefabPath,
                out bool saveSucceeded);
            if (!saveSucceeded || savedPrefab == null)
            {
                Debug.LogError("Não foi possível salvar o prefab corrigido em " + SentinelPrefabPath + ".");
                return false;
            }

            AssetDatabase.SaveAssets();
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabContents);
        }
    }

    private static void SetSentinelRootHeight(GameObject sentinel, float groundY, bool recordUndo)
    {
        Transform sentinelTransform = sentinel.transform;
        if (Mathf.Abs(sentinelTransform.position.y - groundY) < 0.0001f)
        {
            return;
        }

        if (recordUndo)
        {
            Undo.RecordObject(sentinelTransform, "Posicionar " + sentinel.name + " no chão");
        }

        Vector3 position = sentinelTransform.position;
        position.y = groundY;
        sentinelTransform.position = position;
        if (PrefabUtility.IsPartOfPrefabInstance(sentinel))
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(sentinelTransform);
        }

        EditorUtility.SetDirty(sentinelTransform);
    }

    private static bool AlignSentinelVisualToGround(GameObject sentinel, float groundY, bool recordUndo)
    {
        if (!TryGetSentinelVisualBounds(sentinel, out Transform visualRoot, out Bounds bounds))
        {
            return false;
        }

        float offsetY = groundY - bounds.min.y;
        if (Mathf.Abs(offsetY) < 0.0001f)
        {
            return true;
        }

        if (recordUndo)
        {
            Undo.RecordObject(visualRoot, "Apoiar modelo da " + sentinel.name + " no chão");
        }

        visualRoot.position += Vector3.up * offsetY;
        if (PrefabUtility.IsPartOfPrefabInstance(visualRoot))
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(visualRoot);
        }

        EditorUtility.SetDirty(visualRoot);
        return true;
    }

    private static bool TryGetSentinelVisualBounds(
        GameObject sentinel,
        out Transform visualRoot,
        out Bounds bounds)
    {
        visualRoot = sentinel.transform.Find("Modelo");
        if (visualRoot == null)
        {
            foreach (Transform child in sentinel.transform)
            {
                if (child.GetComponentInChildren<Renderer>(true) != null)
                {
                    visualRoot = child;
                    break;
                }
            }
        }

        if (visualRoot == null)
        {
            bounds = default;
            Debug.LogError("A " + sentinel.name + " não possui um filho visual chamado Modelo.", sentinel);
            return false;
        }

        Renderer[] renderers = visualRoot.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            bounds = default;
            Debug.LogError("O modelo da " + sentinel.name + " não possui Renderer.", sentinel);
            return false;
        }

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return true;
    }

    private static void AlignSentinelCapsuleToGround(GameObject sentinel, bool recordUndo)
    {
        CapsuleCollider capsule = sentinel.GetComponent<CapsuleCollider>();
        if (capsule == null)
        {
            return;
        }

        Vector3 center = capsule.center;
        center.y = capsule.height * 0.5f;
        if (capsule.direction == 1 && capsule.center == center)
        {
            return;
        }

        if (recordUndo)
        {
            Undo.RecordObject(capsule, "Apoiar collider da " + sentinel.name + " no chão");
        }

        capsule.direction = 1;
        capsule.center = center;
        if (PrefabUtility.IsPartOfPrefabInstance(capsule))
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(capsule);
        }

        EditorUtility.SetDirty(capsule);
    }

    private static void AlignSentinelAgentToGround(GameObject sentinel, bool recordUndo)
    {
        NavMeshAgent agent = sentinel.GetComponent<NavMeshAgent>();
        if (agent == null || Mathf.Abs(agent.baseOffset) < 0.0001f)
        {
            return;
        }

        if (recordUndo)
        {
            Undo.RecordObject(agent, "Alinhar NavMeshAgent da " + sentinel.name);
        }

        agent.baseOffset = 0f;
        if (PrefabUtility.IsPartOfPrefabInstance(agent))
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(agent);
        }

        EditorUtility.SetDirty(agent);
    }

    private static void EnsureSentinelCollider(GameObject sentinel)
    {
        Collider[] existingColliders = sentinel.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < existingColliders.Length; i++)
        {
            if (!existingColliders[i].isTrigger)
            {
                return;
            }
        }

        Renderer[] renderers = sentinel.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Debug.LogError("Não foi possível criar o collider: a Sentinela não possui Renderer.", sentinel);
            return;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        CapsuleCollider capsule = Undo.AddComponent<CapsuleCollider>(sentinel);
        Undo.RecordObject(capsule, "Criar collider da " + sentinel.name);
        Vector3 scale = sentinel.transform.lossyScale;
        float scaleX = Mathf.Max(Mathf.Abs(scale.x), 0.0001f);
        float scaleY = Mathf.Max(Mathf.Abs(scale.y), 0.0001f);
        float scaleZ = Mathf.Max(Mathf.Abs(scale.z), 0.0001f);
        capsule.center = sentinel.transform.InverseTransformPoint(bounds.center);
        capsule.radius = Mathf.Max(
            bounds.size.x / scaleX,
            bounds.size.z / scaleZ) * 0.35f;
        capsule.height = Mathf.Max(bounds.size.y / scaleY, capsule.radius * 2f);
        EditorUtility.SetDirty(capsule);
    }

    private static void SetLayerRecursively(Transform current, int layer)
    {
        Undo.RecordObject(current.gameObject, "Definir camada Enemy");
        current.gameObject.layer = layer;
        foreach (Transform child in current)
        {
            SetLayerRecursively(child, layer);
        }
    }

    private static bool TryGetPatioGroundY(Transform patio, out float localGroundY)
    {
        Transform floor = patio.Find("Chao_Patio");
        Renderer floorRenderer = floor != null ? floor.GetComponent<Renderer>() : null;
        if (floorRenderer == null)
        {
            localGroundY = 0f;
            return false;
        }

        Vector3 worldGroundPoint = new Vector3(
            patio.position.x,
            floorRenderer.bounds.max.y,
            patio.position.z);
        localGroundY = patio.InverseTransformPoint(worldGroundPoint).y;
        return true;
    }

    private static bool EnsureEnemyTagAndLayer(out int enemyLayer)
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
        SerializedProperty tags = tagManager.FindProperty("tags");
        SerializedProperty layers = tagManager.FindProperty("layers");
        if (tags == null || layers == null)
        {
            Debug.LogError("O TagManager não contém as listas de tags e camadas esperadas.");
            return false;
        }

        bool hasEnemyTag = false;
        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == EnemyTag)
            {
                hasEnemyTag = true;
                break;
            }
        }

        int availableLayer = -1;
        for (int i = 8; i < layers.arraySize; i++)
        {
            string layerName = layers.GetArrayElementAtIndex(i).stringValue;
            if (layerName == EnemyLayer)
            {
                enemyLayer = i;
                break;
            }

            if (availableLayer < 0 && string.IsNullOrEmpty(layerName))
            {
                availableLayer = i;
            }
        }

        bool hasEnemyLayer = enemyLayer >= 0;
        if (!hasEnemyLayer && availableLayer < 0)
        {
            Debug.LogError("Não há uma camada de usuário disponível para criar a camada Enemy.");
            return false;
        }

        if (!hasEnemyTag || !hasEnemyLayer)
        {
            Undo.RecordObject(tagManagerAsset, "Criar tag e camada Enemy");
            if (!hasEnemyTag)
            {
                int tagIndex = tags.arraySize;
                tags.InsertArrayElementAtIndex(tagIndex);
                tags.GetArrayElementAtIndex(tagIndex).stringValue = EnemyTag;
            }

            if (!hasEnemyLayer)
            {
                enemyLayer = availableLayer;
                layers.GetArrayElementAtIndex(enemyLayer).stringValue = EnemyLayer;
            }

            tagManager.ApplyModifiedProperties();
            EditorUtility.SetDirty(tagManagerAsset);
            AssetDatabase.SaveAssetIfDirty(tagManagerAsset);
        }

        return true;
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

}
