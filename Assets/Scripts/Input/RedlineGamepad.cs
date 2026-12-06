using UnityEngine;

/// <summary>
/// Optional DualShock 4 / generic gamepad via classic Input Manager (no Input System package).
/// Keyboard bindings stay authoritative; callers OR these in beside existing KeyCode checks.
///
/// Map (XInput / DS4Windows; works with many DirectInput pads):
/// - Left stick / D-pad → move
/// - Cross / A → tool use (Space) — buttons 0 and 1 accepted
/// - Stick / D-pad up-down while tool-use held → hose aim
/// - Square/X → tool 1 · Triangle/Y → tool 2 · LB/RB → cycle tools (reaches tool 3+)
/// - Options / Start → pause (Esc)
/// </summary>
public static class RedlineGamepad
{
    const float StickDead = 0.35f;
    const float DpadDead = 0.5f;

    public static float MoveX()
    {
        float d = AxisRawSafe("DPadHorizontal");
        if (Mathf.Abs(d) > DpadDead) return Mathf.Sign(d);
        float x = Input.GetAxisRaw("Horizontal");
        return Mathf.Abs(x) > StickDead ? x : 0f;
    }

    public static float MoveY()
    {
        float d = AxisRawSafe("DPadVertical");
        if (Mathf.Abs(d) > DpadDead) return Mathf.Sign(d);
        float y = Input.GetAxisRaw("Vertical");
        return Mathf.Abs(y) > StickDead ? y : 0f;
    }

    /// <summary>Cross / A — hold for tool use.</summary>
    public static bool ToolUseHeld() =>
        Input.GetKey(KeyCode.JoystickButton0) || Input.GetKey(KeyCode.JoystickButton1);

    public static bool ToolUseDown() =>
        Input.GetKeyDown(KeyCode.JoystickButton0) || Input.GetKeyDown(KeyCode.JoystickButton1);

    /// <summary>Aim while spraying (+1 up / −1 down).</summary>
    public static float AimVertical()
    {
        float d = AxisRawSafe("DPadVertical");
        if (Mathf.Abs(d) > DpadDead) return Mathf.Sign(d);
        float y = Input.GetAxisRaw("Vertical");
        return Mathf.Abs(y) > StickDead ? Mathf.Sign(y) : 0f;
    }

    /// <summary>Square / X → tool slot 1.</summary>
    public static bool Tool1Down() => Input.GetKeyDown(KeyCode.JoystickButton2);

    /// <summary>Triangle / Y → tool slot 2.</summary>
    public static bool Tool2Down() => Input.GetKeyDown(KeyCode.JoystickButton3);

    /// <summary>LB → previous tool.</summary>
    public static bool ToolPrevDown() => Input.GetKeyDown(KeyCode.JoystickButton4);

    /// <summary>RB → next tool (reaches axe / slot 3+).</summary>
    public static bool ToolNextDown() => Input.GetKeyDown(KeyCode.JoystickButton5);

    public static bool PauseDown() =>
        Input.GetKeyDown(KeyCode.JoystickButton7) || Input.GetKeyDown(KeyCode.JoystickButton9);

    public static bool ConfirmDown() =>
        Input.GetKeyDown(KeyCode.JoystickButton0) || Input.GetButtonDown("Submit");

    static float AxisRawSafe(string name)
    {
        try { return Input.GetAxisRaw(name); }
        catch { return 0f; }
    }
}
