/// <summary>
/// Shared enums for the Hito 2 fire-combat greybox.
/// </summary>
public enum FireClass
{
    A, // solids — water / Ext A
    B, // flammable liquids/gases — Ext B (foam); water worsens
    C  // electrical — Ext C (CO₂) or cut power; water = shock fail
}

public enum ToolKind
{
    Hose = 0,
    ExtA = 1,
    ExtB = 2,
    ExtC = 3
}

public enum NozzleMode
{
    Straight, // range / penetration, higher water use
    Fog       // cooling / heat protection, shorter reach, lower water use
}
