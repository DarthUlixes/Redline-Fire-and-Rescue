using UnityEngine;

/// <summary>
/// Nozzle subsystem (hose only): straight stream vs fog cone.
/// Controls switch input, reach, water use multiplier, and cooling bonus for HeatSystem.
/// </summary>
public class NozzleSystem : MonoBehaviour
{
    [SerializeField] NozzleMode mode = NozzleMode.Straight;

    [Header("Straight stream")]
    // Jorge: double prior 19 — visual+hit follow Range. Niebla untouched.
    [SerializeField] float straightRange = 38f;
    [SerializeField] float straightWaterMul = 1.35f;
    [SerializeField] float straightStrength = 42f;
    [SerializeField] float straightCooling = 0f;

    [Header("Fog cone")]
    [SerializeField] float fogRange = 3.2f;
    [SerializeField] float fogWaterMul = 0.75f;
    [SerializeField] float fogStrength = 28f;
    // Base cooling units; Level 1 distance ambient multiplies this for °C drop (niebla >> chorro).
    [SerializeField] float fogCooling = 28f;

    // Demo
    bool useDemoInput;
    NozzleMode? demoMode;

    public NozzleMode Mode => mode;
    public bool IsFog => mode == NozzleMode.Fog;
    public float Range => mode == NozzleMode.Straight ? straightRange : fogRange;
    public float WaterUseMultiplier => mode == NozzleMode.Straight ? straightWaterMul : fogWaterMul;
    public float StrengthPerSecond => mode == NozzleMode.Straight ? straightStrength : fogStrength;
    public float CoolingPerSecond => mode == NozzleMode.Straight ? straightCooling : fogCooling;

    /// <summary>When true, ModeLabel uses Spanish (Level 1 tutorial HUD).</summary>
    public bool SpanishLabels { get; set; }

    public string ModeLabel => mode == NozzleMode.Straight
        ? (SpanishLabels ? "CHORRO" : "STRAIGHT")
        : (SpanishLabels ? "NIEBLA" : "FOG");

    /// <summary>When false, Q/E/scroll nozzle toggles are ignored (tutorial gating).</summary>
    public bool AllowModeToggle { get; set; } = true;

    public void SetMode(NozzleMode next) => mode = next;

    public void Toggle()
    {
        mode = mode == NozzleMode.Straight ? NozzleMode.Fog : NozzleMode.Straight;
    }

    public void SetDemoMode(NozzleMode? next)
    {
        useDemoInput = true;
        demoMode = next;
        if (next.HasValue)
            mode = next.Value;
    }

    public void ClearDemoInput()
    {
        useDemoInput = false;
        demoMode = null;
    }

    void Update()
    {
        if (useDemoInput)
        {
            if (demoMode.HasValue)
                mode = demoMode.Value;
            return;
        }

        if (!AllowModeToggle) return;

        float scroll = Input.mouseScrollDelta.y;
        // Keyboard Q = CHORRO, E = NIEBLA (unchanged). Pad: Square = CHORRO, Triangle = NIEBLA.
        if (scroll > 0.01f || Input.GetKeyDown(KeyCode.Q) || RedlineGamepad.NozzleChorroDown())
            mode = NozzleMode.Straight;
        else if (scroll < -0.01f || Input.GetKeyDown(KeyCode.E) || RedlineGamepad.NozzleNieblaDown())
            mode = NozzleMode.Fog;
    }
}
