using UnityEngine;

/// <summary>
/// Procedural FX + legacy body stand-in. Gameplay body uses <see cref="FirefighterSpriteSheet"/>.
/// Keep Walk/Hose*/Ext*/Collapse only as fallback if the sheet fails to load.
/// Spray: WaterStream / WaterFog / ExtPlume still used by combat.
/// </summary>
public static class FirefighterPixelArt
{
    // Thick black outline
    static readonly Color Outline = new Color(0.05f, 0.05f, 0.05f, 1f);

    // Yellow bunker (lit / shadow)
    static readonly Color Suit = new Color(0.96f, 0.78f, 0.12f);
    static readonly Color SuitHi = new Color(1f, 0.90f, 0.38f);
    static readonly Color SuitSh = new Color(0.78f, 0.55f, 0.06f);
    static readonly Color SuitDeep = new Color(0.58f, 0.38f, 0.04f);

    // Red helmet + boots
    static readonly Color Red = new Color(0.90f, 0.14f, 0.12f);
    static readonly Color RedHi = new Color(1f, 0.38f, 0.30f);
    static readonly Color RedSh = new Color(0.62f, 0.08f, 0.07f);
    static readonly Color Crest = new Color(0.98f, 0.86f, 0.18f);
    static readonly Color CrestSh = new Color(0.82f, 0.64f, 0.10f);

    // Dark grey SCBA / straps / gloves / nozzle
    static readonly Color Grey = new Color(0.28f, 0.28f, 0.30f);
    static readonly Color GreyHi = new Color(0.42f, 0.42f, 0.45f);
    static readonly Color GreySh = new Color(0.14f, 0.14f, 0.15f);
    static readonly Color White = new Color(0.96f, 0.96f, 0.97f);
    static readonly Color WhiteHi = Color.white;

    // Face
    static readonly Color Skin = new Color(0.96f, 0.78f, 0.64f);
    static readonly Color SkinSh = new Color(0.82f, 0.58f, 0.46f);
    static readonly Color Hair = new Color(0.10f, 0.09f, 0.09f);
    static readonly Color Eye = new Color(0.22f, 0.12f, 0.08f);

    // Reflective tape: red / white / red
    static readonly Color TapeR = new Color(0.88f, 0.12f, 0.10f);
    static readonly Color TapeW = new Color(0.97f, 0.97f, 0.98f);

    // Extinguisher
    static readonly Color Ext = new Color(0.92f, 0.16f, 0.12f);
    static readonly Color ExtSh = new Color(0.55f, 0.08f, 0.06f);
    static readonly Color ExtLabel = new Color(0.96f, 0.96f, 0.92f);

    // Chunky spray
    static readonly Color WaterC = new Color(0.45f, 0.78f, 1f, 1f);
    static readonly Color WaterM = new Color(0.22f, 0.52f, 0.92f, 0.95f);
    static readonly Color WaterW = new Color(1f, 1f, 1f, 0.9f);
    static readonly Color FogC = new Color(0.85f, 0.92f, 1f, 0.75f);
    static readonly Color FogB = new Color(0.55f, 0.72f, 0.95f, 0.5f);

    const float Ppu = 46f;
    const int CW = 128;
    const int CH = 144;

    static Sprite[] walk;
    static Sprite hoseFwd, hoseUp, hoseDown;
    static Sprite extFwd, extUp, extDown;
    static Sprite collapse;
    static Sprite stream, fog, plume;
    static bool ready;

    public static Sprite Walk(int i)
    {
        Ensure();
        return walk[Mathf.Clamp(i, 0, walk.Length - 1)];
    }

