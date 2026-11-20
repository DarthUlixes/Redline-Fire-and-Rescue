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
    const string MovementScenePath = "Assets/Scenes/GreyboxMovement.unity";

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

        // Fire combat first (default); keep movement scene enabled but secondary.
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };
        if (File.Exists(MovementScenePath))
            scenes.Add(new EditorBuildSettingsScene(MovementScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();

        var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        if (sceneAsset != null)
            EditorSceneManager.playModeStartScene = sceneAsset;

        AssetDatabase.SaveAssets();
        Debug.Log($"[Redline] Fire combat greybox ready: {ScenePath}. Press Play.");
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
    }

    public static void SetupFromCommandLine()
    {
        Setup();
        EditorApplication.Exit(0);
    }
}
