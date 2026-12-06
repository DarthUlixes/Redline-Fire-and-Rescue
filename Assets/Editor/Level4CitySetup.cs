using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu: Redline → Setup Level 4 Secret City (La Balada de Beatriz) — RFR-57
/// </summary>
public static class Level4CitySetup
{
    public const string ScenePath = "Assets/Scenes/Level4_SecretCity.unity";

    [MenuItem("Redline/Setup Level 4 Secret City (La Balada de Beatriz)")]
    public static void Setup()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.6f; // L1–L3 parity
        cam.backgroundColor = new Color(0.18f, 0.08f, 0.28f, 1f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(4f, 2.5f, -10f);
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<CameraFollow2D>();

        var root = new GameObject("Level4SecretCity");
        root.AddComponent<Level4CityBuilder>().Build();

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        MainMenuSetup.ApplyBuildAndPlayDefault();
        AssetDatabase.SaveAssets();
        Debug.Log($"[Redline] Level 4 ready: {ScenePath} ({Level4CityBuilder.DisplayName}).");
    }

    [MenuItem("Redline/Open Level 4 Secret City")]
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
