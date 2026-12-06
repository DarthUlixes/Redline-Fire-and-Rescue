using System.IO;
using UnityEngine;

/// <summary>
/// RFR-57 secret unlock.
/// Authority: flag file under Application.persistentDataPath (stable across companyName changes).
/// PlayerPrefs mirrors the file. Never cleared on boot/Awake/Start.
/// </summary>
public static class SecretCityUnlock
{
    public const string PrefKey = "RFR57_SecretCityUnlocked";
    const string FlagFileName = "rfr57_secret_city_unlocked.flag";
    /// <summary>Payload written only by Unlock() — rejects empty/corrupt leftovers.</summary>
    const string FlagPayload = "RFR57_UNLOCKED_V1";

    static bool cached;
    static bool cacheValid;

    /// <summary>
    /// Clears static cache when Editor play-mode runs without domain reload
    /// (otherwise a prior Unlock() sticks forever in-memory).
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStaticsOnPlay()
    {
        cached = false;
        cacheValid = false;
    }

    public static string PersistentFlagPath
    {
        get
        {
            try { return Path.Combine(Application.persistentDataPath, FlagFileName); }
            catch { return null; }
        }
    }

    public static bool IsUnlocked()
    {
        if (cacheValid) return cached;

        bool fileOn = ReadFlagFile();
        int prefs = PlayerPrefs.GetInt(PrefKey, 0);
        bool prefsOn = prefs == 1;

        // File is authoritative (survives companyName/PlayerPrefs remaps).
        bool on = fileOn || prefsOn;

        if (on)
        {
            // Keep both stores in sync when either side says unlocked.
            if (!fileOn) WriteFlagFile();
            if (!prefsOn)
            {
                PlayerPrefs.SetInt(PrefKey, 1);
                PlayerPrefs.Save();
            }
        }

        cached = on;
        cacheValid = true;
        return cached;
    }

    public static void Unlock()
    {
        PlayerPrefs.SetInt(PrefKey, 1);
        PlayerPrefs.Save();
        WriteFlagFile();
        cached = true;
        cacheValid = true;
        Debug.Log("[Redline] RFR-57 Unlock() persisted. prefs=1 file=" + PersistentFlagPath);
    }

    /// <summary>Diagnostic snapshot for LevelSelect logging / tests.</summary>
    public static string DebugSnapshot()
    {
        string path = PersistentFlagPath ?? "(null)";
        bool fileExists = false;
        string fileBody = "";
        try
        {
            fileExists = !string.IsNullOrEmpty(path) && File.Exists(path);
            if (fileExists) fileBody = File.ReadAllText(path).Trim();
        }
        catch { /* ignore */ }

        int prefs = PlayerPrefs.GetInt(PrefKey, 0);
        bool unlocked = IsUnlocked();
        return $"IsUnlocked={unlocked} prefs[{PrefKey}]={prefs} fileExists={fileExists} fileBody='{fileBody}' path={path} company={Application.companyName} product={Application.productName} persistentDataPath={Application.persistentDataPath}";
    }

    /// <summary>Editor/test helper — clears prefs + flag file (simulates fresh install).</summary>
    public static void ClearForTesting()
    {
        PlayerPrefs.DeleteKey(PrefKey);
        PlayerPrefs.Save();
        try
        {
            string path = PersistentFlagPath;
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
                File.Delete(path);
            // Remove legacy alt flag from earlier builds.
            string alt = Path.Combine(Application.persistentDataPath, "redline_rfr57_unlocked.txt");
            if (File.Exists(alt)) File.Delete(alt);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Redline] RFR-57 ClearForTesting file delete: " + e.Message);
        }
        cached = false;
        cacheValid = false;
        Debug.Log("[Redline] RFR-57 ClearForTesting done. " + DebugSnapshot());
    }

    static bool ReadFlagFile()
    {
        try
        {
            string path = PersistentFlagPath;
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
            string body = File.ReadAllText(path).Trim();
            // Accept V1 payload only (ignore empty / garbage files).
            return body == FlagPayload || body.StartsWith(FlagPayload);
        }
        catch
        {
            return false;
        }
    }

    static void WriteFlagFile()
    {
        try
        {
            string path = PersistentFlagPath;
            if (string.IsNullOrEmpty(path)) return;
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(path, FlagPayload + "\n");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Redline] RFR-57 flag write failed: " + e.Message);
        }
    }
}
