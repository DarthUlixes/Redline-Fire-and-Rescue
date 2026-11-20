using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// CLI: Unity.exe -projectPath ... -executeMethod GreyboxFireCombatBootCapture.Run
/// Avoid stdout redirects; prefer junction path without &amp;.
/// </summary>
public static class GreyboxFireCombatBootCapture
{
    const string ScenePath = GreyboxFireCombatSetup.ScenePath;
    static bool s_Started;
    static bool s_Watching;

    public static void Run()
    {
        Debug.Log("[Redline] GreyboxFireCombatBootCapture.Run queued.");
        EditorApplication.update += TickStart;
    }

    /// <summary>Setup scene then capture in one editor session.</summary>
    public static void SetupAndCapture()
    {
        GreyboxFireCombatSetup.Setup();
        Run();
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

        if (File.Exists(GreyboxFireCombatProofDriver.DonePath))
            File.Delete(GreyboxFireCombatProofDriver.DonePath);

        Directory.CreateDirectory(Path.GetDirectoryName(GreyboxFireCombatProofDriver.FlagPath) ?? "Library");
        File.WriteAllText(GreyboxFireCombatProofDriver.FlagPath, "1");

        if (!File.Exists(ScenePath))
            GreyboxFireCombatSetup.Setup();

        Debug.Log("[Redline] Opening fire combat greybox + Play Mode.");
        EditorSceneManager.OpenScene(ScenePath);

        // Temporarily override Level1 playModeStartScene for this capture session only.
        var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        if (sceneAsset != null)
            EditorSceneManager.playModeStartScene = sceneAsset;

        var level = GameObject.Find("GreyboxFireCombat");
        if (level != null && level.GetComponent<GreyboxFireCombatProofDriver>() == null)
            level.AddComponent<GreyboxFireCombatProofDriver>();

        s_Watching = true;
        EditorApplication.update += TickWatchDone;
        EditorApplication.isPlaying = true;
    }

    static void TickWatchDone()
    {
        if (!s_Watching) return;
        if (EditorApplication.isPlaying)
            return;

        s_Watching = false;
        EditorApplication.update -= TickWatchDone;

        bool ok = File.Exists(GreyboxFireCombatProofDriver.DonePath) ||
                  File.Exists(Path.Combine(GreyboxFireCombatProofDriver.MediaDir, "01_correct_A_hose.png"));
        Debug.Log(ok
            ? "[Redline] Fire combat capture complete — exiting."
            : "[Redline] Fire combat capture missing proofs — exiting with error.");
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
