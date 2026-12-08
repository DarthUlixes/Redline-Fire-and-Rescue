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

    static int lastR2ProbeFrame = -999;
    static bool loggedToolUsePad;

    /// <summary>True while a director reports an interactive dialogue/confirm overlay.</summary>
    static bool dialogueBlocksCrossTool;
    /// <summary>After dialogue consumes Cross (or closes while held), ignore Cross-as-tool until release.</summary>
    static bool crossToolLatchUntilRelease;
    static bool wasDialogueBlockingCrossTool;

    /// <summary>
    /// Call every frame from level directors. When true, Cross advances dialogue only —
    /// it must not count as tool use. On open→closed while Cross is down, latches until release
    /// so the same press cannot spray on the closing frame.
    /// </summary>
    public static void SetDialogueBlocksCrossTool(bool dialogueOpen)
    {
        if (dialogueOpen)
        {
            dialogueBlocksCrossTool = true;
            if (CrossHeld() || CrossDown())
                crossToolLatchUntilRelease = true;
        }
        else
        {
            if (wasDialogueBlockingCrossTool && (CrossHeld() || CrossDown()))
                crossToolLatchUntilRelease = true;
            dialogueBlocksCrossTool = false;
        }

        wasDialogueBlockingCrossTool = dialogueOpen;
        if (!CrossHeld())
            crossToolLatchUntilRelease = false;
    }

    static bool CrossCountsAsToolHeld()
    {
        if (!CrossHeld())
        {
            crossToolLatchUntilRelease = false;
            return false;
        }
        if (dialogueBlocksCrossTool || crossToolLatchUntilRelease)
            return false;
        return true;
    }

    static bool CrossCountsAsToolDown()
    {
        if (!CrossDown()) return false;
        if (dialogueBlocksCrossTool || crossToolLatchUntilRelease) return false;
        return true;
    }

    /// <summary>
    /// Held = pad tool use (hose/ext/axe). R2 always; Cross unless dialogue is consuming confirm
    /// (or latched until Cross release after that confirm). Circle never tools.
    /// Keyboard Space stays in EquipmentSystem / combat.
    /// </summary>
    public static bool ToolUseHeld()
    {
        float r2 = SampleR2();
        bool r2Held = r2 >= TriggerDown;
        bool crossHeld = CrossCountsAsToolHeld();
        if (r2Held || crossHeld)
            MaybeLogR2Probe(r2, crossHeld);
        return r2Held || crossHeld;
    }

    public static bool ToolUseDown()
    {
        float r2 = SampleR2();
        bool r2Edge = r2 >= TriggerDown && r2PrevFrame < TriggerDown;
        bool crossEdge = CrossCountsAsToolDown();
        if (r2Edge || crossEdge)
            MaybeLogR2Probe(r2, crossEdge);
        return r2Edge || crossEdge;
    }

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

    /// <summary>Circle → menu back only (NOT level pause, NOT attack).</summary>
    public static bool PauseDown() => JoyDown(UsesPsDirectInputLayout() ? 2 : 1);

    /// <summary>
    /// Options / Start. On DI, Options is btn9 only — btn7 is R2 and must not pause/confirm as Options.
    /// </summary>
    public static bool EnterDown()
    {
        if (UsesPsDirectInputLayout())
            return JoyDown(9); // Options; never btn7 (R2)
        return JoyDown(7) || JoyDown(9); // XInput Start / Options
    }

    /// <summary>In-level pause toggle: Options only (same as Esc). Not Circle, not R2.</summary>
    public static bool LevelPauseDown() => EnterDown();

    /// <summary>Cross / South → menu/dialogue confirm; also tool use when dialogue is not blocking.</summary>
    public static bool CrossDown() => JoyDown(UsesPsDirectInputLayout() ? 1 : 0);

    public static bool CrossHeld() => JoyHeld(UsesPsDirectInputLayout() ? 1 : 0);

    /// <summary>Pad confirm: Cross or Options (not Circle, not R2).</summary>
    public static bool ConfirmDown() => EnterDown() || CrossDown();

    /// <summary>
    /// Dialogue / medals advance: same as keyboard Enter or Space — plus Cross / Options.
    /// </summary>
    public static bool DialogueConfirmDown() =>
        Input.GetKeyDown(KeyCode.Return) ||
        Input.GetKeyDown(KeyCode.KeypadEnter) ||
        Input.GetKeyDown(KeyCode.Space) ||
        ConfirmDown();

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

    /// <summary>
    /// Any named joystick currently reported by Unity (DualShock, DS4Windows, etc.).
    /// Used to prefer DualShock prompt icons; keyboard remains fully playable when false.
    /// </summary>
    public static bool HasJoystickConnected()
    {
        try
        {
            string[] names = Input.GetJoystickNames();
            if (names == null) return false;
            for (int i = 0; i < names.Length; i++)
            {
                if (!string.IsNullOrEmpty(names[i]))
                    return true;
            }
        }
        catch { /* ignore */ }
        return false;
    }

    static bool promptPreferPad;

    /// <summary>
    /// Live prompt device: true after last meaningful input was pad; false after keyboard.
    /// Defaults to keyboard; never sticks permanently to pad just because a joystick is plugged in.
    /// </summary>
    public static bool PromptPreferPad => promptPreferPad;

    /// <summary>Call once per frame (ticker) so HUD/dialogue icons alternate with last input.</summary>
    public static void TickPromptDevice()
    {
        bool kb = PromptKeyboardActive();
        bool pad = HasJoystickConnected() && PromptPadActive();
        if (kb) promptPreferPad = false;
        if (pad) promptPreferPad = true;
        // Same-frame both: pad wins only if keyboard was not also active this frame.
        // Already applied above as kb then pad — if both, pad ends true. Prefer last-writer:
        // re-apply keyboard last when both so typing/WASD wins over stick drift same frame.
        if (kb && pad)
            promptPreferPad = false;
        // If pad face/shoulder edged this frame while WASD held, still show pad (user pressed a button).
        if (pad && PromptPadButtonEdge())
            promptPreferPad = true;
    }

    static bool PromptKeyboardActive()
    {
        // Movement / tools / interact / menus — not mouse look alone.
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D) ||
            Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow) ||
            Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow))
            return true;
        if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.LeftControl) ||
            Input.GetKey(KeyCode.RightControl) || Input.GetKey(KeyCode.C))
            return true;
        if (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.R) ||
            Input.GetKey(KeyCode.Escape) || Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter))
            return true;
        for (int i = 0; i <= 9; i++)
        {
            if (Input.GetKey(KeyCode.Alpha0 + i) || Input.GetKey(KeyCode.Keypad0 + i))
                return true;
        }
        return false;
    }

    static bool PromptPadActive()
    {
        if (Mathf.Abs(MoveX()) > 0.01f || Mathf.Abs(MoveY()) > 0.01f) return true;
        if (ToolUseHeld() || ToolPrevDown() || ToolNextDown()) return true;
        if (NozzleChorroDown() || NozzleNieblaDown()) return true;
        if (TouchpadHeld() || CrossHeld() || CrossDown() || PauseDown() || EnterDown()) return true;
        if (SampleR2() >= TriggerDown) return true;
        // Any face / shoulder held
        for (int b = 0; b <= 9; b++)
        {
            if (JoyHeld(b)) return true;
        }
        return DigitalDpadX() != 0f || DigitalDpadY() != 0f;
    }

    static bool PromptPadButtonEdge() =>
        ToolPrevDown() || ToolNextDown() || NozzleChorroDown() || NozzleNieblaDown() ||
        CrossDown() || PauseDown() || EnterDown() || ToolUseDown() || TouchpadDown() ||
        JoyDown(4) || JoyDown(5);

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
    /// </summary>
    static float ReadR2()
    {
        float best = TriggerTo01(PeekAxis("GamepadR2")); // XInput RT axis 9
        best = Mathf.Max(best, DiTriggerContribution("GamepadR2Di"));
        best = Mathf.Max(best, DiTriggerContribution("GamepadR2DiAlt"));

        // DI R2 digital button 7 (Options is 9 on DI — never treat 7 as Options).
        if (UsesPsDirectInputLayout() && JoyHeld(7))
            best = 1f;

        return best;
    }

    static float DiTriggerContribution(string axisName)
    {
        float raw = PeekAxis(axisName);
        float t = TriggerTo01(raw);
        if (t < TriggerDown) return 0f;
        if (UsesPsDirectInputLayout()) return t;
        // XInput layout: reject digital ±1 snaps (D-pad on axis 5/6); keep idle-at-−1 triggers.
        if (raw < -0.05f) return t;
        if (Mathf.Abs(raw) > 0.98f) return 0f;
        return t;
    }

    /// <summary>Dump axes 0–9 + buttons when R2/tool pad activity is seen (throttled).</summary>
    static void MaybeLogR2Probe(float r2, bool cross)
    {
        if (Time.frameCount - lastR2ProbeFrame < 45) return;
        lastR2ProbeFrame = Time.frameCount;

        var sb = new System.Text.StringBuilder(256);
        sb.Append("[RedlineGamepad] R2 probe r2=").Append(r2.ToString("0.00"));
        sb.Append(" cross=").Append(cross);
        sb.Append(" diLayout=").Append(UsesPsDirectInputLayout());
        sb.Append(" | axes:");
        for (int i = 0; i < 10; i++)
        {
            float v = PeekJoyAxisIndex(i);
            if (Mathf.Abs(v) < 0.05f) continue;
            sb.Append(' ').Append(i).Append('=').Append(v.ToString("0.00"));
        }
        sb.Append(" | btns:");
        for (int b = 0; b <= 15; b++)
        {
            if (!JoyHeld(b)) continue;
            sb.Append(' ').Append(b);
        }
        Debug.Log(sb.ToString());

        if (!loggedToolUsePad && (r2 >= TriggerDown || cross))
        {
            loggedToolUsePad = true;
            Debug.Log("[RedlineGamepad] pad TOOL USE active (R2 and/or Cross)");
        }
    }

    static float PeekJoyAxisIndex(int axisIndex)
    {
        // Named axes we know; fall back to raw GetAxis on numbered names if present.
        switch (axisIndex)
        {
            case 0: return PeekAxisRaw("GamepadStickX");
            case 1: return PeekAxisRaw("GamepadStickY");
            case 4: return PeekAxis("GamepadR2DiAlt");
            case 5: return PeekAxis("GamepadR2Di");
            case 9: return PeekAxis("GamepadR2");
            default: return 0f;
        }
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
