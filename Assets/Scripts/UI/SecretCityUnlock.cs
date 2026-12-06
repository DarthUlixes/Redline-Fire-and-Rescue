using System.IO;
using UnityEngine;

/// <summary>
/// RFR-57 secret city unlock. Persists across launches via PlayerPrefs + a flag file.
/// Never cleared by menu boot — once unlocked, stays unlocked.
/// </summary>
public static class SecretCityUnlock
{
    public const string PrefKey = "RFR57_SecretCityUnlocked";
    const string FlagFileName = "rfr57_secret_city_unlocked.flag";

    static readonly string[] PrefAliases =
    {
        PrefKey,
        "RFR57_Unlocked",
        "SecretCityUnlocked"
    };

    public static bool IsUnlocked()
    {
        for (int i = 0; i < PrefAliases.Length; i++)
        {
            if (PlayerPrefs.GetInt(PrefAliases[i], 0) == 1)
            {
                // Keep primary key in sync if an alias or file unlocked us.
                EnsurePrimaryWritten();
                return true;
            }
        }

        try
        {
            string path = FlagPath();
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                EnsurePrimaryWritten();
                return true;
            }
        }
        catch
        {
            // Ignore IO — prefs remain authoritative when file is unavailable.
        }

        return false;
    }

    public static void Unlock()
    {
        for (int i = 0; i < PrefAliases.Length; i++)
            PlayerPrefs.SetInt(PrefAliases[i], 1);
        PlayerPrefs.Save();
        WriteFlagFile();
        Debug.Log("[Redline] RFR-57 unlocked (persisted): " + Level4CityBuilder.DisplayName);
    }

    static void EnsurePrimaryWritten()
    {
        if (PlayerPrefs.GetInt(PrefKey, 0) == 1) return;
        PlayerPrefs.SetInt(PrefKey, 1);
        PlayerPrefs.Save();
        WriteFlagFile();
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
            File.WriteAllText(path, "1");
        }
        catch
        {
            // Prefs already saved; file is a backup only.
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
