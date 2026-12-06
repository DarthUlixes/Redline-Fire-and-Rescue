using UnityEngine;

/// <summary>
/// Gamepad menu focus: stick/D-pad moves highlight; Cross confirms; mouse still works.
/// Tick() must run from Update (not OnGUI) — GetKeyDown is unreliable inside OnGUI.
/// </summary>
public static class RedlineMenuFocus
{
    static int focus;
    static int count;
    static bool activateLatched;
    static bool groupOpen;

    /// <summary>Call once per frame from Update while a menu is showing.</summary>
    public static void Tick(int itemCount, ref int persistentFocus)
    {
        count = Mathf.Max(0, itemCount);
        groupOpen = count > 0;
        if (!groupOpen)
        {
            activateLatched = false;
            return;
        }

        persistentFocus = ((persistentFocus % count) + count) % count;
        int step = RedlineGamepad.MenuNavVerticalStep();
        if (step != 0)
        {
            persistentFocus = (persistentFocus + step + count * 8) % count;
            MenuUiSfx.TickHover("padfocus:" + persistentFocus, true);
        }

        focus = persistentFocus;

        // Main menu / pause: Options AND Cross both confirm focused item.
        if (RedlineGamepad.CrossDown() || RedlineGamepad.EnterDown())
            activateLatched = true;
    }

    /// <summary>Horizontal menus (end buttons): also accept left/right stick.</summary>
    public static void TickHorizontal(int itemCount, ref int persistentFocus)
    {
        Tick(itemCount, ref persistentFocus);
        if (!groupOpen) return;
        int hx = RedlineGamepad.MenuNavHorizontalStep();
        if (hx == 0) return;
        persistentFocus = hx > 0 ? Mathf.Min(count - 1, persistentFocus + 1) : Mathf.Max(0, persistentFocus - 1);
        focus = persistentFocus;
        MenuUiSfx.TickHover("padfocus:" + persistentFocus, true);
    }

    public static void EndGroup() => groupOpen = false;

    public static int FocusIndex => focus;

    public static bool IsFocused(int index) => groupOpen && count > 0 && index == focus;

    /// <summary>True once when Cross/Enter confirmed the focused index; consumes the latch.</summary>
    public static bool TakeActivate(int index)
    {
        if (!activateLatched || !groupOpen || index != focus) return false;
        activateLatched = false;
        return true;
    }

    /// <summary>Peek without consuming (for SFX).</summary>
    public static bool WouldActivate(int index) =>
        activateLatched && groupOpen && index == focus;

    /// <summary>Consume any pending activate (e.g. after handling in Update).</summary>
    public static bool TakeAnyActivate(out int index)
    {
        index = focus;
        if (!activateLatched || !groupOpen) return false;
        activateLatched = false;
        return true;
    }

    public static void ClearActivate() => activateLatched = false;

    /// <summary>Close focus so it cannot affect gameplay after leaving a menu.</summary>
    public static void Close()
    {
        groupOpen = false;
        count = 0;
        activateLatched = false;
    }

    public static void DrawFocusFrame(Rect rect)
    {
        if (Event.current == null || Event.current.type != EventType.Repaint) return;
        Color prev = GUI.color;
        GUI.color = new Color(0.95f, 0.35f, 0.28f, 0.55f);
        GUI.DrawTexture(new Rect(rect.x - 3f, rect.y - 3f, rect.width + 6f, 3f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x - 3f, rect.yMax, rect.width + 6f, 3f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x - 3f, rect.y, 3f, rect.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.xMax, rect.y, 3f, rect.height), Texture2D.whiteTexture);
        GUI.color = prev;
    }
}
