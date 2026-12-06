using UnityEngine;

/// <summary>
/// Optional DualShock 4 via classic Input Manager (no Input System package).
/// Keyboard bindings stay unchanged — callers OR these in.
///
/// Remap:
/// - D-pad (+ left stick) → move (WASD)
/// - R2 → attack / Space tool use
/// - Options → Enter (confirm)
/// - L1 / R1 → prev / next tool
/// - Square → nozzle CHORRO (Straight)
/// - Triangle → nozzle NIEBLA (Fog)
/// - Circle → Esc (pause / back)
/// - Cross → menu confirm / activate focused button
/// </summary>
public static class RedlineGamepad
{
    const float StickDead = 0.35f;
    const float DpadDead = 0.5f;
    const float TriggerDown = 0.35f;

    static float r2PrevFrame;
    static float menuNavYPrev;
    static float menuNavXPrev;

    public static void StoreR2Sample(float value) => r2PrevFrame = value;

    /// <summary>D-pad and left stick → move.</summary>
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

    /// <summary>R2 — hold for tool use (Space).</summary>
    public static bool ToolUseHeld() => ReadR2() >= TriggerDown;

    public static bool ToolUseDown() =>
        ReadR2() >= TriggerDown && r2PrevFrame < TriggerDown;

    /// <summary>Aim while spraying: stick / D-pad Y.</summary>
    public static float AimVertical()
    {
        float d = AxisRawSafe("DPadVertical");
        if (Mathf.Abs(d) > DpadDead) return Mathf.Sign(d);
        float y = Input.GetAxisRaw("Vertical");
        return Mathf.Abs(y) > StickDead ? Mathf.Sign(y) : 0f;
    }

    public static bool ToolPrevDown() => Input.GetKeyDown(KeyCode.JoystickButton4); // L1
    public static bool ToolNextDown() => Input.GetKeyDown(KeyCode.JoystickButton5); // R1

    public static bool NozzleChorroDown() => Input.GetKeyDown(KeyCode.JoystickButton2); // Square
    public static bool NozzleNieblaDown() => Input.GetKeyDown(KeyCode.JoystickButton3); // Triangle

    /// <summary>Circle → Esc.</summary>
    public static bool PauseDown() => Input.GetKeyDown(KeyCode.JoystickButton1);

    /// <summary>Options → Enter.</summary>
    public static bool EnterDown() =>
        Input.GetKeyDown(KeyCode.JoystickButton7) || Input.GetKeyDown(KeyCode.JoystickButton9);

    /// <summary>Cross → menu click / confirm focused control.</summary>
    public static bool CrossDown() => Input.GetKeyDown(KeyCode.JoystickButton0);

    /// <summary>Dialogue: Options (Enter) or Cross.</summary>
    public static bool ConfirmDown() => EnterDown() || CrossDown();

    /// <summary>Menu nav vertical edge (−1 = up / +1 = down).</summary>
    public static int MenuNavVerticalStep()
    {
        float y = MenuNavRawY();
        // Stick/D-pad: up is positive on our Vertical (inverted axis) after invert — DPadVertical invert=1
        // so up reads positive. For menus: up = previous item (−1), down = next (+1).
        int step = 0;
        if (y < -0.55f && menuNavYPrev >= -0.55f) step = 1;  // down
        else if (y > 0.55f && menuNavYPrev <= 0.55f) step = -1; // up
        menuNavYPrev = y;
        return step;
    }

    public static int MenuNavHorizontalStep()
    {
        float x = MenuNavRawX();
        int step = 0;
        if (x > 0.55f && menuNavXPrev <= 0.55f) step = 1;
        else if (x < -0.55f && menuNavXPrev >= -0.55f) step = -1;
        menuNavXPrev = x;
        return step;
    }

    static float MenuNavRawY()
    {
        float d = AxisRawSafe("DPadVertical");
        if (Mathf.Abs(d) > DpadDead) return d;
        float y = Input.GetAxisRaw("Vertical");
        return Mathf.Abs(y) > StickDead ? y : 0f;
    }

    static float MenuNavRawX()
    {
        float d = AxisRawSafe("DPadHorizontal");
        if (Mathf.Abs(d) > DpadDead) return d;
        float x = Input.GetAxisRaw("Horizontal");
        return Mathf.Abs(x) > StickDead ? x : 0f;
    }

    static float ReadR2()
    {
        float a = AxisSafe("GamepadR2");
        float b = AxisSafe("GamepadR2Alt");
        return Mathf.Max(a, b);
    }

    static float AxisRawSafe(string name)
    {
        try { return Input.GetAxisRaw(name); }
        catch { return 0f; }
    }

    static float AxisSafe(string name)
    {
        try { return Input.GetAxis(name); }
        catch { return 0f; }
    }
}
