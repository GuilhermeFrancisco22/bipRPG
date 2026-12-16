using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ScenarioBoundarySetup
{
    private const string BoundaryRootName = "WorldBoundaryWalls";
    private const float WallHeight = 8f;
    private const float WallThickness = 0.8f;
    private const float FloorThickness = 0.5f;

    [MenuItem("BipRPG/Adicionar Limites do Cenário")]
    private static void AdicionarLimitesDoCenario()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Abra uma cena e saia do Play Mode antes de adicionar os limites.");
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

        if (playerHealth == null)
        {
            Debug.LogError("O Bip precisa de um componente Health antes de configurar a morte por queda.", player);
            return;
        }

        if (!TryGetGroundBounds(scene, out Bounds groundBounds, out Material groundMaterial))
        {
            Debug.LogError("Não foram encontrados pisos com colliders para cercar na cena aberta.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Adicionar limites do cenário");

        GameObject boundaryRoot = FindSceneObject(scene, BoundaryRootName);
        if (boundaryRoot == null)
        {
            boundaryRoot = new GameObject(BoundaryRootName);
            Undo.RegisterCreatedObjectUndo(boundaryRoot, "Criar grupo de limites");
        }

        Undo.RecordObject(boundaryRoot.transform, "Alinhar grupo de limites");
        boundaryRoot.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        boundaryRoot.transform.localScale = Vector3.one;

        float minX = groundBounds.min.x;
        float maxX = groundBounds.max.x;
        float minZ = groundBounds.min.z;
        float maxZ = groundBounds.max.z;
        float centerX = (minX + maxX) * 0.5f;
        float centerZ = (minZ + maxZ) * 0.5f;
        float wallCenterY = groundBounds.min.y - 0.25f + WallHeight * 0.5f;

        float floorTop = groundBounds.max.y - 0.05f;
        ConfigureWall(
            scene,
            boundaryRoot.transform,
            "Boundary_Ground",
            new Vector3(centerX, floorTop - FloorThickness * 0.5f, centerZ),
            new Vector3(
                groundBounds.size.x + WallThickness * 2f,
                FloorThickness,
                groundBounds.size.z + WallThickness * 2f),
            groundMaterial);

        ConfigureWall(
            scene,
            boundaryRoot.transform,
            "Boundary_North",
            new Vector3(centerX, wallCenterY, maxZ + WallThickness * 0.5f),
            new Vector3(groundBounds.size.x + WallThickness * 2f, WallHeight, WallThickness),
            groundMaterial);
        ConfigureWall(
            scene,
            boundaryRoot.transform,
            "Boundary_South",
            new Vector3(centerX, wallCenterY, minZ - WallThickness * 0.5f),
            new Vector3(groundBounds.size.x + WallThickness * 2f, WallHeight, WallThickness),
            groundMaterial);
        ConfigureWall(
            scene,
            boundaryRoot.transform,
            "Boundary_East",
            new Vector3(maxX + WallThickness * 0.5f, wallCenterY, centerZ),
            new Vector3(WallThickness, WallHeight, groundBounds.size.z),
            groundMaterial);
        ConfigureWall(
            scene,
            boundaryRoot.transform,
            "Boundary_West",
            new Vector3(minX - WallThickness * 0.5f, wallCenterY, centerZ),
            new Vector3(WallThickness, WallHeight, groundBounds.size.z),
            groundMaterial);

        ConfigureScenarioInteriorBoundaries(scene, boundaryRoot.transform, groundBounds, groundMaterial);

        PlayerFallDeath fallDeath = player.GetComponent<PlayerFallDeath>();
        if (fallDeath == null)
        {
            fallDeath = Undo.AddComponent<PlayerFallDeath>(player);
        }
        else
        {
            Undo.RecordObject(fallDeath, "Configurar morte do Bip por queda");
        }

        fallDeath.health = playerHealth;
        fallDeath.deathHeight = groundBounds.min.y - 1f;
        EditorUtility.SetDirty(fallDeath);
        EditorUtility.SetDirty(boundaryRoot);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Limites físicos e morte instantânea por queda configurados para o Bip.", boundaryRoot);
    }

    [MenuItem("BipRPG/Adicionar Limites do Cenário", true)]
    private static bool CanAddScenarioBoundaries()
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

        return health != null && TryGetGroundBounds(scene, out _, out _);
    }

    private static bool TryGetGroundBounds(Scene scene, out Bounds bounds, out Material groundMaterial)
    {
        bounds = default;
        groundMaterial = null;
        bool hasBounds = false;
        Transform existingBoundaryRoot = FindSceneObject(scene, BoundaryRootName)?.transform;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(false))
            {
                if (!IsGroundName(item.name) ||
                    (existingBoundaryRoot != null &&
                     (item == existingBoundaryRoot || item.IsChildOf(existingBoundaryRoot))))
                {
                    continue;
                }

                foreach (Collider collider in item.GetComponents<Collider>())
                {
                    if (!collider.enabled ||
                        collider.isTrigger ||
                        collider.bounds.size.x < 1f ||
                        collider.bounds.size.z < 1f ||
                        collider.bounds.size.y > 2.5f)
                    {
                        continue;
                    }

                    if (!hasBounds)
                    {
                        bounds = collider.bounds;
                        hasBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(collider.bounds);
                    }

                    if (groundMaterial == null)
                    {
                        Renderer renderer = item.GetComponent<Renderer>();
                        if (renderer != null)
                        {
                            groundMaterial = renderer.sharedMaterial;
                        }
                    }
                }
            }
        }

        return hasBounds;
    }

    private static void ConfigureScenarioInteriorBoundaries(
        Scene scene,
        Transform parent,
        Bounds groundBounds,
        Material groundMaterial)
    {
        Collider villageFloor = FindGroundCollider(scene, "Chao_Vila");
        Collider corridorFloor = FindGroundCollider(scene, "Piso_Corredor");
        Collider arenaFloor = FindGroundCollider(scene, "Arena_Forja_30m");
        float wallCenterY = groundBounds.min.y - 0.25f + WallHeight * 0.5f;

        if (villageFloor != null && corridorFloor != null)
        {
            Bounds villageBounds = villageFloor.bounds;
            Bounds corridorBounds = corridorFloor.bounds;
            float openingMinZ = corridorBounds.min.z;
            float openingMaxZ = corridorBounds.max.z;
            float westEdgeX = villageBounds.max.x + WallThickness * 0.5f;

            ConfigureVillageSide(
                scene,
                parent,
                "Boundary_VillageEast_South",
                westEdgeX,
                wallCenterY,
                villageBounds.min.z,
                Mathf.Min(openingMinZ, villageBounds.max.z),
                groundMaterial);
            ConfigureVillageSide(
                scene,
                parent,
                "Boundary_VillageEast_North",
                westEdgeX,
                wallCenterY,
                Mathf.Max(openingMaxZ, villageBounds.min.z),
                villageBounds.max.z,
                groundMaterial);

            float corridorLength = corridorBounds.size.x + WallThickness * 2f;
            ConfigureWall(
                scene,
                parent,
                "Boundary_Corridor_South",
                new Vector3(corridorBounds.center.x, wallCenterY, corridorBounds.min.z - WallThickness * 0.5f),
                new Vector3(corridorLength, WallHeight, WallThickness),
                groundMaterial);
            ConfigureWall(
                scene,
                parent,
                "Boundary_Corridor_North",
                new Vector3(corridorBounds.center.x, wallCenterY, corridorBounds.max.z + WallThickness * 0.5f),
                new Vector3(corridorLength, WallHeight, WallThickness),
                groundMaterial);
        }

        if (arenaFloor != null)
        {
            Bounds arenaBounds = arenaFloor.bounds;
            float radius = Mathf.Max(arenaBounds.extents.x, arenaBounds.extents.z);
            const int segmentCount = 32;
            float segmentAngle = 360f / segmentCount;
            float segmentLength = 2f * radius * Mathf.Sin(segmentAngle * 0.5f * Mathf.Deg2Rad) +
                                  WallThickness * 0.15f;

            for (int i = 0; i < segmentCount; i++)
            {
                float angle = i * segmentAngle;
                if (Mathf.Abs(Mathf.DeltaAngle(angle, 270f)) < 15f)
                {
                    continue;
                }

                float radians = angle * Mathf.Deg2Rad;
                Vector3 radial = new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
                Vector3 position = arenaBounds.center + radial * radius;
                position.y = wallCenterY;
                ConfigureWall(
                    scene,
                    parent,
                    "Boundary_Arena_" + i.ToString("00"),
                    position,
                    new Vector3(segmentLength, WallHeight, WallThickness),
                    groundMaterial,
                    Quaternion.Euler(0f, angle, 0f));
            }
        }
    }

    private static void ConfigureVillageSide(
        Scene scene,
        Transform parent,
        string wallName,
        float x,
        float centerY,
        float minZ,
        float maxZ,
        Material material)
    {
        float length = maxZ - minZ;
        if (length <= 0.5f)
        {
            return;
        }

        ConfigureWall(
            scene,
            parent,
            wallName,
            new Vector3(x, centerY, (minZ + maxZ) * 0.5f),
            new Vector3(WallThickness, WallHeight, length),
            material);
    }

    private static Collider FindGroundCollider(Scene scene, string targetName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(false))
            {
                if (item.name != targetName)
                {
                    continue;
                }

                foreach (Collider collider in item.GetComponents<Collider>())
                {
                    if (collider.enabled && !collider.isTrigger)
                    {
                        return collider;
                    }
                }
            }
        }

        return null;
    }

    private static bool IsGroundName(string objectName)
    {
        string normalizedName = objectName.ToLowerInvariant();
        return normalizedName.Contains("chao") ||
               normalizedName.Contains("piso") ||
               normalizedName.Contains("ground") ||
               normalizedName.Contains("floor") ||
               normalizedName.Contains("arena");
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

    private static void ConfigureWall(
        Scene scene,
        Transform parent,
        string wallName,
        Vector3 position,
        Vector3 size,
        Material material,
        Quaternion? rotation = null)
    {
        GameObject wall = FindSceneObject(scene, wallName);
        if (wall == null)
        {
            wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = wallName;
            Undo.RegisterCreatedObjectUndo(wall, "Criar " + wallName);
        }

        if (wall.transform.parent != parent)
        {
            Undo.SetTransformParent(wall.transform, parent, "Agrupar " + wallName);
        }

        Undo.RecordObject(wall.transform, "Posicionar " + wallName);
        wall.transform.position = position;
        wall.transform.rotation = rotation ?? Quaternion.identity;
        wall.transform.localScale = size;

        BoxCollider wallCollider = wall.GetComponent<BoxCollider>();
        if (wallCollider == null)
        {
            wallCollider = Undo.AddComponent<BoxCollider>(wall);
        }

        Undo.RecordObject(wallCollider, "Ativar colisão em " + wallName);
        wallCollider.isTrigger = false;

        Renderer renderer = wall.GetComponent<Renderer>();
        if (renderer != null && material != null)
        {
            Undo.RecordObject(renderer, "Aplicar material em " + wallName);
            renderer.sharedMaterial = material;
        }

        EditorUtility.SetDirty(wall);
    }
}
