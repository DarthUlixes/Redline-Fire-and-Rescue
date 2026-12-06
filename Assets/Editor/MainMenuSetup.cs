using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Create / open MainMenu and put it FIRST in Build Settings + Play Mode start.
/// Menu: Redline → Setup Main Menu Scene
/// </summary>
[InitializeOnLoad]
public static class MainMenuSetup
{
    public const string ScenePath = "Assets/Scenes/MainMenu.unity";

    static MainMenuSetup()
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
    }

    [MenuItem("Redline/Setup Main Menu Scene")]
    public static void Setup()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.backgroundColor = new Color(0.12f, 0.14f, 0.18f, 1f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        camGo.AddComponent<AudioListener>();

        var root = new GameObject("MainMenu");
        root.AddComponent<MainMenuController>();

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        ApplyBuildAndPlayDefault();
        AssetDatabase.SaveAssets();
        Debug.Log($"[Redline] Main menu ready: {ScenePath}. First in Build Settings. Press Play.");
    }

    [MenuItem("Redline/Open Main Menu Scene")]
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

    /// <summary>MainMenu → Level1 → Level2 → Level3 → Level4 secret. Play starts on MainMenu.</summary>
    public static void ApplyBuildAndPlayDefault()
    {
        if (!File.Exists(ScenePath))
            return;

        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };
        if (File.Exists(Level1TutorialSetup.ScenePath))
            scenes.Add(new EditorBuildSettingsScene(Level1TutorialSetup.ScenePath, true));
        if (File.Exists(Level2HouseSetup.ScenePath))
            scenes.Add(new EditorBuildSettingsScene(Level2HouseSetup.ScenePath, true));
        if (File.Exists(Level3FactorySetup.ScenePath))
            scenes.Add(new EditorBuildSettingsScene(Level3FactorySetup.ScenePath, true));
        if (File.Exists(Level4CitySetup.ScenePath))
            scenes.Add(new EditorBuildSettingsScene(Level4CitySetup.ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();

        var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        if (sceneAsset != null)
            EditorSceneManager.playModeStartScene = sceneAsset;
    }
}
