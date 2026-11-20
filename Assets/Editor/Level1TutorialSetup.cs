using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Create Level 1 Class-A tutorial scene and set as default build/play scene.
/// Menu: Redline → Setup Level 1 Tutorial Scene
/// Keeps GreyboxFireCombat as secondary build entry.
/// </summary>
public static class Level1TutorialSetup
{
    public const string ScenePath = "Assets/Scenes/Level1_Tutorial.unity";
    const string GreyboxCombatPath = "Assets/Scenes/GreyboxFireCombat.unity";
    const string MovementScenePath = "Assets/Scenes/GreyboxMovement.unity";

    [MenuItem("Redline/Setup Level 1 Tutorial Scene")]
    public static void Setup()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.2f;
        cam.backgroundColor = new Color(0.55f, 0.58f, 0.62f, 1f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(6f, 2.3f, -10f);
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<CameraFollow2D>();

        var root = new GameObject("Level1Tutorial");
        var builder = root.AddComponent<Level1TutorialBuilder>();
        builder.Build();

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);

        ApplyBuildAndPlayDefault();

        AssetDatabase.SaveAssets();
        Debug.Log($"[Redline] Level 1 tutorial ready: {ScenePath}. Press Play.");
    }

    [MenuItem("Redline/Open Level 1 Tutorial Scene")]
    public static void Open()
    {
        if (!File.Exists(ScenePath))
        {
            Setup();
            return;
        }

        EditorSceneManager.OpenScene(ScenePath);
        ApplyBuildAndPlayDefault();
    }

    /// <summary>Make Level1 first in build + playModeStartScene; keep greybox secondary.</summary>
    public static void ApplyBuildAndPlayDefault()
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>();
        if (File.Exists(ScenePath))
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        if (File.Exists(GreyboxCombatPath))
            scenes.Add(new EditorBuildSettingsScene(GreyboxCombatPath, true));
        if (File.Exists(MovementScenePath))
            scenes.Add(new EditorBuildSettingsScene(MovementScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();

        var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        if (sceneAsset != null)
            EditorSceneManager.playModeStartScene = sceneAsset;
    }

    public static void SetupFromCommandLine()
    {
        Setup();
        EditorApplication.Exit(0);
    }
}
