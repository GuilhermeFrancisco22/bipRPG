using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Aula1CameraSetup
{
    private const string MenuPath = "BipRPG/Aula 1/Vincular câmera ao Bip";

    [MenuItem(MenuPath)]
    private static void VincularCameraAoBip()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de vincular a câmera ao Bip.");
            return;
        }

        GameObject bip = FindBip(scene);
        if (bip == null)
        {
            Debug.LogError("Não foi encontrado um objeto chamado Bip na cena aberta.");
            return;
        }

        ConfigurarCameraParaBip(bip);
    }

    internal static bool ConfigurarCameraParaBip(GameObject bip)
    {
        if (bip == null || !bip.scene.IsValid() || !bip.scene.isLoaded)
        {
            Debug.LogError("Selecione ou crie o Bip em uma cena aberta antes de configurar a câmera.");
            return false;
        }

        Scene scene = bip.scene;
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Vincular câmera ao Bip");

        Camera outputCamera = FindOutputCamera(scene);
        if (outputCamera == null)
        {
            outputCamera = CreateOutputCamera(scene);
        }

        if (!outputCamera.enabled)
        {
            Undo.RecordObject(outputCamera, "Ativar câmera de saída");
            outputCamera.enabled = true;
        }

        if (!HasActiveAudioListener(scene))
        {
            Undo.AddComponent<AudioListener>(outputCamera.gameObject);
        }

        if (outputCamera.gameObject.tag != "MainCamera")
        {
            Undo.RecordObject(outputCamera.gameObject, "Definir câmera principal");
            outputCamera.gameObject.tag = "MainCamera";
        }

        CinemachineBrain brain = outputCamera.GetComponent<CinemachineBrain>();
        if (brain == null)
        {
            brain = Undo.AddComponent<CinemachineBrain>(outputCamera.gameObject);
        }
        else if (!brain.enabled)
        {
            Undo.RecordObject(brain, "Ativar Cinemachine Brain");
            brain.enabled = true;
        }

        CinemachineCamera virtualCamera = FindCinemachineCamera(scene);
        if (virtualCamera == null)
        {
            virtualCamera = CreateFreeLookCamera(scene);
        }

        Undo.RecordObject(virtualCamera, "Vincular Cinemachine ao Bip");
        virtualCamera.Follow = bip.transform;
        virtualCamera.LookAt = bip.transform;
        virtualCamera.Lens = LensSettings.FromCamera(outputCamera);
        virtualCamera.Priority = 100;
        EnsureOrbitComponents(virtualCamera, GetTargetOffset(bip));
        EnsureDeoccluder(virtualCamera);
        EditorUtility.SetDirty(virtualCamera);

        PlayerMovement movement = bip.GetComponent<PlayerMovement>();
        if (movement != null && movement.cam != outputCamera)
        {
            Undo.RecordObject(movement, "Usar câmera principal no movimento do Bip");
            movement.cam = outputCamera;
            EditorUtility.SetDirty(movement);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Câmera configurada para orbitar com o mouse; o movimento WASD acompanha a direção da câmera.", bip);
        return true;
    }

    internal static GameObject FindBip(Scene scene)
    {
        foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (candidate.scene == scene && candidate.name == "Bip")
            {
                return candidate;
            }
        }

        return null;
    }

    private static Camera FindOutputCamera(Scene scene)
    {
        Camera mainCamera = Camera.main;
        if (mainCamera != null && mainCamera.gameObject.scene == scene)
        {
            return mainCamera;
        }

        Camera fallback = null;
        foreach (Camera candidate in Resources.FindObjectsOfTypeAll<Camera>())
        {
            if (candidate.gameObject.scene != scene || !candidate.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (candidate.gameObject.name == "Main Camera")
            {
                return candidate;
            }

            if (fallback == null)
            {
                fallback = candidate;
            }
        }

        return fallback;
    }

    private static Camera CreateOutputCamera(Scene scene)
    {
        GameObject cameraObject = new GameObject("Main Camera");
        Undo.RegisterCreatedObjectUndo(cameraObject, "Criar câmera de saída");
        SceneManager.MoveGameObjectToScene(cameraObject, scene);
        GameObjectUtility.EnsureUniqueNameForSibling(cameraObject);

        return Undo.AddComponent<Camera>(cameraObject);
    }

    private static bool HasActiveAudioListener(Scene scene)
    {
        foreach (AudioListener listener in Resources.FindObjectsOfTypeAll<AudioListener>())
        {
            if (listener.gameObject.scene == scene && listener.isActiveAndEnabled)
            {
                return true;
            }
        }

        return false;
    }

    private static CinemachineCamera FindCinemachineCamera(Scene scene)
    {
        CinemachineCamera fallback = null;
        foreach (CinemachineCamera candidate in Resources.FindObjectsOfTypeAll<CinemachineCamera>())
        {
            if (candidate.gameObject.scene != scene || !candidate.isActiveAndEnabled)
            {
                continue;
            }

            if (candidate.gameObject.name == "FreeLook Camera")
            {
                return candidate;
            }

            if (fallback == null)
            {
                fallback = candidate;
            }
        }

        return fallback;
    }

    private static CinemachineCamera CreateFreeLookCamera(Scene scene)
    {
        GameObject cameraObject = new GameObject("FreeLook Camera");
        Undo.RegisterCreatedObjectUndo(cameraObject, "Criar câmera FreeLook");
        SceneManager.MoveGameObjectToScene(cameraObject, scene);
        GameObjectUtility.EnsureUniqueNameForSibling(cameraObject);

        CinemachineCamera virtualCamera = Undo.AddComponent<CinemachineCamera>(cameraObject);
        return virtualCamera;
    }

    private static void EnsureOrbitComponents(
        CinemachineCamera virtualCamera,
        Vector3 targetOffset)
    {
        CinemachineFollow fixedFollow = virtualCamera.GetComponent<CinemachineFollow>();
        if (fixedFollow != null)
        {
            Undo.DestroyObjectImmediate(fixedFollow);
        }

        CinemachineOrbitalFollow orbitalFollow =
            virtualCamera.GetComponent<CinemachineOrbitalFollow>();
        if (orbitalFollow == null)
        {
            orbitalFollow = Undo.AddComponent<CinemachineOrbitalFollow>(virtualCamera.gameObject);
        }

        Undo.RecordObject(orbitalFollow, "Configurar órbita da câmera");
        orbitalFollow.TargetOffset = targetOffset;
        orbitalFollow.Radius = 6f;
        orbitalFollow.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
        TrackerSettings trackerSettings = orbitalFollow.TrackerSettings;
        trackerSettings.BindingMode = BindingMode.WorldSpace;
        trackerSettings.PositionDamping = Vector3.one * 0.15f;
        orbitalFollow.TrackerSettings = trackerSettings;

        InputAxis horizontalAxis = orbitalFollow.HorizontalAxis;
        horizontalAxis.Range = new Vector2(-180f, 180f);
        horizontalAxis.Wrap = true;
        horizontalAxis.Center = 0f;
        horizontalAxis.Value = 0f;
        horizontalAxis.Recentering.Enabled = false;
        orbitalFollow.HorizontalAxis = horizontalAxis;

        InputAxis verticalAxis = orbitalFollow.VerticalAxis;
        verticalAxis.Range = new Vector2(20f, 20f);
        verticalAxis.Wrap = false;
        verticalAxis.Center = 20f;
        verticalAxis.Value = 20f;
        verticalAxis.Recentering.Enabled = false;
        orbitalFollow.VerticalAxis = verticalAxis;

        InputAxis radialAxis = orbitalFollow.RadialAxis;
        radialAxis.Range = Vector2.one;
        radialAxis.Center = 1f;
        radialAxis.Value = 1f;
        radialAxis.Wrap = false;
        orbitalFollow.RadialAxis = radialAxis;
        EditorUtility.SetDirty(orbitalFollow);

        CinemachineRotationComposer composer =
            virtualCamera.GetComponent<CinemachineRotationComposer>();
        if (composer == null)
        {
            composer = Undo.AddComponent<CinemachineRotationComposer>(virtualCamera.gameObject);
        }

        Undo.RecordObject(composer, "Enquadrar o Bip na câmera");
        composer.TargetOffset = targetOffset;
        EditorUtility.SetDirty(composer);

        CinemachinePanTilt panTilt = virtualCamera.GetComponent<CinemachinePanTilt>();
        if (panTilt != null && panTilt.enabled)
        {
            Undo.RecordObject(panTilt, "Evitar controle duplicado da órbita");
            panTilt.enabled = false;
            EditorUtility.SetDirty(panTilt);
        }

        PlayerCameraOrbit cameraOrbit = virtualCamera.GetComponent<PlayerCameraOrbit>();
        if (cameraOrbit == null)
        {
            cameraOrbit = Undo.AddComponent<PlayerCameraOrbit>(virtualCamera.gameObject);
        }

        Undo.RecordObject(cameraOrbit, "Configurar controle da câmera pelo mouse");
        cameraOrbit.orbitalFollow = orbitalFollow;
        cameraOrbit.lockCursor = true;
        cameraOrbit.mouseSensitivity = 0.12f;
        cameraOrbit.stickSensitivity = 180f;
        cameraOrbit.enabled = true;
        EditorUtility.SetDirty(cameraOrbit);

        CinemachineInputAxisController inputController =
            virtualCamera.GetComponent<CinemachineInputAxisController>();
        if (inputController != null && inputController.enabled)
        {
            Undo.RecordObject(inputController, "Evitar controle duplicado da câmera");
            inputController.enabled = false;
            EditorUtility.SetDirty(inputController);
        }
    }

    private static void EnsureDeoccluder(CinemachineCamera virtualCamera)
    {
        CinemachineDeoccluder deoccluder = virtualCamera.GetComponent<CinemachineDeoccluder>();
        if (deoccluder == null)
        {
            deoccluder = Undo.AddComponent<CinemachineDeoccluder>(virtualCamera.gameObject);
            Undo.RecordObject(deoccluder, "Configurar proteção contra oclusão");
            deoccluder.AvoidObstacles.Enabled = true;
        }

        if (deoccluder.IgnoreTag != "Player" || !deoccluder.enabled)
        {
            Undo.RecordObject(deoccluder, "Ignorar o Bip na oclusão da câmera");
            deoccluder.IgnoreTag = "Player";
            deoccluder.enabled = true;
        }
    }

    private static Vector3 GetTargetOffset(GameObject target)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        bool hasBounds = false;
        Bounds bounds = default;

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

        return hasBounds
            ? target.transform.InverseTransformPoint(bounds.center)
            : Vector3.up;
    }
}
