using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Create playable fire-combat greybox and set as default build/play scene.
/// Menu: Redline → Setup Greybox Fire Combat Scene
/// </summary>
public static class GreyboxFireCombatSetup
{
    public const string ScenePath = "Assets/Scenes/GreyboxFireCombat.unity";

    [MenuItem("Redline/Setup Greybox Fire Combat Scene")]
    public static void Setup()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.5f;
        cam.backgroundColor = new Color(0.10f, 0.11f, 0.14f, 1f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(8f, 2.4f, -10f);
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<CameraFollow2D>();

        var root = new GameObject("GreyboxFireCombat");
        var builder = root.AddComponent<GreyboxFireCombatBuilder>();
        builder.Build();

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);

        // Scene file only — do NOT steal Play/Build default from Level1_Tutorial.
        // Capture CLI sets playModeStartScene temporarily; Editor load restores Level1.
        AssetDatabase.SaveAssets();
        Debug.Log($"[Redline] Fire combat greybox scene saved: {ScenePath} (Play default remains Level1).");
    }

    [MenuItem("Redline/Open Greybox Fire Combat Scene")]
    public static void Open()
    {
        if (!File.Exists(ScenePath))
        {
            Setup();
            return;
        }

        EditorSceneManager.OpenScene(ScenePath);
        // Open for inspection only — keep Level1 as Play/Build default.
        if (File.Exists(Level1TutorialSetup.ScenePath))
            Level1TutorialSetup.ApplyBuildAndPlayDefault();
    }

    public static void SetupFromCommandLine()
    {
        Setup();
        EditorApplication.Exit(0);
    }
}
