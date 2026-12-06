using UnityEngine;

/// <summary>Advances gamepad edge detectors once per frame (R2).</summary>
public sealed class RedlineGamepadTicker : MonoBehaviour
{
    static RedlineGamepadTicker instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("RedlineGamepadTicker");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<RedlineGamepadTicker>();
    }

    void LateUpdate()
    {
        float r2 = 0f;
        try { r2 = Input.GetAxis("GamepadR2"); }
        catch { /* missing */ }
        RedlineGamepad.StoreR2Sample(r2);
    }
}
