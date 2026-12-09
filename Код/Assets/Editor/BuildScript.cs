using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Збірка з командного рядка:
// Unity.exe -batchmode -quit -projectPath RiskArena -executeMethod BuildScript.Build
public static class BuildScript
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Risk Arena/Створити сцену Main")]
    public static void EnsureScene()
    {
        if (!File.Exists(ScenePath))
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera");
            cam.tag = "MainCamera";
            var c = cam.AddComponent<Camera>();
            c.orthographic = true;
            c.orthographicSize = 4.3f;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.06f, 0.08f, 0.11f);
            cam.transform.position = new Vector3(0, 0.3f, -10);
            cam.AddComponent<AudioListener>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    [MenuItem("Risk Arena/Зібрати Windows")]
    public static void Build()
    {
        EnsureScene();
        PlayerSettings.productName = "Critical Risk";
        PlayerSettings.companyName = "Univer";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;

        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Build/CriticalRisk.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("[Build] result: " + report.summary.result + ", errors: " + report.summary.totalErrors + ", size: " + report.summary.totalSize);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
