using System.IO;
using UnityEngine;

/// <summary>
/// RFR-57 secret unlock — session only.
/// Unlocks for the current play session after 10× "Elegir nivel"; resets on every
/// game restart / Editor Play Mode start. No PlayerPrefs or disk persistence.
/// </summary>
public static class SecretCityUnlock
{
    /// <summary>Legacy key — deleted on boot so old builds cannot resurrect unlock.</summary>
    public const string PrefKey = "RFR57_SecretCityUnlocked";
    const string FlagFileName = "rfr57_secret_city_unlocked.flag";
    const string LegacyAltFlagName = "redline_rfr57_unlocked.txt";

    static bool unlocked;
    static bool scrubbedLegacy;

    /// <summary>Every Play Mode enter / player boot: Balada locked again.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        unlocked = false;
        scrubbedLegacy = false;
    }

    public static bool IsUnlocked()
    {
        ScrubLegacyPersistenceOnce();
        return unlocked;
    }

    public static void Unlock()
    {
        unlocked = true;
        ScrubLegacyPersistenceOnce();
        Debug.Log("[Redline] RFR-57 Unlock() — session only (no prefs/file).");
    }

    public static string DebugSnapshot()
    {
        ScrubLegacyPersistenceOnce();
        int leftoverPrefs = 0;
        try { leftoverPrefs = PlayerPrefs.GetInt(PrefKey, 0); } catch { /* ignore */ }
        return $"IsUnlocked={unlocked} sessionOnly=true leftoverPrefs[{PrefKey}]={leftoverPrefs} company={Application.companyName} product={Application.productName}";
    }

    /// <summary>Editor/test helper — locks again for this session.</summary>
    public static void ClearForTesting()
    {
        unlocked = false;
        ScrubLegacyPersistenceOnce();
        Debug.Log("[Redline] RFR-57 ClearForTesting (session lock). " + DebugSnapshot());
    }

    /// <summary>
    /// One-shot per play: delete leftover prefs/flag files from older persistent builds
    /// so they cannot confuse diagnostics or any future code paths.
    /// </summary>
    static void ScrubLegacyPersistenceOnce()
    {
        if (scrubbedLegacy) return;
        scrubbedLegacy = true;
        try
        {
            if (PlayerPrefs.HasKey(PrefKey))
            {
                PlayerPrefs.DeleteKey(PrefKey);
                PlayerPrefs.Save();
            }
        }
        catch { /* ignore */ }

        try
        {
            string root = Application.persistentDataPath;
            if (string.IsNullOrEmpty(root)) return;
            TryDelete(Path.Combine(root, FlagFileName));
            TryDelete(Path.Combine(root, LegacyAltFlagName));
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Redline] RFR-57 legacy scrub: " + e.Message);
        }
    }

    static void TryDelete(string path)
    {
        if (File.Exists(path)) File.Delete(path);
    }
}