    public static Sprite HoseForward { get { Ensure(); return hoseFwd; } }
    public static Sprite HoseUp { get { Ensure(); return hoseUp; } }
    public static Sprite HoseDown { get { Ensure(); return hoseDown; } }
    public static Sprite ExtForward { get { Ensure(); return extFwd; } }
    public static Sprite ExtUp { get { Ensure(); return extUp; } }
    public static Sprite ExtDown { get { Ensure(); return extDown; } }
    public static Sprite Collapse { get { Ensure(); return collapse; } }
    public static Sprite WaterStream { get { Ensure(); return stream; } }
    public static Sprite WaterFog { get { Ensure(); return fog; } }
    public static Sprite ExtPlume { get { Ensure(); return plume; } }

    /// <summary>Chunky yellow suit + rear SCBA bulk (128×144 @ 46ppu).</summary>
    public static Vector2 BodyColliderSize => new Vector2(1.28f, 2.90f);

    public const float RecommendedVisualScale = 1.22f;

    static void Ensure()
    {
        if (ready) return;
        ready = true;
        walk = new Sprite[5];
        for (int i = 0; i < 5; i++)
            walk[i] = BuildPose(AimKind.HoseFwd, i, true);
        hoseFwd = BuildPose(AimKind.HoseFwd, 0, false);
        hoseUp = BuildPose(AimKind.HoseUp, 0, false);
        hoseDown = BuildPose(AimKind.HoseDown, 0, false);
        extFwd = BuildPose(AimKind.ExtFwd, 0, false);
        extUp = BuildPose(AimKind.ExtUp, 0, false);
        extDown = BuildPose(AimKind.ExtDown, 0, false);
        collapse = BuildCollapse();
        stream = BuildStream();
        fog = BuildFog();
        plume = BuildPlume();
    }

    enum AimKind { HoseFwd, HoseUp, HoseDown, ExtFwd, ExtUp, ExtDown }

    static Sprite BuildPose(AimKind kind, int walkPhase, bool walking)
    {
        int w = CW, h = CH;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        int[] frontLeg = { 0, 7, 12, 5, -5 };
        int[] backLeg = { 0, -5, -10, 3, 7 };
        int fl = walking ? frontLeg[walkPhase % 5] : 0;
        int bl = walking ? backLeg[walkPhase % 5] : 0;
        int bob = walking && (walkPhase == 1 || walkPhase == 3) ? 2 : 0;
        int baseY = 4 + bob;

        bool hose = kind <= AimKind.HoseDown;
        int aim = kind == AimKind.HoseUp || kind == AimKind.ExtUp ? 1
            : (kind == AimKind.HoseDown || kind == AimKind.ExtDown ? -1 : 0);

        // Back boot/leg first (tank side), then front
        DrawBoot(px, w, h, 42 + bl, baseY, true);
        DrawBoot(px, w, h, 66 + fl, baseY, false);
        DrawLeg(px, w, h, 46 + bl, baseY + 12, true);
        DrawLeg(px, w, h, 68 + fl, baseY + 12, false);

        int ty = baseY + 38;
        DrawTank(px, w, h, 14, ty + 2);   // rear SCBA first
        DrawCoat(px, w, h, 38, ty);
        DrawHarness(px, w, h, 38, ty);

        int hy = ty + 40;
        DrawHead(px, w, h, 50, hy);

        int armY = ty + 14 + aim * 7;
        DrawArm(px, w, h, 70, armY, aim);

        if (hose)
        {
            // White hose loop from hip to glove
            ThickLine(px, w, h, 48, ty + 4, 78, armY + 4, 6, Outline, White);
            ThickLine(px, w, h, 48, ty + 4, 78, armY + 4, 3, White, WhiteHi);
            DrawNozzle(px, w, h, 90, armY + 2 + aim * 5, aim);
        }
        else
        {
            DrawExtinguisher(px, w, h, 86, armY - 10 + aim * 4, aim);
        }

        return ToSprite(px, w, h, "PixelFF_Y_" + kind + "_w" + walkPhase, Ppu, new Vector2(0.48f, 0.03f));
    }

