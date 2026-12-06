using UnityEngine;

/// <summary>
/// Gamepad menu focus: stick/D-pad moves highlight; Cross activates; mouse still works.
/// Call BeginGroup when drawing a button column; FocusButton wraps each control.
/// </summary>
public static class RedlineMenuFocus
{
    static int focus;
    static int count;
    static bool activate;
    static bool groupOpen;
    static int lastNavFrame = -1;

    public static void BeginGroup(int itemCount, ref int persistentFocus)
    {
        groupOpen = true;
        count = Mathf.Max(0, itemCount);
        if (count <= 0) { groupOpen = false; return; }

        // Navigate once per frame (OnGUI runs multiple event types).
        if (Time.frameCount != lastNavFrame)
        {
            lastNavFrame = Time.frameCount;
            int step = RedlineGamepad.MenuNavVerticalStep();
            if (step != 0)
            {
                persistentFocus = (persistentFocus + step + count * 8) % count;
                MenuUiSfx.TickHover("padfocus:" + persistentFocus, true);
            }
            activate = RedlineGamepad.CrossDown();
        }

        focus = ((persistentFocus % count) + count) % count;
        persistentFocus = focus;
    }

    public static void EndGroup() => groupOpen = false;

    /// <summary>True when this index is pad-focused.</summary>
    public static bool IsFocused(int index) => groupOpen && index == focus;

    /// <summary>True when Cross pressed on this focused index this frame.</summary>
    public static bool Activated(int index) => groupOpen && activate && index == focus;

    public static void DrawFocusFrame(Rect rect)
    {
        if (Event.current.type != EventType.Repaint) return;
        Color prev = GUI.color;
        GUI.color = new Color(0.95f, 0.35f, 0.28f, 0.55f);
        GUI.DrawTexture(new Rect(rect.x - 3f, rect.y - 3f, rect.width + 6f, 3f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x - 3f, rect.yMax, rect.width + 6f, 3f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x - 3f, rect.y, 3f, rect.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.xMax, rect.y, 3f, rect.height), Texture2D.whiteTexture);
        GUI.color = prev;
    }
}
