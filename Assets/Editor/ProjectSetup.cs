using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class ProjectSetup
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string GameName = "KBTU-Outbreak";

    static ProjectSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (!Application.isBatchMode && !File.Exists(ScenePath)) CreateScene();
        };
    }

    [MenuItem("KBTU/Create Main Scene")]
    public static void CreateScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 6.5f;
            cam.backgroundColor = new Color(0.06f, 0.06f, 0.07f);
            cam.clearFlags = CameraClearFlags.SolidColor;
        }
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Debug.Log("KBTU: SCENE_OK");
    }

    [MenuItem("KBTU/Export Clean Sliced Sprites")]
    public static void ExportSprites()
    {
        int count = Sheets.ExportCleanPngs("Assets/Resources/Sprites");
        AssetDatabase.Refresh();
        Debug.Log("KBTU: EXPORT_OK=" + count);
    }

    [MenuItem("KBTU/Validate Maps")]
    public static void ValidateMaps()
    {
        Debug.Log("Maps: " + Areas.Validate());
    }

    [MenuItem("KBTU/Build/Windows (.exe)")]
    public static void BuildWindows()
    {
        Build(BuildTarget.StandaloneWindows64, "Builds/Windows/" + GameName + ".exe");
    }

    [MenuItem("KBTU/Build/macOS (.app)")]
    public static void BuildMac()
    {
        Build(BuildTarget.StandaloneOSX, "Builds/Mac/" + GameName + ".app");
    }

    static void Build(BuildTarget target, string path)
    {
        if (!File.Exists(ScenePath)) CreateScene();

        BuildPlayerOptions options = new BuildPlayerOptions();
        options.scenes = new[] { ScenePath };
        options.locationPathName = path;
        options.target = target;
        options.options = BuildOptions.None;

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log("KBTU: BUILD_OK " + path + " (версия " + PlayerSettings.bundleVersion + ")");
        }
        else
        {
            Debug.LogError("KBTU: BUILD_FAILED " + report.summary.result);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }

    public static void VerifyAndSetup()
    {
        CreateScene();
        int count = Sheets.ExportCleanPngs("Assets/Resources/Sprites");
        Debug.Log("KBTU: EXPORT_OK=" + count);
        AssetDatabase.Refresh();
        string result = Areas.Validate();
        Debug.Log("Maps: " + result);
        if (result != "OK")
        {
            Debug.LogError("Map validation failed:\n" + result);
            EditorApplication.Exit(1);
            return;
        }
        Debug.Log("KBTU: VERIFY_OK");
    }
}
