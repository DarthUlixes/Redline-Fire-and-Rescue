using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Create Level 1 Class-A tutorial scene and set as the ONLY default build/play scene.
/// Menu: Redline → Setup Level 1 Tutorial Scene
/// </summary>
[InitializeOnLoad]
public static class Level1TutorialSetup
{
    public const string ScenePath = "Assets/Scenes/Level1_Tutorial.unity";

    static Level1TutorialSetup()
    {
        EditorApplication.delayCall += EnsureDefaultsWhenIdle;
    }

    static void EnsureDefaultsWhenIdle()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += EnsureDefaultsWhenIdle;
            return;
        }

        if (!File.Exists(ScenePath))
            return;

        ApplyBuildAndPlayDefault();

        // Prefer MainMenu as boot scene; fall back to Level1 if menu missing.
        var active = EditorSceneManager.GetActiveScene();
        string path = active.path ?? "";
        bool needsBoot = string.IsNullOrEmpty(path)
            || path.EndsWith("GreyboxFireCombat.unity")
            || path.EndsWith("GreyboxMovement.unity");
        if (!needsBoot)
            return;

        if (File.Exists(MainMenuSetup.ScenePath) && path != MainMenuSetup.ScenePath)
        {
            EditorSceneManager.OpenScene(MainMenuSetup.ScenePath);
            Debug.Log("[Redline] Opened MainMenu (boot). Press Play.");
        }
        else if (path != ScenePath)
        {
            EditorSceneManager.OpenScene(ScenePath);
            Debug.Log("[Redline] Opened Level1_Tutorial (was empty/greybox). Press Play.");
        }
    }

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

    /// <summary>Keep MainMenu first, then Level1/Level2. Play starts on MainMenu when present.</summary>
    public static void ApplyBuildAndPlayDefault()
    {
        if (File.Exists(MainMenuSetup.ScenePath))
        {
            MainMenuSetup.ApplyBuildAndPlayDefault();
            return;
        }

        if (!File.Exists(ScenePath))
            return;

        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };
        if (File.Exists(Level2HouseSetup.ScenePath))
            scenes.Add(new EditorBuildSettingsScene(Level2HouseSetup.ScenePath, true));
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
