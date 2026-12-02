using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu: Redline → Setup Level 2 House Scene
/// </summary>
public static class Level2HouseSetup
{
    public const string ScenePath = "Assets/Scenes/Level2_House.unity";
    public const string Level1Path = "Assets/Scenes/Level1_Tutorial.unity";

    [MenuItem("Redline/Setup Level 2 House Scene")]
    public static void Setup()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.4f;
        cam.backgroundColor = new Color(0.78f, 0.72f, 0.62f, 1f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(4f, 2.3f, -10f);
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<CameraFollow2D>();

        var root = new GameObject("Level2House");
        root.AddComponent<Level2HouseBuilder>().Build();

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        ApplyBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log($"[Redline] Level 2 ready: {ScenePath}. Also added to Build Settings after Level 1.");
    }

    [MenuItem("Redline/Open Level 2 House Scene")]
    public static void Open()
    {
        if (!File.Exists(ScenePath))
        {
            Setup();
            return;
        }
        EditorSceneManager.OpenScene(ScenePath);
        ApplyBuildSettings();
    }

    public static void ApplyBuildSettings()
    {
        if (File.Exists(MainMenuSetup.ScenePath))
        {
            MainMenuSetup.ApplyBuildAndPlayDefault();
            return;
        }

        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();
        if (File.Exists(Level1Path))
            list.Add(new EditorBuildSettingsScene(Level1Path, true));
        if (File.Exists(ScenePath))
            list.Add(new EditorBuildSettingsScene(ScenePath, true));
        if (list.Count > 0)
            EditorBuildSettings.scenes = list.ToArray();
    }

    public static void SetupFromCommandLine()
    {
        Setup();
        EditorApplication.Exit(0);
    }
}
