using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// On editor load: prefer Level 1 Tutorial as play-mode start / build scene 0.
/// Greybox scenes are no longer forced into Play or Build Settings.
/// Capture markers still start their respective proof flows when present.
/// </summary>
[InitializeOnLoad]
public static class GreyboxAutoSetup
{
    const string CaptureMarker = "Library/RedlineRunCapture.flag";
    const string FireCaptureMarker = "Library/RedlineFireCombatCapture.flag";
    const string Level1ScenePath = "Assets/Scenes/Level1_Tutorial.unity";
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

        // Level 1 tutorial owns Play / Build index 0 — never re-promote greybox combat.
        if (File.Exists(Level1ScenePath))
        {
            Level1TutorialSetup.ApplyBuildAndPlayDefault();
        }
        else
        {
            string preferred = File.Exists(FireScenePath) ? FireScenePath :
                (File.Exists(MovementScenePath) ? MovementScenePath : null);

            if (preferred != null)
            {
                var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(preferred);
                if (sceneAsset != null)
                    EditorSceneManager.playModeStartScene = sceneAsset;
            }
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
}
