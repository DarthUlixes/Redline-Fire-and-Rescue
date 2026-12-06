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
    // Stick: Ignore phantom/noise. GetAxisRaw bypasses InputManager deadzone.
    const float StickDead = 0.42f;
    // D-pad axes often float mid-range on mis-mapped drivers — only accept near-full deflection.
    const float DpadDead = 0.85f;
    const float TriggerDown = 0.35f;

    static float r2PrevFrame;
    static float menuNavYPrev;
    static float menuNavXPrev;

    public static void StoreR2Sample(float value) => r2PrevFrame = value;

    /// <summary>D-pad and left stick → move. Idle returns exactly 0.</summary>
    public static float MoveX()
    {
        float d = DeadzoneDigital(AxisRawSafe("DPadHorizontal"), DpadDead);
        if (d != 0f) return d;
        return DeadzoneAnalog(StickAxisX(), StickDead);
    }

    public static float MoveY()
    {
        float d = DeadzoneDigital(AxisRawSafe("DPadVertical"), DpadDead);
        if (d != 0f) return d;
        return DeadzoneAnalog(StickAxisY(), StickDead);
    }

    /// <summary>R2 — hold for tool use (Space).</summary>
    public static bool ToolUseHeld() => ReadR2() >= TriggerDown;

    public static bool ToolUseDown() =>
        ReadR2() >= TriggerDown && r2PrevFrame < TriggerDown;

    /// <summary>Aim while spraying: stick / D-pad Y.</summary>
    public static float AimVertical()
    {
        float d = DeadzoneDigital(AxisRawSafe("DPadVertical"), DpadDead);
        if (d != 0f) return d;
        float y = DeadzoneAnalog(StickAxisY(), StickDead);
        return y == 0f ? 0f : Mathf.Sign(y);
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

    /// <summary>Cross / South face → menu click / confirm focused control.</summary>
    public static bool CrossDown()
    {
        // JoystickButton0 = any pad South (XInput A / DS4 Cross via DS4Windows).
        // Do NOT use Input "Submit" — that also binds keyboard Space/Return.
        return Input.GetKeyDown(KeyCode.JoystickButton0)
            || Input.GetKeyDown(KeyCode.Joystick1Button0)
            || Input.GetKeyDown(KeyCode.Joystick2Button0)
            || Input.GetKeyDown(KeyCode.Joystick3Button0)
            || Input.GetKeyDown(KeyCode.Joystick4Button0);
    }

    /// <summary>Dialogue: Options (Enter) or Cross.</summary>
    public static bool ConfirmDown() => EnterDown() || CrossDown();

    /// <summary>Menu nav vertical edge (−1 = up / +1 = down).</summary>
    public static int MenuNavVerticalStep()
    {
        float y = MenuNavRawY();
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
        float d = DeadzoneDigital(AxisRawSafe("DPadVertical"), DpadDead);
        if (d != 0f) return d;
        return DeadzoneAnalog(StickAxisY(), StickDead);
    }

    static float MenuNavRawX()
    {
        float d = DeadzoneDigital(AxisRawSafe("DPadHorizontal"), DpadDead);
        if (d != 0f) return d;
        return DeadzoneAnalog(StickAxisX(), StickDead);
    }

    /// <summary>Left stick — dedicated joystick axes (never merge keyboard Horizontal).</summary>
    static float StickAxisX() => AxisRawSafe("GamepadStickX");

    static float StickAxisY() => AxisRawSafe("GamepadStickY");

    static float DeadzoneAnalog(float v, float dead)
    {
        if (Mathf.Abs(v) <= dead) return 0f;
        // Rescale so leaving deadzone maps smoothly toward ±1.
        float sign = Mathf.Sign(v);
        float mag = (Mathf.Abs(v) - dead) / (1f - dead);
        return sign * Mathf.Clamp01(mag);
    }

    static float DeadzoneDigital(float v, float dead) =>
        Mathf.Abs(v) >= dead ? Mathf.Sign(v) : 0f;

    static float ReadR2()
    {
        float a = AxisSafe("GamepadR2");
        // Only use Alt if primary is quiet — Alt (axis 2) can be RS X on some pads.
        if (a >= TriggerDown * 0.5f) return a;
        float b = AxisSafe("GamepadR2Alt");
        // Require harder press on alt to avoid phantom from wrong-mapped stick axis.
        return b >= TriggerDown ? b : a;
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
