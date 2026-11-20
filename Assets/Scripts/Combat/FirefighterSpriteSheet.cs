using UnityEngine;

/// <summary>
/// DEPRECATED for gameplay. Jorge's JPG sheet is style reference only — never blit/slice at runtime.
/// Use <see cref="FirefighterPixelArt"/> for procedural pixel sprites.
/// Kept so old references compile; Ready is always false.
/// </summary>
public static class FirefighterSpriteSheet
{
    public static bool Ready => false;

    public static Sprite WalkFrame(int i) => FirefighterPixelArt.Walk(i);
    public static Sprite HoseForward => FirefighterPixelArt.HoseForward;
    public static Sprite HoseUp => FirefighterPixelArt.HoseUp;
    public static Sprite HoseDown => FirefighterPixelArt.HoseDown;
    public static Sprite Collapse => FirefighterPixelArt.Collapse;
    public static Sprite ExtForward => FirefighterPixelArt.ExtForward;
    public static Sprite ExtUp => FirefighterPixelArt.ExtUp;
    public static Sprite ExtDown => FirefighterPixelArt.ExtDown;
    public static Sprite WaterStream => FirefighterPixelArt.WaterStream;
    public static Sprite WaterFog => FirefighterPixelArt.WaterFog;
    public static Sprite SmokePuff => null;
}
