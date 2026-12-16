using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Aula1AddBip
{
    private const string MenuPath = "BipRPG/Aula 1/Adicionar Bip";
    private const string ModelPath = "Assets/_Project/Art/Characters/Bip.glb";
    private const string GreyboxRootName = "Greybox_Aula1_Generated";

    [MenuItem(MenuPath)]
    private static void AddBipToScene()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de adicionar o Bip.");
            return;
        }

        GameObject existingBip = Aula1CameraSetup.FindBip(scene);
        if (existingBip != null)
        {
            if (!Aula1Setup.ConfigurarBipSelecionado(existingBip))
            {
                return;
            }

            Selection.activeGameObject = existingBip;
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log(
                "O Bip já existia; movimento e câmera foram reparados sem substituir seus componentes de vida e combate.",
                existingBip);
            return;
        }

        if (!UseGltfImporter(ModelPath, "Bip.glb"))
        {
            return;
        }

        AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceSynchronousImport);
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null)
        {
            Debug.LogError("O Bip.glb ainda não foi importado. Aguarde o glTFast terminar de importar o modelo.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Adicionar Bip à cena");

        GameObject bip = PrefabUtility.InstantiatePrefab(model, scene) as GameObject;
        if (bip == null)
        {
            Debug.LogError("Não foi possível instanciar o Bip.glb na cena.");
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        Undo.RegisterCreatedObjectUndo(bip, "Adicionar Bip");
        Undo.RecordObject(bip, "Configurar tag do Bip");
        Undo.RecordObject(bip.transform, "Posicionar Bip");
        bip.name = "Bip";
        bip.tag = "Player";
        if (!TryGetSpawnPosition(scene, bip, out Vector3 spawnPosition))
        {
            Debug.LogError("Não foi possível encontrar a Praca_Central e os limites do Bip para posicioná-lo.");
            Undo.DestroyObjectImmediate(bip);
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        bip.transform.position = spawnPosition;
        Undo.AddComponent<HelloBip>(bip);

        if (!Aula1Setup.ConfigurarBipSelecionado(bip))
        {
            Undo.DestroyObjectImmediate(bip);
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root != bip && root.name == "Bip")
            {
                Undo.DestroyObjectImmediate(root);
            }
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("O Bip foi adicionado sobre a Praca_Central com movimento e câmera fixa atrás dele.", bip);
    }

    internal static bool UseGltfImporter(string modelPath, string modelName)
    {
        Type gltfImporterType = null;
        Type[] availableImporters = AssetDatabase.GetAvailableImporters(modelPath);
        foreach (Type importerType in availableImporters)
        {
            if (importerType.FullName == "GLTFast.Editor.GltfImporter")
            {
                gltfImporterType = importerType;
                break;
            }
        }

        if (gltfImporterType == null)
        {
            Debug.LogError("O glTFast não disponibilizou seu importador para " + modelName + ". Importadores encontrados: " +
                string.Join(", ", Array.ConvertAll(availableImporters, importer => importer.FullName)));
            return false;
        }

        if (AssetDatabase.GetImporterOverride(modelPath) != gltfImporterType)
        {
            MethodInfo setImporterOverride = typeof(AssetDatabase).GetMethod(
                "SetImporterOverride",
                BindingFlags.Public | BindingFlags.Static);
            if (setImporterOverride == null || !setImporterOverride.IsGenericMethodDefinition)
            {
                Debug.LogError("A API do Unity para selecionar o importador GLB não está disponível.");
                return false;
            }

            setImporterOverride.MakeGenericMethod(gltfImporterType).Invoke(null, new object[] { modelPath });
        }

        return true;
    }

    internal static bool EnsurePlayerTagAndLayer(out int playerLayer)
    {
        playerLayer = -1;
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

        bool hasPlayerTag = false;
        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == "Player")
            {
                hasPlayerTag = true;
                break;
            }
        }

        int availableLayer = -1;
        for (int i = 8; i < layers.arraySize; i++)
        {
            string layerName = layers.GetArrayElementAtIndex(i).stringValue;
            if (layerName == "Player")
            {
                playerLayer = i;
                break;
            }

            if (availableLayer < 0 && string.IsNullOrEmpty(layerName))
            {
                availableLayer = i;
            }
        }

        bool hasPlayerLayer = playerLayer >= 0;
        if (!hasPlayerLayer && availableLayer < 0)
        {
            Debug.LogError("Não há uma camada de usuário disponível para criar a camada Player.");
            return false;
        }

        if (!hasPlayerTag || !hasPlayerLayer)
        {
            Undo.RecordObject(tagManagerAsset, "Criar tag e camada Player");

            if (!hasPlayerTag)
            {
                int tagIndex = tags.arraySize;
                tags.InsertArrayElementAtIndex(tagIndex);
                tags.GetArrayElementAtIndex(tagIndex).stringValue = "Player";
            }

            if (!hasPlayerLayer)
            {
                playerLayer = availableLayer;
                layers.GetArrayElementAtIndex(playerLayer).stringValue = "Player";
            }

            tagManager.ApplyModifiedProperties();
            EditorUtility.SetDirty(tagManagerAsset);
            AssetDatabase.SaveAssetIfDirty(tagManagerAsset);
        }

        return true;
    }

    private static bool TryGetSpawnPosition(Scene scene, GameObject bip, out Vector3 spawnPosition)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name != GreyboxRootName)
            {
                continue;
            }

            Transform village = root.transform.Find("Zona1_Vila");
            Transform plaza = village != null ? village.Find("Praca_Central") : null;
            if (plaza == null)
            {
                continue;
            }

            Collider plazaCollider = plaza.GetComponent<Collider>();
            Renderer plazaRenderer = plaza.GetComponent<Renderer>();
            if (plazaCollider == null && plazaRenderer == null)
            {
                continue;
            }

            Renderer[] renderers = bip.GetComponentsInChildren<Renderer>(true);
            bool hasBounds = false;
            Bounds modelBounds = default;
            foreach (Renderer renderer in renderers)
            {
                if (renderer.bounds.size.sqrMagnitude <= 0.0001f)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    modelBounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    modelBounds.Encapsulate(renderer.bounds);
                }
            }

            if (!hasBounds)
            {
                continue;
            }

            float plazaTop = plazaCollider != null
                ? plazaCollider.bounds.max.y
                : plazaRenderer.bounds.max.y;
            Vector3 offset = new Vector3(
                plaza.position.x - modelBounds.center.x,
                plazaTop - modelBounds.min.y,
                plaza.position.z - modelBounds.center.z);
            spawnPosition = bip.transform.position + offset;
            return true;
        }

        spawnPosition = Vector3.zero;
        return false;
    }

    internal static void SetLayerRecursively(Transform current, int layer)
    {
        Undo.RecordObject(current.gameObject, "Definir camada Player");
        current.gameObject.layer = layer;
        foreach (Transform child in current)
        {
            SetLayerRecursively(child, layer);
        }
    }
}