    static void DrawBoot(Color[] px, int w, int h, int x, int y, bool rear)
    {
        Chunk(px, w, h, x, y, 20, 12, Red, RedSh);
        Rect(px, w, h, x + 2, y + 7, 12, 3, RedHi);
        Pixel(px, w, h, x + 4, y + 9, WhiteHi); // shine
        if (!rear)
            Chunk(px, w, h, x + 16, y, 10, 8, Red, RedSh);
        Rect(px, w, h, x + 1, y, 18, 2, Outline); // sole
    }

    static void DrawLeg(Color[] px, int w, int h, int x, int y, bool rear)
    {
        Chunk(px, w, h, x, y, 18, 28, Suit, SuitSh);
        Rect(px, w, h, x + 2, y + 2, 7, 24, SuitHi);
        Rect(px, w, h, x + 12, y + 4, 4, 20, SuitDeep);
        // Knee
        Chunk(px, w, h, x + 3, y + 10, 12, 7, Suit, SuitSh);
        ReflectTape(px, w, h, x + 2, y + 18, 14);
        if (!rear)
            Pixel(px, w, h, x + 4, y + 4, WhiteHi);
    }

    static void DrawCoat(Color[] px, int w, int h, int x, int y)
    {
        Chunk(px, w, h, x, y, 46, 42, Suit, SuitSh);
        Rect(px, w, h, x + 2, y + 2, 18, 36, SuitHi);
        Rect(px, w, h, x + 30, y + 4, 14, 34, SuitSh);
        Rect(px, w, h, x + 4, y + 34, 38, 6, SuitDeep);
        // Pockets
        Chunk(px, w, h, x + 6, y + 8, 14, 10, Suit, SuitSh);
        Chunk(px, w, h, x + 28, y + 8, 14, 10, SuitSh, SuitDeep);
        ReflectTape(px, w, h, x + 2, y + 16, 42);
        ReflectTape(px, w, h, x + 2, y + 26, 42);
        // Collar
        Chunk(px, w, h, x + 14, y + 36, 20, 7, SuitSh, SuitDeep);
        Rect(px, w, h, x + 21, y + 4, 3, 32, SuitDeep); // zipper
        Pixel(px, w, h, x + 5, y + 38, WhiteHi);
    }

    static void DrawTank(Color[] px, int w, int h, int x, int y)
    {
        // Rounded cylinder silhouette
        Chunk(px, w, h, x, y, 24, 40, Grey, GreySh);
        Rect(px, w, h, x + 2, y + 2, 10, 36, GreyHi);
        Rect(px, w, h, x + 16, y + 4, 6, 32, GreySh);
        Rect(px, w, h, x + 1, y + 12, 22, 3, Outline);
        Rect(px, w, h, x + 1, y + 24, 22, 3, Outline);
        // Valve
        Chunk(px, w, h, x + 6, y + 36, 12, 8, GreyHi, GreySh);
        Pixel(px, w, h, x + 4, y + 30, WhiteHi);
    }

    static void DrawHarness(Color[] px, int w, int h, int x, int y)
    {
        // Chest straps over coat
        Chunk(px, w, h, x + 4, y + 28, 38, 5, Grey, GreySh);
        Chunk(px, w, h, x + 4, y + 12, 38, 5, Grey, GreySh);
        // Shoulder straps
        Chunk(px, w, h, x + 2, y + 34, 8, 10, GreySh, Outline);
        Chunk(px, w, h, x + 36, y + 34, 8, 10, GreySh, Outline);
    }

