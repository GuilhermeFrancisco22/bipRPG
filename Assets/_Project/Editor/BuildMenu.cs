using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildMenu
{
    private const string BuildDirectoryName = "BIP_Beta_0.9";
    private const string ExecutableName = "BIP.exe";

    private static readonly string[] ScenePaths =
    {
        "Assets/_Project/Scenes/MainMenu.unity",
        "Assets/Scenes/SampleScene.unity"
    };

    [MenuItem("BipRPG/Build/Beta Windows")]
    private static void BuildBetaWindows()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Saia do Play Mode antes de gerar o build Beta Windows.");
            return;
        }

        if (!EditorSceneManager.SaveOpenScenes())
        {
            Debug.LogError("Build cancelado: nao foi possivel salvar todas as cenas abertas.");
            return;
        }

        if (!ValidateScenes())
        {
            return;
        }

        ConfigureBuildSettingsScenes();

        PlayerSettings.productName = "BIP – A Última Centelha";
        PlayerSettings.bundleVersion = "0.9.0-beta";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string outputDirectory = Path.Combine(projectRoot, "Builds", BuildDirectoryName);
        string outputPath = Path.Combine(outputDirectory, ExecutableName);
        Directory.CreateDirectory(outputDirectory);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = ScenePaths,
            locationPathName = outputPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        double startedAt = EditorApplication.timeSinceStartup;
        BuildReport report = BuildPipeline.BuildPlayer(options);
        double elapsedSeconds = EditorApplication.timeSinceStartup - startedAt;
        BuildSummary summary = report.summary;
        string size = FormatBytes(summary.totalSize);

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log(
                "Build Beta Windows concluído com sucesso.\n" +
                "Destino: " + outputPath + "\n" +
                "Tempo: " + elapsedSeconds.ToString("0.00") + " s\n" +
                "Tamanho: " + size);
            return;
        }

        Debug.LogError(
            "Build Beta Windows não concluído (" + summary.result + ").\n" +
            "Tempo: " + elapsedSeconds.ToString("0.00") + " s\n" +
            "Tamanho gerado: " + size);
    }

    [MenuItem("BipRPG/Build/Beta Windows", true)]
    private static bool CanBuildBetaWindows()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    private static bool ValidateScenes()
    {
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        foreach (string scenePath in ScenePaths)
        {
            string absolutePath = Path.Combine(projectRoot, scenePath);
            if (!File.Exists(absolutePath))
            {
                Debug.LogError(
                    "Build cancelado: a cena obrigatória não existe: " + scenePath);
                return false;
            }
        }

        return true;
    }

    private static void ConfigureBuildSettingsScenes()
    {
        EditorBuildSettingsScene[] buildScenes = new EditorBuildSettingsScene[ScenePaths.Length];
        for (int index = 0; index < ScenePaths.Length; index++)
        {
            buildScenes[index] = new EditorBuildSettingsScene(ScenePaths[index], true);
        }

        EditorBuildSettings.scenes = buildScenes;
    }

    private static string FormatBytes(ulong bytes)
    {
        string[] units = { "B", "KB", "MB", "GB" };
        double size = bytes;
        int unitIndex = 0;

        while (size >= 1024d && unitIndex < units.Length - 1)
        {
            size /= 1024d;
            unitIndex++;
        }

        return size.ToString("0.##") + " " + units[unitIndex];
    }
}
