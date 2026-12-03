using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu: Redline → Setup Level 3 Factory Scene
/// </summary>
public static class Level3FactorySetup
{
    public const string ScenePath = "Assets/Scenes/Level3_Factory.unity";

    [MenuItem("Redline/Setup Level 3 Factory Scene")]
    public static void Setup()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.6f;
        cam.backgroundColor = new Color(0.48f, 0.58f, 0.70f, 1f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(4f, 2.5f, -10f);
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<CameraFollow2D>();

        var root = new GameObject("Level3Factory");
        root.AddComponent<Level3FactoryBuilder>().Build();

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        MainMenuSetup.ApplyBuildAndPlayDefault();
        AssetDatabase.SaveAssets();
        Debug.Log($"[Redline] Level 3 ready: {ScenePath}. Added to Build Settings after Level 2.");
    }

    [MenuItem("Redline/Open Level 3 Factory Scene")]
    public static void Open()
    {
        if (!File.Exists(ScenePath))
        {
            Setup();
            return;
        }
        EditorSceneManager.OpenScene(ScenePath);
        MainMenuSetup.ApplyBuildAndPlayDefault();
    }

    public static void SetupFromCommandLine()
    {
        Setup();
        EditorApplication.Exit(0);
    }
}
