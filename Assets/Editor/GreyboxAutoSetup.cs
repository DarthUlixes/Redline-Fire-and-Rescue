using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// On editor load: open greybox scene as play-mode start, optionally run capture if marker exists.
/// </summary>
[InitializeOnLoad]
public static class GreyboxAutoSetup
{
    const string CaptureMarker = "Library/RedlineRunCapture.flag";
    const string ScenePath = "Assets/Scenes/GreyboxMovement.unity";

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

        if (File.Exists(ScenePath))
        {
            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (sceneAsset != null)
                EditorSceneManager.playModeStartScene = sceneAsset;

            // Keep build settings pointing at greybox
            bool needsBuild = true;
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.path == ScenePath && s.enabled)
                {
                    needsBuild = false;
                    break;
                }
            }
            if (needsBuild)
            {
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(ScenePath, true)
                };
            }
        }

        if (File.Exists(CaptureMarker))
        {
            File.Delete(CaptureMarker);
            Debug.Log("[Redline] Capture marker found — starting Play Mode proof capture.");
            EditorApplication.delayCall += GreyboxPlayModeCapture.Capture;
        }
    }
}
