using System.IO;
using UnityEngine;

/// <summary>
/// RFR-57 secret unlock. Hidden until Unlock(); then survives full game restarts.
/// Prefs + dual flag files. Never cleared on boot.
/// </summary>
public static class SecretCityUnlock
{
    public const string PrefKey = "RFR57_SecretCityUnlocked";
    const string FlagFileName = "rfr57_secret_city_unlocked.flag";
    const string FlagFileNameAlt = "redline_rfr57_unlocked.txt";

    static bool cached;
    static bool cacheValid;

    /// <summary>True only after Unlock() (or prior persisted unlock).</summary>
    public static bool IsUnlocked()
    {
        if (cacheValid) return cached;

        bool on = PlayerPrefs.GetInt(PrefKey, 0) == 1
                  || ReadFlag(FlagPath())
                  || ReadFlag(FlagPathAlt());

        if (on)
            EnsureAllWritten();

        cached = on;
        cacheValid = true;
        return cached;
    }

    public static void Unlock()
    {
        EnsureAllWritten();
        cached = true;
        cacheValid = true;
        Debug.Log("[Redline] RFR-57 unlocked + persisted. prefsKey=" + PrefKey
                  + " path=" + Application.persistentDataPath);
    }

    static void EnsureAllWritten()
    {
        PlayerPrefs.SetInt(PrefKey, 1);
        PlayerPrefs.Save();
        WriteFlag(FlagPath());
        WriteFlag(FlagPathAlt());
    }

    static bool ReadFlag(string path)
    {
        try
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
            string body = File.ReadAllText(path).Trim();
            return body.StartsWith("1") || body.Equals("true", System.StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    static void WriteFlag(string path)
    {
        try
        {
            if (string.IsNullOrEmpty(path)) return;
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(path, "1\n");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Redline] RFR-57 flag write failed (" + path + "): " + e.Message);
        }
    }

    static string FlagPath()
    {
        try { return Path.Combine(Application.persistentDataPath, FlagFileName); }
        catch { return null; }
    }

    static string FlagPathAlt()
    {
        try { return Path.Combine(Application.persistentDataPath, FlagFileNameAlt); }
        catch { return null; }
    }
}
