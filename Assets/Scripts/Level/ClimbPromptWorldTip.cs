using UnityEngine;

/// <summary>
/// World stair tip: keyboard [W]↑ [S]↓, or pad-friendly stick copy when a DualShock is connected.
/// </summary>
public class ClimbPromptWorldTip : MonoBehaviour
{
    TextMesh label;
    bool lastPad;

    public void Bind(TextMesh tm)
    {
        label = tm;
        Refresh(force: true);
    }

    void Awake()
    {
        if (label == null)
            label = GetComponent<TextMesh>();
        Refresh(force: true);
    }

    void Update() => Refresh(force: false);

    void Refresh(bool force)
    {
        if (label == null) return;
        bool pad = RedlinePromptIcons.PreferPad;
        if (!force && pad == lastPad) return;
        lastPad = pad;
        label.text = pad ? "ESCALERAS\nStick ↑ ↓" : "ESCALERAS\n[W]↑ [S]↓";
    }
}
