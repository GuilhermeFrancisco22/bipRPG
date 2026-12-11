using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Aula4ArenaGateSetup
{
    private const string GreyboxRootName = "Greybox_Aula1_Generated";
    private const string PatioName = "Zona2_Patio";
    private const string GateName = "Portao_Zona2_Zona3_6m";
    private const string LeftPivotName = "Porta_Esquerda_Pivot";
    private const string RightPivotName = "Porta_Direita_Pivot";
    private const string LeftDoorName = "Porta_Esquerda";
    private const string RightDoorName = "Porta_Direita";
    private const string OpeningBlockerName = "Bloqueador_Invisivel_Portao";

    [MenuItem("BipRPG/Aula 4/Configurar Portão da Arena")]
    private static void ConfigurarPortaoDaArena()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Abra a cena da arena e saia do Play Mode antes de configurar o portão.");
            return;
        }

        Transform greybox = FindSceneTransform(scene, GreyboxRootName);
        Transform gate = greybox != null ? greybox.Find(GateName) : null;
        Transform patio = greybox != null ? greybox.Find(PatioName) : null;
        if (gate == null || patio == null)
        {
            Debug.LogError("Não foram encontrados o Portao_Zona2_Zona3_6m e o Zona2_Patio no greybox.");
            return;
        }

        Health[] sentinels = FindPatioSentinels(patio);
        if (sentinels.Length == 0)
        {
            Debug.LogError("Nenhuma Sentinela com Health e IA foi encontrada no Zona2_Patio.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar portão da Arena");

        Material doorMaterial = FindGateMaterial(gate);
        Transform leftPivot = GetOrCreatePivot(
            gate,
            LeftPivotName,
            new Vector3(0f, 1.35f, -3f));
        Transform rightPivot = GetOrCreatePivot(
            gate,
            RightPivotName,
            new Vector3(0f, 1.35f, 3f));
        Transform leftDoor = GetOrCreateDoor(
            leftPivot,
            LeftDoorName,
            new Vector3(0f, 0f, 1.5f),
            doorMaterial);
        Transform rightDoor = GetOrCreateDoor(
            rightPivot,
            RightDoorName,
            new Vector3(0f, 0f, -1.5f),
            doorMaterial);
        BoxCollider openingBlocker = GetOrCreateOpeningBlocker(gate);

        ArenaGateController controller = gate.GetComponent<ArenaGateController>();
        if (controller == null)
        {
            controller = Undo.AddComponent<ArenaGateController>(gate.gameObject);
        }

        Undo.RecordObject(controller, "Vincular controle do portão da Arena");
        controller.leftDoor = leftPivot;
        controller.rightDoor = rightPivot;
        controller.sentinels = sentinels;
        List<Collider> blockers = new List<Collider>(
            FindInvisibleWallColliders(scene, gate, leftDoor, rightDoor));
        if (!blockers.Contains(openingBlocker))
        {
            blockers.Add(openingBlocker);
        }
        controller.blockers = blockers.ToArray();

        EditorUtility.SetDirty(leftPivot);
        EditorUtility.SetDirty(rightPivot);
        EditorUtility.SetDirty(leftDoor);
        EditorUtility.SetDirty(rightDoor);
        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log(
            "Portão de duas portas configurado para abrir após a derrota de " +
            sentinels.Length + " Sentinela(s).",
            controller);
    }

    private static Transform FindSceneTransform(Scene scene, string targetName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                if (item.name == targetName)
                {
                    return item;
                }
            }
        }

        return null;
    }

    private static Health[] FindPatioSentinels(Transform patio)
    {
        List<Health> sentinels = new List<Health>();
        foreach (Health health in patio.GetComponentsInChildren<Health>(true))
        {
            if (health.GetComponent<GuardAI>() != null ||
                health.GetComponent<SentinelAI>() != null)
            {
                sentinels.Add(health);
            }
        }

        return sentinels.ToArray();
    }

    private static Material FindGateMaterial(Transform gate)
    {
        Renderer[] renderers = gate.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            if (renderer.sharedMaterial != null)
            {
                return renderer.sharedMaterial;
            }
        }

        return null;
    }

    private static Transform GetOrCreatePivot(Transform parent, string objectName, Vector3 localPosition)
    {
        Transform pivot = parent.Find(objectName);
        if (pivot == null)
        {
            GameObject created = new GameObject(objectName);
            Undo.RegisterCreatedObjectUndo(created, "Criar " + objectName);
            Undo.SetTransformParent(created.transform, parent, "Organizar " + objectName);
            pivot = created.transform;
        }

        Undo.RecordObject(pivot, "Posicionar " + objectName);
        pivot.localPosition = localPosition;
        pivot.localRotation = Quaternion.identity;
        pivot.localScale = Vector3.one;
        return pivot;
    }

    private static Transform GetOrCreateDoor(
        Transform parent,
        string objectName,
        Vector3 localPosition,
        Material material)
    {
        Transform door = parent.Find(objectName);
        if (door == null)
        {
            GameObject created = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Undo.RegisterCreatedObjectUndo(created, "Criar " + objectName);
            Undo.SetTransformParent(created.transform, parent, "Organizar " + objectName);
            door = created.transform;
        }

        Undo.RecordObject(door, "Configurar " + objectName);
        door.localPosition = localPosition;
        door.localRotation = Quaternion.identity;
        door.localScale = new Vector3(0.25f, 2.7f, 3f);

        BoxCollider doorCollider = door.GetComponent<BoxCollider>();
        if (doorCollider == null)
        {
            doorCollider = Undo.AddComponent<BoxCollider>(door.gameObject);
        }

        Undo.RecordObject(doorCollider, "Configurar colisão de " + objectName);
        doorCollider.center = Vector3.zero;
        doorCollider.size = Vector3.one;

        Renderer doorRenderer = door.GetComponent<Renderer>();
        if (doorRenderer != null && material != null)
        {
            Undo.RecordObject(doorRenderer, "Aplicar material em " + objectName);
            doorRenderer.sharedMaterial = material;
        }

        return door;
    }

    private static BoxCollider GetOrCreateOpeningBlocker(Transform gate)
    {
        Transform blockerTransform = gate.Find(OpeningBlockerName);
        GameObject blockerObject;
        if (blockerTransform == null)
        {
            blockerObject = new GameObject(OpeningBlockerName);
            Undo.RegisterCreatedObjectUndo(blockerObject, "Criar bloqueador temporário do portão");
            Undo.SetTransformParent(blockerObject.transform, gate, "Anexar bloqueador ao portão");
            blockerTransform = blockerObject.transform;
        }
        else
        {
            blockerObject = blockerTransform.gameObject;
        }

        Undo.RecordObject(blockerTransform, "Posicionar bloqueador temporário do portão");
        blockerTransform.localPosition = Vector3.zero;
        blockerTransform.localRotation = Quaternion.identity;
        blockerTransform.localScale = Vector3.one;

        BoxCollider blocker = blockerObject.GetComponent<BoxCollider>();
        if (blocker == null)
        {
            blocker = Undo.AddComponent<BoxCollider>(blockerObject);
        }

        Undo.RecordObject(blocker, "Configurar bloqueador temporário do portão");
        blocker.center = new Vector3(0f, 1.35f, 0f);
        blocker.size = new Vector3(0.3f, 2.7f, 6f);
        blocker.isTrigger = false;
        blocker.enabled = true;
        EditorUtility.SetDirty(blocker);
        return blocker;
    }

    private static Collider[] FindInvisibleWallColliders(
        Scene scene,
        Transform gate,
        Transform leftDoor,
        Transform rightDoor)
    {
        List<Collider> blockers = new List<Collider>();
        foreach (Collider collider in Resources.FindObjectsOfTypeAll<Collider>())
        {
            if (collider == null ||
                collider.gameObject.scene != scene ||
                !collider.enabled ||
                collider.isTrigger ||
                collider.transform == leftDoor ||
                collider.transform == rightDoor)
            {
                continue;
            }

            Bounds localBounds = TransformBoundsToLocal(collider.bounds, gate);
            Vector3 localCenter = localBounds.center;
            Vector3 size = localBounds.size;
            bool spansOpening =
                Mathf.Abs(localCenter.x) <= 0.75f &&
                Mathf.Abs(localCenter.y - 1.35f) <= 0.9f &&
                Mathf.Abs(localCenter.z) <= 0.75f &&
                size.x <= 2f &&
                size.y >= 1.5f &&
                size.z >= 4f;
            if (spansOpening)
            {
                blockers.Add(collider);
            }
        }

        return blockers.ToArray();
    }

    private static Bounds TransformBoundsToLocal(Bounds worldBounds, Transform target)
    {
        Vector3 min = worldBounds.min;
        Vector3 max = worldBounds.max;
        Bounds localBounds = new Bounds(
            target.InverseTransformPoint(new Vector3(min.x, min.y, min.z)),
            Vector3.zero);

        for (int corner = 1; corner < 8; corner++)
        {
            Vector3 worldCorner = new Vector3(
                (corner & 1) == 0 ? min.x : max.x,
                (corner & 2) == 0 ? min.y : max.y,
                (corner & 4) == 0 ? min.z : max.z);
            localBounds.Encapsulate(target.InverseTransformPoint(worldCorner));
        }

        return localBounds;
    }

}
