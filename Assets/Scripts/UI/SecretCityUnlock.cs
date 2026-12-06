using System.IO;
using UnityEngine;

/// <summary>
/// RFR-57 secret city unlock. Survives full game restarts.
/// File under persistentDataPath is authoritative (survives companyName/PlayerPrefs path changes).
/// PlayerPrefs is a secondary mirror. Never wiped on boot — nothing in the game calls DeleteAll.
/// </summary>
public static class SecretCityUnlock
{
    public const string PrefKey = "RFR57_SecretCityUnlocked";
    const string FlagFileName = "rfr57_secret_city_unlocked.flag";

    /// <summary>True only after a successful Unlock(); false for fresh installs.</summary>
    public static bool IsUnlocked()
    {
        if (ReadFlagFile())
        {
            MirrorToPrefs();
            return true;
        }

        if (PlayerPrefs.GetInt(PrefKey, 0) == 1)
        {
            // Prefs say unlocked but file missing (e.g. after company rename) — restore file.
            WriteFlagFile();
            return true;
        }

        return false;
    }

    public static void Unlock()
    {
        PlayerPrefs.SetInt(PrefKey, 1);
        PlayerPrefs.Save();
        WriteFlagFile();
        Debug.Log("[Redline] RFR-57 unlocked (persisted): " + Level4CityBuilder.DisplayName
                  + " prefs=" + PrefKey + " file=" + FlagPath());
    }

    static void MirrorToPrefs()
    {
        if (PlayerPrefs.GetInt(PrefKey, 0) == 1) return;
        PlayerPrefs.SetInt(PrefKey, 1);
        PlayerPrefs.Save();
    }

    static bool ReadFlagFile()
    {
        try
        {
            string path = FlagPath();
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
            string body = File.ReadAllText(path).Trim();
            return body == "1" || body.Equals("true", System.StringComparison.OrdinalIgnoreCase);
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
            string path = FlagPath();
            if (string.IsNullOrEmpty(path)) return;
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(path, "1\n");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Redline] RFR-57 flag file write failed: " + e.Message);
        }
    }

    static string FlagPath()
    {
        try
        {
            return Path.Combine(Application.persistentDataPath, FlagFileName);
        }
        catch
        {
            return null;
        }
    }
}
