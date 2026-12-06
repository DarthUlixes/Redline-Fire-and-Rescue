using UnityEngine;

/// <summary>
/// Keyboard vs DualShock prompt icons for tutorials, dialogues, and level tips.
/// Pad icons only when a joystick is connected — keyboard stays default / optional pad.
/// </summary>
public static class RedlinePromptIcons
{
    static bool loaded;
    static Texture2D keySpace, keyEnter, key1, key2, key3, key4;
    static Texture2D btnCross, btnCircle, btnSquare, btnTriangle;
    static Texture2D btnL1, btnL2, btnR1, btnR2, btnL;
    static Texture2D touchpad, touchpadPill;

    /// <summary>True when any gamepad/joystick name is present (DualShock or DS4Windows).</summary>
    public static bool PreferPad => RedlineGamepad.HasJoystickConnected();

    public static Texture2D Cross { get { Ensure(); return btnCross; } }
    public static Texture2D Circle { get { Ensure(); return btnCircle; } }
    public static Texture2D Square { get { Ensure(); return btnSquare; } }
    public static Texture2D Triangle { get { Ensure(); return btnTriangle; } }
    public static Texture2D L1 { get { Ensure(); return btnL1; } }
    public static Texture2D L2 { get { Ensure(); return btnL2; } }
    public static Texture2D R1 { get { Ensure(); return btnR1; } }
    public static Texture2D R2 { get { Ensure(); return btnR2; } }
    public static Texture2D StickL { get { Ensure(); return btnL; } }
    public static Texture2D Touchpad { get { Ensure(); return touchpad; } }
    public static Texture2D TouchpadPill { get { Ensure(); return touchpadPill; } }

    public static Texture2D KeySpace { get { Ensure(); return keySpace; } }
    public static Texture2D KeyEnter { get { Ensure(); return keyEnter; } }
    public static Texture2D Key1 { get { Ensure(); return key1; } }
    public static Texture2D Key2 { get { Ensure(); return key2; } }
    public static Texture2D Key3 { get { Ensure(); return key3; } }
    public static Texture2D Key4 { get { Ensure(); return key4; } }

    /// <summary>Continue dialogue: Enter key or Cross.</summary>
    public static Texture2D ContinueIcon => PreferPad ? Cross : KeyEnter;

    /// <summary>Use tool / Space tip: Space key or Cross (R2 also fires; Cross matches face prompt).</summary>
    public static Texture2D UseToolIcon => PreferPad ? (R2 != null ? R2 : Cross) : KeySpace;

    /// <summary>Interact hold (hydrant / rescue / pickup): R/E keys or touchpad.</summary>
    public static Texture2D InteractIcon => PreferPad ? (TouchpadPill != null ? TouchpadPill : Touchpad) : null;

    public static Texture2D ToolSlotIcon(int index0)
    {
        Ensure();
        if (!PreferPad)
        {
            return index0 switch
            {
                0 => key1,
                1 => key2,
                2 => key3,
                3 => key4,
                _ => null
            };
        }
        // Pad cycles with shoulders — show L1 on first slot, R1 on second+ as cycle hint.
        if (index0 == 0) return btnL1;
        if (index0 == 1) return btnR1;
        return btnR1;
    }

    public static void Ensure()
    {
        if (loaded) return;
        loaded = true;
        keySpace = Resources.Load<Texture2D>("HUD/icon-key-space");
        keyEnter = Resources.Load<Texture2D>("HUD/icon-key-enter");
        key1 = Resources.Load<Texture2D>("HUD/icon-key-1");
        key2 = Resources.Load<Texture2D>("HUD/icon-key-2");
        key3 = Resources.Load<Texture2D>("HUD/icon-key-3");
        key4 = Resources.Load<Texture2D>("HUD/icon-key-4");
        btnCross = Resources.Load<Texture2D>("HUD/dualshock/btn-cross");
        btnCircle = Resources.Load<Texture2D>("HUD/dualshock/btn-circle");
        btnSquare = Resources.Load<Texture2D>("HUD/dualshock/btn-square");
        btnTriangle = Resources.Load<Texture2D>("HUD/dualshock/btn-triangle");
        btnL1 = Resources.Load<Texture2D>("HUD/dualshock/btn-l1");
        btnL2 = Resources.Load<Texture2D>("HUD/dualshock/btn-l2");
        btnR1 = Resources.Load<Texture2D>("HUD/dualshock/btn-r1");
        btnR2 = Resources.Load<Texture2D>("HUD/dualshock/btn-r2");
        btnL = Resources.Load<Texture2D>("HUD/dualshock/btn-l");
        touchpad = Resources.Load<Texture2D>("HUD/dualshock/touchpad");
        touchpadPill = Resources.Load<Texture2D>("HUD/dualshock/touchpad-pill");
    }

    /// <summary>Draw a prompt texture; returns x after the icon + gap.</summary>
    public static float Draw(float x, float y, float height, Texture2D tex, float gap = 6f)
    {
        if (tex == null) return x;
        float aspect = tex.width / (float)Mathf.Max(1, tex.height);
        float w = height * Mathf.Clamp(aspect, 0.7f, 2.8f);
        GUI.DrawTexture(new Rect(x, y, w, height), tex, ScaleMode.ScaleToFit, true);
        return x + w + gap;
    }

    public static string InteractLabel(string keyboardLabel, string padLabel = "Touchpad")
        => PreferPad ? padLabel : keyboardLabel;
}
