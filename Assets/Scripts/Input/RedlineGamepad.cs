using UnityEngine;
using UnityEngine.SceneManagement;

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
///
/// Drift reproduce path (level start left walk with idle hands):
/// 1) DPadHorizontal is bound to joystick axis 5. On many Windows/DS4/XInput layouts
///    that axis is NOT a real D-pad — it can rest near −1 while “idle”.
/// 2) MoveX() used to treat |axis|≥dead as left → constant padX=−1 → player drifts left.
/// 3) GetAxisRaw bypasses InputManager deadzone, so phantoms pass through easily.
/// Fix: per-axis “seen quiet then arm” gates; never-centered D-pad axes are ignored;
/// pad move stays 0 until a real press after a quiet sample (scene load resets gates).
/// </summary>
public static class RedlineGamepad
{
    const float StickDead = 0.45f;
    const float StickQuiet = 0.18f;
    const float DpadPress = 0.9f;
    const float DpadQuiet = 0.15f;
    const float TriggerDown = 0.35f;

    static float r2PrevFrame;
    static float menuNavYPrev;
    static float menuNavXPrev;

    // Move gates — reset on every scene load so level start never inherits phantom “pressed”.
    static bool stickSeenQuiet;
    static bool stickArmed;
    static bool dpadXSeenQuiet;
    static bool dpadXArmed;
    static bool dpadYSeenQuiet;
    static bool dpadYArmed;
    static bool dpadXRejected;
    static bool dpadYRejected;
    static bool hookedScenes;

    public static void StoreR2Sample(float value) => r2PrevFrame = value;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void HookSceneResets()
    {
        if (hookedScenes) return;
        hookedScenes = true;
        ResetMoveGates("boot");
        SceneManager.sceneLoaded += (_, __) => ResetMoveGates("sceneLoaded");
    }

    public static void ResetMoveGates(string reason = null)
    {
        stickSeenQuiet = false;
        stickArmed = false;
        dpadXSeenQuiet = false;
        dpadXArmed = false;
        dpadYSeenQuiet = false;
        dpadYArmed = false;
        dpadXRejected = false;
        dpadYRejected = false;
        menuNavXPrev = 0f;
        menuNavYPrev = 0f;
        if (!string.IsNullOrEmpty(reason))
            Debug.Log("[RedlineGamepad] move gates reset (" + reason + ") — pad move idle until quiet then press");
    }

    /// <summary>D-pad and left stick → move. Idle / unarmed returns exactly 0.</summary>
    public static float MoveX()
    {
        TickGates();
        float d = ReadDpadXArmed();
        if (d != 0f) return d;
        return ReadStickXArmed();
    }

    public static float MoveY()
    {
        TickGates();
        float d = ReadDpadYArmed();
        if (d != 0f) return d;
        return ReadStickYArmed();
    }

    /// <summary>R2 — hold for tool use (Space).</summary>
    public static bool ToolUseHeld() => ReadR2() >= TriggerDown;

    public static bool ToolUseDown() =>
        ReadR2() >= TriggerDown && r2PrevFrame < TriggerDown;

    /// <summary>Aim while spraying: stick / D-pad Y (same arming as move).</summary>
    public static float AimVertical()
    {
        TickGates();
        float d = ReadDpadYArmed();
        if (d != 0f) return d;
        float y = ReadStickYArmed();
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
        if (y < -0.55f && menuNavYPrev >= -0.55f) step = 1;
        else if (y > 0.55f && menuNavYPrev <= 0.55f) step = -1;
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
        TickGates();
        float d = ReadDpadYArmed();
        if (d != 0f) return d;
        return ReadStickYArmed();
    }

    static float MenuNavRawX()
    {
        TickGates();
        float d = ReadDpadXArmed();
        if (d != 0f) return d;
        return ReadStickXArmed();
    }

    static void TickGates()
    {
        float sx = StickAxisX();
        float sy = StickAxisY();
        float stickMag = Mathf.Max(Mathf.Abs(sx), Mathf.Abs(sy));
        if (stickMag <= StickQuiet)
            stickSeenQuiet = true;
        else if (stickSeenQuiet && stickMag >= StickDead)
            stickArmed = true;

        float dx = AxisRawSafe("DPadHorizontal");
        float dy = AxisRawSafe("DPadVertical");
        TickDpadAxis(dx, ref dpadXSeenQuiet, ref dpadXArmed, ref dpadXRejected, "DPadHorizontal");
        TickDpadAxis(dy, ref dpadYSeenQuiet, ref dpadYArmed, ref dpadYRejected, "DPadVertical");
    }

    static void TickDpadAxis(float raw, ref bool seenQuiet, ref bool armed, ref bool rejected, string name)
    {
        if (rejected) return;
        float a = Mathf.Abs(raw);
        if (a <= DpadQuiet)
        {
            seenQuiet = true;
            return;
        }
        // Still non-quiet since load and never centered → treat as phantom stuck axis (false left).
        if (!seenQuiet)
        {
            // Give a few frames? Immediate reject if strongly deflected without quiet.
            if (a >= DpadPress)
            {
                rejected = true;
                Debug.LogWarning("[RedlineGamepad] ignoring phantom " + name + " raw=" + raw.ToString("0.00") +
                                 " (never quiet after load — common axis-5 false left)");
            }
            return;
        }
        if (a >= DpadPress)
            armed = true;
    }

    static float ReadDpadXArmed()
    {
        if (dpadXRejected || !dpadXArmed) return 0f;
        float raw = AxisRawSafe("DPadHorizontal");
        if (Mathf.Abs(raw) < DpadPress) return 0f;
        return Mathf.Sign(raw);
    }

    static float ReadDpadYArmed()
    {
        if (dpadYRejected || !dpadYArmed) return 0f;
        float raw = AxisRawSafe("DPadVertical");
        if (Mathf.Abs(raw) < DpadPress) return 0f;
        return Mathf.Sign(raw);
    }

    static float ReadStickXArmed()
    {
        if (!stickArmed) return 0f;
        return DeadzoneAnalog(StickAxisX(), StickDead);
    }

    static float ReadStickYArmed()
    {
        if (!stickArmed) return 0f;
        return DeadzoneAnalog(StickAxisY(), StickDead);
    }

    static float StickAxisX() => AxisRawSafe("GamepadStickX");
    static float StickAxisY() => AxisRawSafe("GamepadStickY");

    static float DeadzoneAnalog(float v, float dead)
    {
        if (Mathf.Abs(v) <= dead) return 0f;
        float sign = Mathf.Sign(v);
        float mag = (Mathf.Abs(v) - dead) / (1f - dead);
        return sign * Mathf.Clamp01(mag);
    }

    static float ReadR2()
    {
        float a = AxisSafe("GamepadR2");
        if (a >= TriggerDown * 0.5f) return a;
        // Do not use GamepadR2Alt (axis 2) — often right-stick X, not a trigger.
        return a;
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
