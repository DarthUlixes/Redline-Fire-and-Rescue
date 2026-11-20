using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// On editor load: prefer fire-combat greybox as play-mode start (movement kept as secondary).
/// </summary>
[InitializeOnLoad]
public static class GreyboxAutoSetup
{
    const string CaptureMarker = "Library/RedlineRunCapture.flag";
    const string FireCaptureMarker = "Library/RedlineFireCombatCapture.flag";
    const string FireScenePath = "Assets/Scenes/GreyboxFireCombat.unity";
    const string MovementScenePath = "Assets/Scenes/GreyboxMovement.unity";

    static GreyboxAutoSetup()
    {
        EditorApplication.delayCall += Boot;
    }

    static void Boot()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += Boot;
            return;
        }

        string preferred = File.Exists(FireScenePath) ? FireScenePath :
            (File.Exists(MovementScenePath) ? MovementScenePath : null);

        if (preferred != null)
        {
            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(preferred);
            if (sceneAsset != null)
                EditorSceneManager.playModeStartScene = sceneAsset;

            EnsureBuildSettings();
        }

        if (File.Exists(FireCaptureMarker))
        {
            // Handled by GreyboxFireCombatBootCapture when launched via executeMethod.
            return;
        }

        if (File.Exists(CaptureMarker))
        {
            File.Delete(CaptureMarker);
            Debug.Log("[Redline] Movement capture marker found — starting Play Mode proof capture.");
            EditorApplication.delayCall += GreyboxPlayModeCapture.Capture;
        }
    }

    static void EnsureBuildSettings()
    {
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();
        if (File.Exists(FireScenePath))
            list.Add(new EditorBuildSettingsScene(FireScenePath, true));
        if (File.Exists(MovementScenePath))
            list.Add(new EditorBuildSettingsScene(MovementScenePath, true));
        if (list.Count > 0)
            EditorBuildSettings.scenes = list.ToArray();
    }
}
