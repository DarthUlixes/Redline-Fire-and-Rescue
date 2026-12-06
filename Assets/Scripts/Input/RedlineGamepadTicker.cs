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

    void Update()
    {
        // Before OnGUI / most gameplay: switch prompt icons to last keyboard vs pad input.
        RedlineGamepad.TickPromptDevice();
    }

    void LateUpdate()
    {
        // Store composite R2 (XInput + DI axes/button) after gameplay Update for edge detect.
        RedlineGamepad.StoreR2Sample(RedlineGamepad.SampleR2());
    }
}