    static void DrawHead(Color[] px, int w, int h, int x, int y)
    {
        // Face (peach) under brim — style ref look
        Chunk(px, w, h, x + 6, y + 2, 26, 18, Skin, SkinSh);
        Rect(px, w, h, x + 8, y + 12, 10, 6, Hair); // short hair fringe
        // Eyes 2×2
        Rect(px, w, h, x + 14, y + 8, 3, 3, Eye);
        Rect(px, w, h, x + 22, y + 8, 3, 3, Eye);
        Rect(px, w, h, x + 18, y + 4, 6, 2, Eye); // mouth dash

        // Helmet dome
        Chunk(px, w, h, x, y + 14, 38, 26, Red, RedSh);
        Rect(px, w, h, x + 2, y + 18, 22, 18, RedHi);
        Rect(px, w, h, x + 26, y + 16, 10, 20, RedSh);
        // Wide brim
        Chunk(px, w, h, x - 6, y + 12, 50, 7, RedSh, Outline);
        Rect(px, w, h, x - 4, y + 14, 46, 3, Red);
        // Gold crest
        Chunk(px, w, h, x + 12, y + 30, 14, 12, Crest, CrestSh);
        Rect(px, w, h, x + 15, y + 33, 8, 6, SuitHi);
        Pixel(px, w, h, x + 4, y + 34, WhiteHi);
    }

    static void DrawArm(Color[] px, int w, int h, int x, int y, int aim)
    {
        int dy = aim * 5;
        Chunk(px, w, h, x, y + dy, 26, 14, Suit, SuitSh);
        Rect(px, w, h, x + 2, y + 2 + dy, 12, 10, SuitHi);
        Rect(px, w, h, x + 16, y + 3 + dy, 8, 9, SuitSh);
        ReflectTape(px, w, h, x + 2, y + 5 + dy, 22);
        Chunk(px, w, h, x + 8, y + 2 + dy, 10, 10, Suit, SuitSh); // elbow
        // Chunky grey mitt
        Chunk(px, w, h, x + 22, y - 2 + dy, 16, 18, Grey, GreySh);
        Rect(px, w, h, x + 24, y + dy, 8, 12, GreyHi);
        Pixel(px, w, h, x + 26, y + 8 + dy, WhiteHi);
    }

    static void DrawNozzle(Color[] px, int w, int h, int x, int y, int aim)
    {
        int dy = aim * 6;
        // White hose stub into nozzle
        Chunk(px, w, h, x - 14, y + 3 + dy, 18, 8, White, Grey);
        Rect(px, w, h, x - 12, y + 5 + dy, 14, 4, WhiteHi);
        // Dark grey nozzle body
        Chunk(px, w, h, x + 2, y + dy, 22, 14, Grey, GreySh);
        Rect(px, w, h, x + 4, y + 2 + dy, 12, 10, GreyHi);
        Chunk(px, w, h, x + 20, y + 3 + dy, 10, 8, GreySh, Outline);
        Rect(px, w, h, x + 28, y + 5 + dy, 6, 4, WaterC);
        if (aim > 0)
            Chunk(px, w, h, x + 14, y + 12 + dy, 12, 7, Grey, GreySh);
        else if (aim < 0)
            Chunk(px, w, h, x + 14, y - 5 + dy, 12, 7, Grey, GreySh);
        Pixel(px, w, h, x + 6, y + 6 + dy, WhiteHi);
    }

    static void DrawExtinguisher(Color[] px, int w, int h, int x, int y, int aim)
    {
        int dy = aim * 4;
        Chunk(px, w, h, x, y + dy, 20, 38, Ext, ExtSh);
        Rect(px, w, h, x + 2, y + 2 + dy, 8, 34, RedHi);
        Rect(px, w, h, x + 14, y + 4 + dy, 4, 30, ExtSh);
        Chunk(px, w, h, x + 3, y + 14 + dy, 14, 10, ExtLabel, Outline);
        Rect(px, w, h, x + 5, y + 17 + dy, 10, 4, Outline);
        Chunk(px, w, h, x + 5, y + 34 + dy, 10, 8, Grey, GreySh);
        Chunk(px, w, h, x + 14, y + 28 + dy, 16, 7, GreySh, Outline);
        Rect(px, w, h, x + 28, y + 26 + dy + aim * 2, 8, 6, FogC);
        Pixel(px, w, h, x + 4, y + 30 + dy, WhiteHi);
    }

