using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Optional DualShock 4 via classic Input Manager (no Input System package).
/// Keyboard bindings stay unchanged — callers OR these in.
///
/// GAMEPLAY MOVE (nuclear anti-drift):
/// - Digital only by default: joystick D-pad BUTTONS 12–15 (SDL/XInput), never axes.
/// - Continuous axes (Horizontal, GamepadStickX, DPadHorizontal, any GetAxis*) are
///   NEVER applied to MoveX/MoveY unless stick analog is explicitly armed.
/// - Stick analog arms only after quiet + (|dx|&gt;0.85 pulse OR recent face/shoulder),
///   then hard-deadzones to ±1. Prefer digital until then.
///
/// Drift reproduce (pre-nuclear): axis-5 DPadHorizontal rested near −1 → MoveX=−1.
/// </summary>
public static class RedlineGamepad
{
    const float StickHardDead = 0.55f;
    const float StickArmPulse = 0.85f;
    const float StickQuiet = 0.12f;
    const float TriggerDown = 0.25f;
    const float FaceWindow = 0.45f;

    // SDL / XInput extended digital D-pad button indices
    const int BtnDpadUp = 12;
    const int BtnDpadDown = 13;
    const int BtnDpadLeft = 14;
    const int BtnDpadRight = 15;

    static float r2PrevFrame;
    static float menuNavYPrev;
    static float menuNavXPrev;

    static bool stickSeenQuiet;
    static bool stickAnalogArmed;
    static float lastFaceOrShoulderTime = -999f;
    static bool hookedScenes;
    static int lastPhantomLogFrame = -999;
    static int lastApplyLogFrame = -999;
    static string lastMoveSourceX = "none";
    static bool? psDirectInputLayout; // null = not probed yet

