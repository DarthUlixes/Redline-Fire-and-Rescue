using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// CLI: Unity.exe -batchmode -projectPath ... -executeMethod GreyboxBootCapture.Run
/// Writes a runtime flag, enters Play Mode; GreyboxProofDriver does the rest.
/// </summary>
public static class GreyboxBootCapture
{
    const string ScenePath = "Assets/Scenes/GreyboxMovement.unity";
    static bool s_Started;
    static bool s_Watching;

    public static void Run()
    {
        Debug.Log("[Redline] GreyboxBootCapture.Run queued.");
        EditorApplication.update += TickStart;
    }

    static void TickStart()
    {
        if (s_Started) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

        s_Started = true;
        EditorApplication.update -= TickStart;

        try
        {
            if (Directory.Exists("Temp/__Backupscenes"))
                Directory.Delete("Temp/__Backupscenes", true);
        }
        catch { /* ignore */ }

        if (File.Exists(GreyboxProofDriver.DonePath))
            File.Delete(GreyboxProofDriver.DonePath);

        Directory.CreateDirectory(Path.GetDirectoryName(GreyboxProofDriver.FlagPath) ?? "Library");
        File.WriteAllText(GreyboxProofDriver.FlagPath, "1");

        Debug.Log("[Redline] Opening greybox + Play Mode for proof driver.");
        EditorSceneManager.OpenScene(ScenePath);

        // Temporarily override Level1 playModeStartScene for this capture session only.
        var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        if (sceneAsset != null)
            EditorSceneManager.playModeStartScene = sceneAsset;

        // Ensure proof driver exists in the open scene hierarchy (builder adds player at runtime,
        // driver lives on the GreyboxLevel object).
        var level = GameObject.Find("GreyboxLevel");
        if (level != null && level.GetComponent<GreyboxProofDriver>() == null)
            level.AddComponent<GreyboxProofDriver>();

        s_Watching = true;
        EditorApplication.update += TickWatchDone;
        EditorApplication.isPlaying = true;
    }

    static void TickWatchDone()
    {
        if (!s_Watching) return;

        if (EditorApplication.isPlaying)
            return;

        // Play mode ended — check results
        s_Watching = false;
        EditorApplication.update -= TickWatchDone;

        bool ok = File.Exists(GreyboxProofDriver.DonePath) ||
                  File.Exists(Path.Combine(GreyboxProofDriver.MediaDir, "01_walk.png"));
        Debug.Log(ok
            ? "[Redline] Capture complete — exiting."
            : "[Redline] Capture finished without proof files — exiting with error.");
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