    static Sprite BuildCollapse()
    {
        int w = 160, h = 96;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        Chunk(px, w, h, 28, 4, 22, 14, Grey, GreySh);
        Chunk(px, w, h, 100, 4, 22, 14, Grey, GreySh);
        Chunk(px, w, h, 36, 10, 26, 20, SuitSh, SuitDeep);
        Chunk(px, w, h, 88, 10, 26, 20, SuitSh, SuitDeep);
        ReflectTape(px, w, h, 38, 18, 22);
        ReflectTape(px, w, h, 90, 18, 22);
        Chunk(px, w, h, 44, 26, 58, 30, Suit, SuitSh);
        Rect(px, w, h, 46, 28, 22, 24, SuitHi);
        ReflectTape(px, w, h, 46, 34, 54);
        ReflectTape(px, w, h, 46, 44, 54);
        Chunk(px, w, h, 20, 28, 22, 30, Grey, GreySh);
        Rect(px, w, h, 22, 30, 10, 26, GreyHi);
        Chunk(px, w, h, 58, 46, 34, 26, Red, RedSh);
        Rect(px, w, h, 60, 50, 22, 18, RedHi);
        Chunk(px, w, h, 64, 42, 24, 12, Skin, SkinSh);
        Chunk(px, w, h, 70, 62, 14, 10, Crest, CrestSh);

        return ToSprite(px, w, h, "PixelFF_Y_Collapse", Ppu, new Vector2(0.5f, 0.05f));
    }

