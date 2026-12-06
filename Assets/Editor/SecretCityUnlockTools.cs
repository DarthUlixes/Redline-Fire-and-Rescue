using UnityEditor;
using UnityEngine;

/// <summary>Editor helpers for RFR-57 session-only unlock.</summary>
public static class SecretCityUnlockTools
{
    [MenuItem("Redline/RFR-57/Log Unlock State")]
    public static void LogState()
    {
        Debug.Log("[Redline] " + SecretCityUnlock.DebugSnapshot());
    }

    [MenuItem("Redline/RFR-57/Clear Unlock (session)")]
    public static void ClearUnlock()
    {
        SecretCityUnlock.ClearForTesting();
        Debug.Log("[Redline] Session unlock cleared. Balada hidden until 10× Elegir nivel.");
    }

    [MenuItem("Redline/RFR-57/Force Unlock (session)")]
    public static void ForceUnlock()
    {
        SecretCityUnlock.Unlock();
        Debug.Log("[Redline] Forced RFR-57 session unlock.");
    }

    [MenuItem("Redline/RFR-57/Verify Session-Only Unlock")]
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
            Debug.LogError("[Redline] VERIFY FAIL: Unlock() did not stick in session.");
            return;
        }

        // Simulate Play Mode restart (SubsystemRegistration).
        typeof(SecretCityUnlock)
            .GetMethod("ResetOnPlay", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
            ?.Invoke(null, null);

        bool c = SecretCityUnlock.IsUnlocked();
        Debug.Log("[Redline] VERIFY after ResetOnPlay: IsUnlocked=" + c + " (expect false) " + SecretCityUnlock.DebugSnapshot());
        if (c)
            Debug.LogError("[Redline] VERIFY FAIL: unlock survived Play Mode reset (must be session-only).");
        else
            Debug.Log("[Redline] VERIFY PASS: unlock is session-only; Balada hidden again after restart.");
    }
}
