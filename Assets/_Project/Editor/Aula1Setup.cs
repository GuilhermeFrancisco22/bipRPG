using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Aula1Setup
{
    private const string MenuPath = "BipRPG/Aula 1/Montar Greybox";
    private const string ConfigurePlayerMenuPath = "BipRPG/Aula 1/Configurar Bip";
    private const string FixPlazaColliderMenuPath = "BipRPG/Aula 1/Corrigir colisão da Praça Central";
    private const string RootName = "Greybox_Aula1_Generated";
    private const string MaterialPath = "Assets/_Project/Materials/Greybox_Cinza.mat";

    [MenuItem(ConfigurePlayerMenuPath)]
    private static void ConfigurarBip()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de configurar o Bip.");
            return;
        }

        GameObject selected = FindBipInHierarchy(scene, Selection.activeGameObject);
        Bounds bounds = default;
        bool hasBounds = selected != null && TryGetRendererBounds(selected, out bounds);
        if (!hasBounds)
        {
            selected = Aula1CameraSetup.FindBip(scene);
            hasBounds = selected != null && TryGetRendererBounds(selected, out bounds);
        }

        if (selected == null || !selected.scene.IsValid() || !selected.scene.isLoaded || !hasBounds)
        {
            Debug.LogError("Não foi encontrado o Bip com renderers na cena aberta. Confirme que o modelo está na cena.");
            return;
        }

        ConfigurarBipSelecionado(selected);
    }

    internal static bool ConfigurarBipSelecionado(GameObject selected)
    {
        if (selected == null || !selected.scene.IsValid() || !selected.scene.isLoaded)
        {
            Debug.LogError("Selecione ou crie o Bip em uma cena aberta antes de configurá-lo.");
            return false;
        }

        if (selected.GetComponentInParent<TrainingDummy>() != null || selected.name == "Dummy")
        {
            Debug.LogError("PlayerMovement só pode ser configurado no Bip, não no Dummy.", selected);
            return false;
        }

        if (!TryGetRendererBounds(selected, out Bounds bounds))
        {
            Debug.LogError("O objeto selecionado não contém renderers com limites válidos.");
            return false;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar Bip");

        if (!Aula1AddBip.EnsurePlayerTagAndLayer(out int playerLayer))
        {
            Undo.CollapseUndoOperations(undoGroup);
            return false;
        }

        Undo.RecordObject(selected, "Configurar Bip");
        selected.tag = "Player";
        Aula1AddBip.SetLayerRecursively(selected.transform, playerLayer);

        CharacterController characterController = selected.GetComponent<CharacterController>();
        if (characterController == null)
        {
            characterController = Undo.AddComponent<CharacterController>(selected);
        }
        else
        {
            Undo.RecordObject(characterController, "Ajustar CharacterController do Bip");
        }

        Vector3 lossyScale = selected.transform.lossyScale;
        float scaleX = Mathf.Max(Mathf.Abs(lossyScale.x), 0.0001f);
        float scaleY = Mathf.Max(Mathf.Abs(lossyScale.y), 0.0001f);
        float scaleZ = Mathf.Max(Mathf.Abs(lossyScale.z), 0.0001f);
        float radius = Mathf.Max(bounds.size.x / scaleX, bounds.size.z / scaleZ) * 0.5f;
        float height = Mathf.Max(bounds.size.y / scaleY, radius * 2f);

        characterController.center = selected.transform.InverseTransformPoint(bounds.center);
        characterController.height = height;
        characterController.radius = radius;
        characterController.skinWidth = Mathf.Min(radius * 0.1f, 0.08f);
        EditorUtility.SetDirty(characterController);

        PlayerMovement movement = selected.GetComponent<PlayerMovement>();
        if (movement == null)
        {
            movement = Undo.AddComponent<PlayerMovement>(selected);
        }

        Undo.RecordObject(movement, "Configurar referências de movimento do Bip");
        if (movement.cam == null)
        {
            movement.cam = Camera.main;
        }

        if (movement.animator == null)
        {
            movement.animator = selected.GetComponentInChildren<Animator>(true);
        }

        EditorUtility.SetDirty(movement);
        bool cameraConfigured = Aula1CameraSetup.ConfigurarCameraParaBip(selected);
        EditorSceneManager.MarkSceneDirty(selected.scene);
        Undo.CollapseUndoOperations(undoGroup);
        if (!cameraConfigured)
        {
            return false;
        }

        Debug.Log("Bip configurado com CharacterController e PlayerMovement. Salve a cena para manter as alterações.", selected);
        return true;
    }

    private static GameObject FindBipInHierarchy(Scene scene, GameObject candidate)
    {
        while (candidate != null && candidate.scene == scene)
        {
            if (candidate.name == "Bip" && candidate.GetComponentInParent<TrainingDummy>() == null)
            {
                return candidate;
            }

            candidate = candidate.transform.parent != null
                ? candidate.transform.parent.gameObject
                : null;
        }

        return null;
    }

    [MenuItem(MenuPath)]
    private static void MontarGreybox()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de montar o greybox.");
            return;
        }

        Material grayMaterial = GetOrCreateGrayMaterial();

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Montar Greybox Aula 1");

        GameObject previousRoot = FindGeneratedRoot(scene);
        if (previousRoot != null)
        {
            Undo.DestroyObjectImmediate(previousRoot);
        }

        GameObject root = CreateGroup(RootName, null, Vector3.zero);

        GameObject village = CreateGroup("Zona1_Vila", root.transform, Vector3.zero);
        CreateCube("Chao_Vila", new Vector3(40f, 0.2f, 40f), new Vector3(0f, -0.1f, 0f), village.transform, grayMaterial);
        GameObject plaza = CreateCylinder(
            "Praca_Central",
            new Vector3(12f, 0.3f, 12f),
            new Vector3(0f, 0.15f, 0f),
            village.transform,
            grayMaterial);
        UseVisibleMeshAsCollider(plaza);

        GameObject corridor = CreateGroup("Corredor_Zona1_Zona2", root.transform, new Vector3(30f, 0f, 0f));
        CreateCube("Piso_Corredor", new Vector3(20f, 0.2f, 6f), new Vector3(0f, -0.1f, 0f), corridor.transform, grayMaterial);

        GameObject courtyard = CreateGroup("Zona2_Patio", root.transform, new Vector3(65f, 0f, 0f));
        CreateCube("Chao_Patio", new Vector3(50f, 0.2f, 30f), new Vector3(0f, -0.1f, 0f), courtyard.transform, grayMaterial);
        CreateCourtyardWalls(courtyard.transform, grayMaterial);
        CreateCrates(courtyard.transform, grayMaterial);

        GameObject gate = CreateGroup("Portao_Zona2_Zona3_6m", root.transform, new Vector3(90f, 0f, 0f));
        CreateGateFrame(gate.transform, grayMaterial);

        GameObject forge = CreateGroup("Zona3_Forja", root.transform, new Vector3(105f, 0f, 0f));
        CreateCylinder("Arena_Forja_30m", new Vector3(30f, 0.2f, 30f), new Vector3(0f, -0.1f, 0f), forge.transform, grayMaterial);
        CreatePillars(forge.transform, grayMaterial);
        CreateForgeLight(forge.transform);

        SetDirectionalLight(scene);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    [MenuItem(FixPlazaColliderMenuPath)]
    private static void CorrigirColisaoPracaCentral()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de corrigir a colisão da praça.");
            return;
        }

        GameObject root = FindGeneratedRoot(scene);
        Transform plaza = root != null
            ? root.transform.Find("Zona1_Vila/Praca_Central")
            : null;
        if (plaza == null)
        {
            Debug.LogError("Não foi encontrada a Praca_Central no greybox da cena aberta.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Corrigir colisão da Praça Central");

        if (!UseVisibleMeshAsCollider(plaza.gameObject))
        {
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("A colisão da Praça Central agora acompanha a malha visível.", plaza.gameObject);
    }

    private static Material GetOrCreateGrayMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material != null)
        {
            return material;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        if (shader == null)
        {
            throw new System.InvalidOperationException("Não foi encontrado um shader compatível para o material cinza.");
        }

        material = new Material(shader)
        {
            name = "Greybox_Cinza",
            color = new Color(0.55f, 0.55f, 0.55f, 1f)
        };
        AssetDatabase.CreateAsset(material, MaterialPath);
        AssetDatabase.SaveAssets();
        return material;
    }

    private static GameObject FindGeneratedRoot(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == RootName)
            {
                return root;
            }
        }

        return null;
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

    private static GameObject CreateGroup(string name, Transform parent, Vector3 localPosition)
    {
        GameObject group = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(group, "Criar " + name);

        if (parent != null)
        {
            Undo.SetTransformParent(group.transform, parent, "Agrupar " + name);
        }

        group.transform.localPosition = localPosition;
        return group;
    }

    private static void CreateCourtyardWalls(Transform parent, Material material)
    {
        CreateCube("Muro_Norte", new Vector3(50f, 3f, 0.3f), new Vector3(0f, 1.5f, 15f), parent, material);
        CreateCube("Muro_Sul", new Vector3(50f, 3f, 0.3f), new Vector3(0f, 1.5f, -15f), parent, material);
        CreateCube("Muro_Oeste_A", new Vector3(0.3f, 3f, 12f), new Vector3(-25f, 1.5f, -9f), parent, material);
        CreateCube("Muro_Oeste_B", new Vector3(0.3f, 3f, 12f), new Vector3(-25f, 1.5f, 9f), parent, material);
        CreateCube("Muro_Leste_A", new Vector3(0.3f, 3f, 12f), new Vector3(25f, 1.5f, -9f), parent, material);
        CreateCube("Muro_Leste_B", new Vector3(0.3f, 3f, 12f), new Vector3(25f, 1.5f, 9f), parent, material);
    }

    private static void CreateCrates(Transform parent, Material material)
    {
        Vector3[] positions =
        {
            new Vector3(-17f, 0.75f, -9f),
            new Vector3(-10f, 0.75f, -9f),
            new Vector3(-3f, 0.75f, -9f),
            new Vector3(4f, 0.75f, -9f),
            new Vector3(11f, 0.75f, -9f),
            new Vector3(18f, 0.75f, -9f),
            new Vector3(-15f, 0.75f, 9f),
            new Vector3(-5f, 0.75f, 9f),
            new Vector3(5f, 0.75f, 9f),
            new Vector3(15f, 0.75f, 9f)
        };

        for (int i = 0; i < positions.Length; i++)
        {
            CreateCube("Caixa_" + (i + 1).ToString("00"), Vector3.one * 1.5f, positions[i], parent, material);
        }
    }

    private static void CreateGateFrame(Transform parent, Material material)
    {
        CreateCube("Pilar_Esquerdo", new Vector3(0.3f, 3f, 0.3f), new Vector3(0f, 1.5f, -3.15f), parent, material);
        CreateCube("Pilar_Direito", new Vector3(0.3f, 3f, 0.3f), new Vector3(0f, 1.5f, 3.15f), parent, material);
        CreateCube("Viga_Superior", new Vector3(0.3f, 0.3f, 6.6f), new Vector3(0f, 2.85f, 0f), parent, material);
    }

    private static void CreatePillars(Transform parent, Material material)
    {
        Vector3[] positions =
        {
            new Vector3(-8f, 2.5f, -8f),
            new Vector3(-8f, 2.5f, 8f),
            new Vector3(8f, 2.5f, -8f),
            new Vector3(8f, 2.5f, 8f)
        };

        for (int i = 0; i < positions.Length; i++)
        {
            CreateCylinder("Pilar_Forja_0" + (i + 1), new Vector3(2f, 5f, 2f), positions[i], parent, material);
        }
    }

    private static void CreateForgeLight(Transform parent)
    {
        GameObject lightObject = new GameObject("Luz_Vermelha_Forja");
        Undo.RegisterCreatedObjectUndo(lightObject, "Criar luz vermelha da Forja");
        Undo.SetTransformParent(lightObject.transform, parent, "Agrupar luz da Forja");
        lightObject.transform.localPosition = new Vector3(0f, 4f, 0f);

        Light pointLight = Undo.AddComponent<Light>(lightObject);
        pointLight.type = LightType.Point;
        pointLight.color = new Color(1f, 0.1f, 0.1f, 1f);
        pointLight.intensity = 5f;
        pointLight.range = 20f;
        pointLight.shadows = LightShadows.None;
    }

    private static void SetDirectionalLight(Scene scene)
    {
        Light directionalLight = null;
        foreach (Light light in Resources.FindObjectsOfTypeAll<Light>())
        {
            if (light.gameObject.scene == scene && light.type == LightType.Directional)
            {
                directionalLight = light;
                break;
            }
        }

        if (directionalLight == null)
        {
            GameObject lightObject = new GameObject("Directional Light");
            Undo.RegisterCreatedObjectUndo(lightObject, "Criar luz direcional");
            directionalLight = Undo.AddComponent<Light>(lightObject);
            directionalLight.type = LightType.Directional;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }
        else
        {
            Undo.RecordObject(directionalLight, "Ajustar luz direcional");
        }

        directionalLight.color = new Color(0.65f, 0.78f, 1f, 1f);
        EditorUtility.SetDirty(directionalLight);
    }

    private static void CreateCube(string name, Vector3 size, Vector3 localPosition, Transform parent, Material material)
    {
        CreatePrimitive(name, PrimitiveType.Cube, size, localPosition, parent, material);
    }

    private static GameObject CreateCylinder(string name, Vector3 size, Vector3 localPosition, Transform parent, Material material)
    {
        return CreatePrimitive(name, PrimitiveType.Cylinder, size, localPosition, parent, material);
    }

    private static GameObject CreatePrimitive(string name, PrimitiveType type, Vector3 size, Vector3 localPosition, Transform parent, Material material)
    {
        GameObject primitive = GameObject.CreatePrimitive(type);
        Undo.RegisterCreatedObjectUndo(primitive, "Criar " + name);
        Undo.SetTransformParent(primitive.transform, parent, "Agrupar " + name);
        primitive.name = name;
        primitive.transform.localPosition = localPosition;
        primitive.transform.localScale = type == PrimitiveType.Cylinder
            ? new Vector3(size.x, size.y * 0.5f, size.z)
            : size;
        primitive.GetComponent<Renderer>().sharedMaterial = material;
        return primitive;
    }

    private static bool UseVisibleMeshAsCollider(GameObject target)
    {
        MeshFilter meshFilter = target.GetComponent<MeshFilter>();
        if (meshFilter == null || meshFilter.sharedMesh == null)
        {
            Debug.LogError("A Praça Central precisa de uma malha visível para configurar a colisão.", target);
            return false;
        }

        foreach (Collider existingCollider in target.GetComponents<Collider>())
        {
            if (!(existingCollider is MeshCollider))
            {
                Undo.DestroyObjectImmediate(existingCollider);
            }
        }

        MeshCollider meshCollider = target.GetComponent<MeshCollider>();
        if (meshCollider == null)
        {
            meshCollider = Undo.AddComponent<MeshCollider>(target);
        }
        else
        {
            Undo.RecordObject(meshCollider, "Ajustar colisão da Praça Central");
        }

        meshCollider.sharedMesh = meshFilter.sharedMesh;
        meshCollider.convex = false;
        EditorUtility.SetDirty(meshCollider);
        return true;
    }
}