    static Sprite BuildStream()
    {
        // Chunky blocky water (not soft gradient)
        const int w = 160, h = 40;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));
        int cy = h / 2;
        for (int x = 0; x < w; x += 2)
        {
            float t = x / (float)(w - 1);
            int half = Mathf.Max(2, Mathf.RoundToInt(Mathf.Lerp(2f, 9f, t)) / 2 * 2);
            for (int y = cy - half; y <= cy + half; y += 2)
            {
                if (y < 1 || y >= h - 1) continue;
                float ny = Mathf.Abs(y - cy) / (float)Mathf.Max(1, half);
                Color c = ny > 0.7f ? WaterM : (ny > 0.35f ? WaterC : WaterW);
                c.a *= Mathf.Lerp(1f, 0.25f, t);
                if (t > 0.55f && ((x / 2 + y / 2) % 3) == 0) continue; // chunk gaps
                // 2×2 blocks
                Rect(px, w, h, x, y, 2, 2, c);
            }
            // Outline edge dots
            if (x % 4 == 0 && t < 0.85f)
            {
                Pixel(px, w, h, x, cy - half - 1, Outline);
                Pixel(px, w, h, x, cy + half + 1, Outline);
            }
        }
        return ToSprite(px, w, h, "PixelWaterStream_Y", Ppu, new Vector2(0f, 0.5f));
    }

    static Sprite BuildFog()
    {
        const int w = 144, h = 88;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));
        int cy = h / 2;
        for (int x = 0; x < w; x += 3)
        {
            float t = x / (float)(w - 1);
            int half = Mathf.RoundToInt(Mathf.Lerp(4f, h * 0.46f, Mathf.Sqrt(t))) / 3 * 3;
            for (int y = cy - half; y <= cy + half; y += 3)
            {
                if (y < 0 || y >= h - 2) continue;
                float ny = Mathf.Abs(y - cy) / (float)Mathf.Max(1, half);
                float billow = 0.5f + 0.5f * Mathf.Sin(x * 0.18f + y * 0.14f);
                if (billow < 0.28f && t > 0.2f) continue;
                Color c = ny > 0.55f ? FogB : FogC;
                c.a *= Mathf.Lerp(0.85f, 0.12f, t) * (1f - ny * 0.4f);
                Rect(px, w, h, x, y, 3, 3, c);
                if (billow > 0.75f && t < 0.6f)
                    Pixel(px, w, h, x + 1, y + 1, WaterW);
            }
        }
        return ToSprite(px, w, h, "PixelWaterFog_Y", Ppu, new Vector2(0f, 0.5f));
    }

    static Sprite BuildPlume()
    {
        const int w = 72, h = 40;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));
        Color powder = new Color(0.95f, 0.95f, 0.97f, 0.92f);
        Color edge = new Color(0.72f, 0.74f, 0.80f, 0.45f);
        int cy = h / 2;
        for (int x = 0; x < w; x += 2)
        {
            float t = x / (float)(w - 1);
            int half = Mathf.RoundToInt(Mathf.Lerp(2f, h * 0.44f, Mathf.Sqrt(t))) / 2 * 2;
            for (int y = cy - half; y <= cy + half; y += 2)
            {
                if (y < 0 || y >= h - 1) continue;
                float ny = Mathf.Abs(y - cy) / (float)Mathf.Max(1, half);
                Color c = ny > 0.6f ? edge : powder;
                c.a *= Mathf.Lerp(0.95f, 0.15f, t);
                if (((x + y) / 2 % 4) == 0 && t > 0.4f) continue;
                Rect(px, w, h, x, y, 2, 2, c);
            }
        }
        return ToSprite(px, w, h, "PixelExtPlume_Y", Ppu, new Vector2(0f, 0.5f));
    }

    /// <summary>Reflective tape: red / white / red (style ref).</summary>
    static void ReflectTape(Color[] px, int w, int h, int x, int y, int len)
    {
        Rect(px, w, h, x, y, len, 1, TapeR);
        Rect(px, w, h, x, y + 1, len, 2, TapeW);
        Rect(px, w, h, x, y + 3, len, 1, TapeR);
    }

    /// <summary>Filled rect with thick black outline (chunky sticker look).</summary>
    static void Chunk(Color[] px, int w, int h, int x, int y, int rw, int rh, Color fill, Color shade)
    {
        Rect(px, w, h, x, y, rw, rh, Outline);
        if (rw > 4 && rh > 4)
        {
            Rect(px, w, h, x + 2, y + 2, rw - 4, rh - 4, fill);
            // Right/bottom cel shadow
            Rect(px, w, h, x + rw - 5, y + 2, 3, rh - 4, shade);
            Rect(px, w, h, x + 2, y + 2, rw - 4, 2, fill); // keep top lit
            if (rh > 8)
                Rect(px, w, h, x + 2, y + rh - 5, rw - 4, 3, shade);
        }
        else if (rw > 2 && rh > 2)
        {
            Rect(px, w, h, x + 1, y + 1, rw - 2, rh - 2, fill);
        }
    }

    static void ThickLine(Color[] px, int w, int h, int x0, int y0, int x1, int y1, int thickness, Color edge, Color core)
    {
        int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), 1);
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
            int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
            Rect(px, w, h, x - thickness / 2, y - thickness / 2, thickness, thickness, edge);
            if (thickness > 2)
                Rect(px, w, h, x - thickness / 4, y - thickness / 4, Mathf.Max(1, thickness / 2), Mathf.Max(1, thickness / 2), core);
        }
    }

    static void Pixel(Color[] px, int w, int h, int x, int y, Color c)
    {
        if (x < 0 || y < 0 || x >= w || y >= h) return;
        px[y * w + x] = c;
    }

    static void Fill(Color[] px, int w, int h, Color c)
    {
        for (int i = 0; i < px.Length; i++) px[i] = c;
    }

    static void Rect(Color[] px, int w, int h, int x, int y, int rw, int rh, Color c)
    {
        for (int yy = y; yy < y + rh; yy++)
        {
            if (yy < 0 || yy >= h) continue;
            for (int xx = x; xx < x + rw; xx++)
            {
                if (xx < 0 || xx >= w) continue;
                px[yy * w + xx] = c;
            }
        }
    }

    static Sprite ToSprite(Color[] px, int w, int h, string name, float ppu, Vector2 pivot)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.name = name + "Tex";
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels(px);
        tex.Apply(false, false);
        var sp = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, ppu);
        sp.name = name;
        return sp;
    }
}
