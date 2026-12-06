using UnityEditor;
using UnityEngine;

/// <summary>Editor helpers to verify / reset RFR-57 unlock (does not run in player).</summary>
public static class SecretCityUnlockTools
{
    [MenuItem("Redline/RFR-57/Log Unlock State")]
    public static void LogState()
    {
        Debug.Log("[Redline] " + SecretCityUnlock.DebugSnapshot());
    }

    [MenuItem("Redline/RFR-57/Clear Unlock (fresh install)")]
    public static void ClearUnlock()
    {
        SecretCityUnlock.ClearForTesting();
        Debug.Log("[Redline] Cleared RFR-57 unlock. Balada must stay hidden until 10× Elegir nivel.");
    }

    [MenuItem("Redline/RFR-57/Force Unlock")]
    public static void ForceUnlock()
    {
        SecretCityUnlock.Unlock();
        Debug.Log("[Redline] Forced RFR-57 unlock.");
    }

    [MenuItem("Redline/RFR-57/Verify Locked→Unlock→Persist")]
    public static void VerifyCycle()
    {
        SecretCityUnlock.ClearForTesting();
        bool a = SecretCityUnlock.IsUnlocked();
        Debug.Log("[Redline] VERIFY after clear: IsUnlocked=" + a + " (expect false)");
        if (a)
        {
            Debug.LogError("[Redline] VERIFY FAIL: still unlocked after clear.");
            return;
        }

        SecretCityUnlock.Unlock();
        bool b = SecretCityUnlock.IsUnlocked();
        Debug.Log("[Redline] VERIFY after Unlock: IsUnlocked=" + b + " (expect true)");
        if (!b)
        {
            Debug.LogError("[Redline] VERIFY FAIL: Unlock() did not stick.");
            return;
        }

        // Simulate Editor domain-reload static wipe + re-read from disk.
        SecretCityUnlock.ClearForTesting(); // wipe — then re-unlock and check file alone
        SecretCityUnlock.Unlock();
        PlayerPrefs.DeleteKey(SecretCityUnlock.PrefKey);
        PlayerPrefs.Save();
        // Force re-read: ClearForTesting resets cache; Unlock set cache; delete prefs only —
        // re-call via reflection of cache clear:
        typeof(SecretCityUnlock)
            .GetMethod("ResetStaticsOnPlay", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
            ?.Invoke(null, null);

        bool c = SecretCityUnlock.IsUnlocked();
        Debug.Log("[Redline] VERIFY after prefs wipe (file remains): IsUnlocked=" + c + " (expect true) " + SecretCityUnlock.DebugSnapshot());
        if (!c)
            Debug.LogError("[Redline] VERIFY FAIL: file authority did not survive prefs wipe.");
        else
            Debug.Log("[Redline] VERIFY PASS: locked when cleared; unlocked persists via persistentDataPath file.");
    }
}