    public static void StoreR2Sample(float value) => r2PrevFrame = value;
    public static string LastMoveSourceX => lastMoveSourceX;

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
        stickAnalogArmed = false;
        lastFaceOrShoulderTime = -999f;
        menuNavXPrev = 0f;
        menuNavYPrev = 0f;
        lastMoveSourceX = "none";
        psDirectInputLayout = null; // re-probe pad names after load
        if (!string.IsNullOrEmpty(reason))
            Debug.Log("[RedlineGamepad] DIGITAL-ONLY move until stick armed (" + reason + ")");
    }

    /// <summary>
    /// Gameplay move X — digital D-pad buttons, optional hard-armed stick.
    /// Never applies DPadHorizontal / Horizontal / GetAxis directly.
    /// </summary>
    public static float MoveX()
    {
        TickStickArming();
        LogPhantomLeftSources();

        float digital = DigitalDpadX();
        if (digital != 0f)
        {
            lastMoveSourceX = digital < 0f ? "dpadBtn14_left" : "dpadBtn15_right";
            LogAppliedLeft(digital);
            return digital;
        }

        float stick = ArmedStickX();
        if (stick != 0f)
        {
            lastMoveSourceX = stick < 0f ? "stickArmed_left" : "stickArmed_right";
            LogAppliedLeft(stick);
            return stick;
        }

        lastMoveSourceX = "none";
        return 0f;
    }

    public static float MoveY()
    {
        TickStickArming();
        float digital = DigitalDpadY();
        if (digital != 0f) return digital;
        return ArmedStickY();
    }

    /// <summary>R2 held = Space tool use (XInput RT axis + DI R2 axis/button).</summary>
    public static bool ToolUseHeld() => SampleR2() >= TriggerDown;

    public static bool ToolUseDown() =>
        SampleR2() >= TriggerDown && r2PrevFrame < TriggerDown;

    /// <summary>Composite 0..1 R2 for ticker edge detect.</summary>
    public static float SampleR2() => ReadR2();

    public static float AimVertical()
    {
        TickStickArming();
        float d = DigitalDpadY();
        if (d != 0f) return d;
        float y = ArmedStickY();
        return y == 0f ? 0f : Mathf.Sign(y);
    }

    public static bool ToolPrevDown() => JoyDown(4);
    public static bool ToolNextDown() => JoyDown(5);

    // Face buttons: XInput (DS4Windows) vs DirectInput native DualShock differ.
    // XInput: 0=Cross/A 1=Circle/B 2=Square/X 3=Triangle/Y
    // DI DS4: 0=Square 1=Cross 2=Circle 3=Triangle
    public static bool NozzleChorroDown() => JoyDown(UsesPsDirectInputLayout() ? 0 : 2); // Square → CHORRO
    public static bool NozzleNieblaDown() => JoyDown(3); // Triangle → NIEBLA/cono

    /// <summary>
    /// DualShock touchpad click (hold) — hydrant refill.
    /// DI/SDL usually button 13; also accept 6 on some DS4Windows maps.
    /// </summary>
    public static bool TouchpadHeld() => JoyHeld(13) || JoyHeld(6);

    public static bool TouchpadDown() => JoyDown(13) || JoyDown(6);

    /// <summary>Circle → Esc / menu back (not Options — Options is level pause).</summary>
    public static bool PauseDown() => JoyDown(UsesPsDirectInputLayout() ? 2 : 1);

    /// <summary>Options / Start button.</summary>
    public static bool EnterDown() => JoyDown(7) || JoyDown(9);

    /// <summary>In-level pause toggle: Circle or Options (same as Esc).</summary>
    public static bool LevelPauseDown() => PauseDown() || EnterDown();

    /// <summary>Cross / South → menu confirm.</summary>
    public static bool CrossDown() => JoyDown(UsesPsDirectInputLayout() ? 1 : 0);

    public static bool ConfirmDown() => EnterDown() || CrossDown();

    /// <summary>
    /// Main/level-select confirm: Options or Cross (layout-aware).
    /// Call only after MenuBackDown was false this frame.
    /// </summary>
    public static bool MenuConfirmDown()
    {
        if (EnterDown()) return true;
        return CrossDown();
    }

    /// <summary>
    /// Main/level-select back: Circle only (layout-aware).
    /// Do not use Input "Cancel" on PS DirectInput — that binds joy btn1 which is Cross there.
    /// </summary>
    public static bool MenuBackDown() => PauseDown();

    /// <summary>
    /// Any joystick button 0–19 down (face, shoulders, Options, Share, D-pad btns, etc.).
    /// Does not read stick/trigger axes — safe for BootTitle without drift auto-skip.
    /// </summary>
    public static bool AnyJoystickButtonDown()
    {
        for (int b = 0; b <= 19; b++)
        {
            if (JoyDown(b)) return true;
        }
        return false;
    }

    /// <summary>
    /// True for native DualShock/DualSense DirectInput names (not Xbox/XInput spoof).
    /// Wrong layout made Cross look like “back” and Circle do nothing on main menu.
    /// </summary>
    public static bool UsesPsDirectInputLayout()
    {
        if (psDirectInputLayout.HasValue) return psDirectInputLayout.Value;

        bool di = false;
        bool sawXbox = false;
        try
        {
            string[] names = Input.GetJoystickNames();
            for (int i = 0; i < names.Length; i++)
            {
                string n = names[i];
                if (string.IsNullOrEmpty(n)) continue;
                string lower = n.ToLowerInvariant();
                if (lower.Contains("xbox") || lower.Contains("xinput") || lower.Contains("360") ||
                    lower.Contains("gamepad") && lower.Contains("microsoft"))
                {
                    sawXbox = true;
                    continue;
                }
                if (lower.Contains("wireless controller") || lower.Contains("dualshock") ||
                    lower.Contains("dualsense") || lower.Contains("ps4") || lower.Contains("ps5") ||
                    lower.Contains("sony interactive"))
                {
                    di = true;
                    Debug.Log("[RedlineGamepad] PS DirectInput face layout via \"" + n + "\"");
                }
            }
        }
        catch { di = false; }

        // DS4Windows often exposes both; prefer XInput if an Xbox pad is present.
        if (sawXbox) di = false;

        psDirectInputLayout = di;
        if (!di)
            Debug.Log("[RedlineGamepad] XInput face layout (Cross=btn0 Circle=btn1)");
        return di;
    }

    public static void InvalidatePadLayoutCache() => psDirectInputLayout = null;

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
        float d = DigitalDpadY();
        if (d != 0f) return d;
        TickStickArming();
        return ArmedStickY();
    }

    static float MenuNavRawX()
    {
        float d = DigitalDpadX();
        if (d != 0f) return d;
        TickStickArming();
        return ArmedStickX();
    }

    static float DigitalDpadX()
    {
        float x = 0f;
        if (JoyHeld(BtnDpadLeft)) x -= 1f;
        if (JoyHeld(BtnDpadRight)) x += 1f;
        return Mathf.Clamp(x, -1f, 1f);
    }

    static float DigitalDpadY()
    {
        float y = 0f;
        if (JoyHeld(BtnDpadDown)) y -= 1f;
        if (JoyHeld(BtnDpadUp)) y += 1f;
        return Mathf.Clamp(y, -1f, 1f);
    }

    static bool JoyHeld(int button) => Joy(button, down: false);
    static bool JoyDown(int button) => Joy(button, down: true);

    static bool Joy(int button, bool down)
    {
        if (button < 0 || button > 19) return false;
        // JoystickButton0..19 and Joystick1..4Button0..19 are contiguous blocks.
        if (Key(KeyCode.JoystickButton0, button, down)) return true;
        if (Key(KeyCode.Joystick1Button0, button, down)) return true;
        if (Key(KeyCode.Joystick2Button0, button, down)) return true;
        if (Key(KeyCode.Joystick3Button0, button, down)) return true;
        if (Key(KeyCode.Joystick4Button0, button, down)) return true;
        return false;
    }

    static bool Key(KeyCode baseCode, int offset, bool down)
    {
        var code = (KeyCode)((int)baseCode + offset);
        return down ? Input.GetKeyDown(code) : Input.GetKey(code);
    }

    static void TickStickArming()
    {
        if (AnyFaceOrShoulderHeld())
            lastFaceOrShoulderTime = Time.unscaledTime;

        // Peek axes ONLY for arming / diagnostics — never applied until armed.
        float sx = PeekAxisRaw("GamepadStickX");
        float sy = PeekAxisRaw("GamepadStickY");
        float mag = Mathf.Max(Mathf.Abs(sx), Mathf.Abs(sy));

        if (mag <= StickQuiet)
            stickSeenQuiet = true;

        if (stickAnalogArmed) return;
        if (!stickSeenQuiet) return;

        bool pulse = mag >= StickArmPulse;
        bool recentFace = (Time.unscaledTime - lastFaceOrShoulderTime) <= FaceWindow;
        if (pulse || (recentFace && mag >= StickHardDead))
        {
            stickAnalogArmed = true;
            Debug.Log("[RedlineGamepad] stick analog ARMED pulse=" + pulse + " face=" + recentFace +
                      " mag=" + mag.ToString("0.00"));
        }
    }

    static bool AnyFaceOrShoulderHeld() =>
        JoyHeld(0) || JoyHeld(1) || JoyHeld(2) || JoyHeld(3) || JoyHeld(4) || JoyHeld(5);

    static float ArmedStickX()
    {
        if (!stickAnalogArmed) return 0f;
        float v = PeekAxisRaw("GamepadStickX");
        if (Mathf.Abs(v) < StickHardDead) return 0f;
        return Mathf.Sign(v);
    }

    static float ArmedStickY()
    {
        if (!stickAnalogArmed) return 0f;
        float v = PeekAxisRaw("GamepadStickY");
        if (Mathf.Abs(v) < StickHardDead) return 0f;
        return Mathf.Sign(v);
    }

    static void LogAppliedLeft(float x)
    {
        if (x >= 0f) return;
        if (Time.frameCount - lastApplyLogFrame < 60) return;
        lastApplyLogFrame = Time.frameCount;
        Debug.Log("[RedlineGamepad] applied LEFT move source=" + lastMoveSourceX);
    }

    /// <summary>Log axis phantoms that would have caused left if still trusted.</summary>
    static void LogPhantomLeftSources()
    {
        if (Time.frameCount - lastPhantomLogFrame < 90) return;

        float dpadAxis = PeekAxisRaw("DPadHorizontal");
        float stickAxis = PeekAxisRaw("GamepadStickX");
        float horiz = PeekAxisRaw("Horizontal");

        bool dpadPhantom = dpadAxis < -0.4f;
        bool stickPhantom = !stickAnalogArmed && stickAxis < -0.4f;
        bool horizPhantom = horiz < -0.4f && !Input.GetKey(KeyCode.A) && !Input.GetKey(KeyCode.LeftArrow);

        if (!(dpadPhantom || stickPhantom || horizPhantom)) return;

        lastPhantomLogFrame = Time.frameCount;
        Debug.LogWarning(
            "[RedlineGamepad] BLOCKED phantom LEFT (not in MoveX):" +
            (dpadPhantom ? " DPadHorizontal=" + dpadAxis.ToString("0.00") : "") +
            (stickPhantom ? " GamepadStickX=" + stickAxis.ToString("0.00") + "(unarmed)" : "") +
            (horizPhantom ? " Horizontal=" + horiz.ToString("0.00") : "") +
            " | MoveXSource=" + lastMoveSourceX);
    }

    /// <summary>
    /// R2 as 0..1: XInput RT (axis 9); DI R2 axes 4/5 (−1..1) + DI button 7.
    /// DI axes are not read on XInput (axis 5 is often D-pad there).
    /// </summary>
    static float ReadR2()
    {
        float best = TriggerTo01(PeekAxis("GamepadR2")); // XInput RT axis 9

        if (UsesPsDirectInputLayout())
        {
            best = Mathf.Max(best, TriggerTo01(PeekAxis("GamepadR2Di")));    // DI axis 5
            best = Mathf.Max(best, TriggerTo01(PeekAxis("GamepadR2DiAlt"))); // DI axis 4
            // DI R2 digital button (Options is 9 on DI — safe).
            if (JoyHeld(7)) best = 1f;
        }

        return best;
    }

    /// <summary>Map raw trigger axis to 0..1 (handles DI idle-at-−1 and XInput 0..1).</summary>
    static float TriggerTo01(float raw)
    {
        if (float.IsNaN(raw) || float.IsInfinity(raw)) return 0f;
        // DirectInput L2/R2 frequently rest at −1 and press toward +1.
        if (raw < -0.02f)
            return Mathf.Clamp01((raw + 1f) * 0.5f);
        return Mathf.Clamp01(raw);
    }

    static float PeekAxis(string name)
    {
        try { return Input.GetAxis(name); }
        catch { return 0f; }
    }

    static float PeekAxisRaw(string name)
    {
        try { return Input.GetAxisRaw(name); }
        catch { return 0f; }
    }
}
