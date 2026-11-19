using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor helpers: create the playable greybox scene and set it as the default build/play scene.
/// Menu: Redline → Setup Greybox Movement Scene
/// </summary>
public static class GreyboxSceneSetup
{
    const string ScenePath = "Assets/Scenes/GreyboxMovement.unity";

    [MenuItem("Redline/Setup Greybox Movement Scene")]
    public static void Setup()
    {
        EnsureClimbableTag();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 6f;
        cam.backgroundColor = new Color(0.12f, 0.13f, 0.16f, 1f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(0f, 2f, -10f);
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<CameraFollow2D>();

        var root = new GameObject("GreyboxLevel");
        var builder = root.AddComponent<GreyboxLevelBuilder>();
        builder.Build();

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);

        var scenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };
        EditorBuildSettings.scenes = scenes;

        var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        if (sceneAsset != null)
        {
            EditorSceneManager.playModeStartScene = sceneAsset;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[Redline] Greybox movement scene ready: {ScenePath}. Press Play.");
    }

    [MenuItem("Redline/Open Greybox Movement Scene")]
    public static void Open()
    {
        if (!File.Exists(ScenePath))
        {
            Setup();
            return;
        }

        EditorSceneManager.OpenScene(ScenePath);
    }

    /// <summary>
    /// Batch / CLI entry: Unity.exe -quit -batchmode -projectPath ... -executeMethod GreyboxSceneSetup.SetupFromCommandLine
    /// </summary>
    public static void SetupFromCommandLine()
    {
        Setup();
        EditorApplication.Exit(0);
    }

    static void EnsureClimbableTag()
    {
        var tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tags = tagManager.FindProperty("tags");
        bool found = false;
        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == "Climbable")
            {
                found = true;
                break;
            }
        }

        if (!found)
        {
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = "Climbable";
            tagManager.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }
    }
}
