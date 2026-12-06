using UnityEngine;

/// <summary>Advances gamepad edge detectors once per frame (R2, menu nav).</summary>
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

    float r2Sample;

    void LateUpdate()
    {
        // Sample after gameplay Update so ToolUseDown edge uses prior-frame value.
        RedlineGamepad.StoreR2Sample(ReadR2Live());
    }

    static float ReadR2Live()
    {
        try
        {
            float a = Input.GetAxis("GamepadR2");
            float b = Input.GetAxis("GamepadR2Alt");
            return Mathf.Max(a, b);
        }
        catch { return 0f; }
    }
}
