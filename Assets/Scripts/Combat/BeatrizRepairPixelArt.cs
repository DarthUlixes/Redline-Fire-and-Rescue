using UnityEngine;

/// <summary>
/// Procedural Level-1 scenic NPC: Beatriz (no helmet, ponytail) repairing a truck motor.
/// Same dense pixel style as FirefighterPixelArt / FireTruckPixelArt — never loads the AI JPG.
/// </summary>
public static class BeatrizRepairPixelArt
{
    static readonly Color Outline = new Color(0.06f, 0.05f, 0.05f, 1f);
    static readonly Color Skin = new Color(0.72f, 0.48f, 0.34f);
    static readonly Color SkinHi = new Color(0.86f, 0.62f, 0.46f);
    static readonly Color SkinSh = new Color(0.52f, 0.32f, 0.22f);
    static readonly Color Hair = new Color(0.12f, 0.08f, 0.07f);
    static readonly Color HairHi = new Color(0.28f, 0.18f, 0.14f);
    static readonly Color Coat = new Color(0.72f, 0.58f, 0.38f);
    static readonly Color CoatMid = new Color(0.58f, 0.45f, 0.28f);
    static readonly Color CoatDark = new Color(0.40f, 0.30f, 0.18f);
    static readonly Color CoatHi = new Color(0.86f, 0.72f, 0.50f);
    static readonly Color StripeY = new Color(0.96f, 0.90f, 0.32f);
    static readonly Color StripeY2 = new Color(0.85f, 0.78f, 0.22f);
    static readonly Color StripeG = new Color(0.78f, 0.80f, 0.74f);
    static readonly Color StripeG2 = new Color(0.58f, 0.60f, 0.56f);
    static readonly Color Pants = new Color(0.14f, 0.16f, 0.22f);
    static readonly Color PantsHi = new Color(0.26f, 0.28f, 0.34f);
    static readonly Color PantsDark = new Color(0.08f, 0.09f, 0.12f);
    static readonly Color Boot = new Color(0.09f, 0.08f, 0.07f);
    static readonly Color BootHi = new Color(0.24f, 0.22f, 0.20f);
    static readonly Color Glove = new Color(0.12f, 0.11f, 0.10f);
    static readonly Color GloveHi = new Color(0.28f, 0.26f, 0.24f);
    static readonly Color Maroon = new Color(0.55f, 0.10f, 0.16f);
    static readonly Color MaroonHi = new Color(0.72f, 0.18f, 0.24f);
    static readonly Color MaroonSh = new Color(0.36f, 0.06f, 0.10f);
    static readonly Color White = new Color(0.94f, 0.94f, 0.96f);
    static readonly Color WhiteSh = new Color(0.78f, 0.78f, 0.82f);
    static readonly Color Silver = new Color(0.72f, 0.74f, 0.78f);
    static readonly Color SilverHi = new Color(0.88f, 0.90f, 0.93f);
    static readonly Color SilverSh = new Color(0.48f, 0.50f, 0.54f);
    static readonly Color Engine = new Color(0.78f, 0.14f, 0.12f);
    static readonly Color EngineDark = new Color(0.42f, 0.08f, 0.07f);
    static readonly Color HoseBlk = new Color(0.10f, 0.10f, 0.12f);
    static readonly Color Wrench = new Color(0.70f, 0.74f, 0.78f);
    static readonly Color WrenchHi = new Color(0.90f, 0.92f, 0.95f);

    const float Ppu = 46f;
    const int CW = 112;
    const int CH = 128;

    static Sprite repair;
    static bool ready;

    /// <summary>Beatriz leaning into an open hood with wrench — bottom pivot.</summary>
    public static Sprite Repair
    {
        get
        {
            Ensure();
            return repair;
        }
    }

    /// <summary>Recommended Level 1 visual scale (matches firefighter readability).</summary>
    public const float RecommendedScale = 1.12f;

    static void Ensure()
    {
        if (ready) return;
        ready = true;
        repair = BuildRepair();
    }

    static Sprite BuildRepair()
    {
        int w = CW, h = CH;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        // --- Partial truck cab / open hood (right side) ---
        // Chassis stump under hood
        RectO(px, w, h, 62, 4, 46, 14, MaroonSh, Outline);
        Rect(px, w, h, 64, 6, 20, 4, MaroonHi);
        // Wheel hint under cab
        RectO(px, w, h, 78, 0, 22, 16, Boot, Outline);
        Rect(px, w, h, 84, 4, 10, 8, SilverSh);
        Rect(px, w, h, 87, 7, 4, 4, MaroonHi);
        // Cab body (maroon lower / white upper), facing +X
        RectO(px, w, h, 70, 16, 38, 22, Maroon, Outline);
        Rect(px, w, h, 72, 18, 14, 16, MaroonHi);
        Rect(px, w, h, 72, 28, 34, 3, White);
        RectO(px, w, h, 70, 36, 38, 26, White, Outline);
        Rect(px, w, h, 72, 38, 16, 20, WhiteSh);
        // Windshield
        RectO(px, w, h, 76, 42, 20, 14, new Color(0.55f, 0.78f, 0.92f, 0.95f), Outline);
        Rect(px, w, h, 78, 48, 6, 3, new Color(0.85f, 0.94f, 1f, 0.95f));
        // Open hood hinged up (tilted forward over engine bay)
        ThickLine(px, w, h, 58, 58, 88, 96, 5, MaroonSh, Maroon);
        RectO(px, w, h, 54, 90, 40, 10, Maroon, Outline);
        Rect(px, w, h, 56, 92, 28, 3, MaroonHi);
        Rect(px, w, h, 56, 96, 34, 2, White);
        // Engine bay / motor
        RectO(px, w, h, 58, 40, 28, 22, EngineDark, Outline);
        Rect(px, w, h, 60, 42, 18, 16, Engine);
        Rect(px, w, h, 64, 48, 10, 6, SilverHi);
        Rect(px, w, h, 62, 54, 14, 3, Silver);
        // Hoses / belts
        ThickLine(px, w, h, 60, 44, 72, 52, 2, HoseBlk, SilverSh);
        ThickLine(px, w, h, 66, 42, 78, 48, 2, HoseBlk, SilverSh);
        Rect(px, w, h, 74, 44, 6, 6, SilverSh);
        // Bumper tip
        RectO(px, w, h, 100, 18, 10, 8, White, Outline);

        // --- Beatriz (left-center), leaning into bay, no helmet ---
        // Boots
        RectO(px, w, h, 18, 2, 16, 10, Boot, Outline);
        Rect(px, w, h, 20, 4, 10, 3, BootHi);
        RectO(px, w, h, 34, 2, 16, 10, Boot, Outline);
        Rect(px, w, h, 36, 4, 10, 3, BootHi);
        Rect(px, w, h, 44, 2, 8, 5, Boot); // forward toe
        // Legs (dark pants + reflective stripe) — staggered lean
        RectO(px, w, h, 20, 10, 14, 28, Pants, Outline);
        Rect(px, w, h, 22, 12, 5, 22, PantsHi);
        DualStripe(px, w, h, 22, 22, 10);
        RectO(px, w, h, 36, 10, 14, 26, PantsDark, Outline);
        Rect(px, w, h, 38, 12, 5, 20, PantsHi);
        DualStripe(px, w, h, 38, 20, 10);
        // Coat torso leaning forward toward engine
        RectO(px, w, h, 16, 34, 36, 34, Coat, Outline);
        Rect(px, w, h, 18, 36, 14, 28, CoatHi);
        Rect(px, w, h, 36, 38, 12, 26, CoatMid);
        Rect(px, w, h, 20, 58, 28, 6, CoatDark);
        DualStripe(px, w, h, 18, 44, 32);
        DualStripe(px, w, h, 18, 54, 32);
        // Collar / zipper
        RectO(px, w, h, 28, 60, 12, 6, CoatDark, Outline);
        Rect(px, w, h, 32, 38, 3, 24, CoatDark);
        // Back arm bracing on bay edge
        RectO(px, w, h, 48, 48, 16, 10, CoatMid, Outline);
        Rect(px, w, h, 50, 50, 6, 6, CoatHi);
        DualStripe(px, w, h, 50, 52, 12);
        RectO(px, w, h, 58, 46, 12, 12, Glove, Outline);
        Rect(px, w, h, 60, 48, 6, 6, GloveHi);
        // Front arm + wrench into engine
        RectO(px, w, h, 42, 58, 22, 10, Coat, Outline);
        Rect(px, w, h, 44, 60, 10, 6, CoatHi);
        RectO(px, w, h, 58, 56, 12, 12, Glove, Outline);
        Rect(px, w, h, 60, 58, 6, 6, GloveHi);
        // Open-end wrench
        ThickLine(px, w, h, 66, 60, 82, 68, 3, Wrench, WrenchHi);
        RectO(px, w, h, 78, 64, 10, 8, Wrench, Outline);
        Rect(px, w, h, 80, 66, 6, 4, new Color(0, 0, 0, 0)); // jaw gap
        Rect(px, w, h, 80, 66, 6, 4, EngineDark);
        Rect(px, w, h, 81, 67, 4, 2, WrenchHi);

        // Head — no helmet; ponytail visible
        RectO(px, w, h, 22, 68, 24, 22, Skin, Outline);
        Rect(px, w, h, 24, 70, 10, 16, SkinHi);
        Rect(px, w, h, 36, 72, 6, 14, SkinSh);
        // Eye / brow
        Rect(px, w, h, 38, 80, 5, 3, Outline);
        Rect(px, w, h, 39, 81, 2, 1, new Color(0.95f, 0.95f, 0.98f));
        // Focused mouth
        Rect(px, w, h, 36, 74, 5, 2, SkinSh);
        // Hair crown + bangs (no helmet)
        RectO(px, w, h, 20, 82, 28, 14, Hair, Outline);
        Rect(px, w, h, 22, 84, 12, 8, HairHi);
        Rect(px, w, h, 24, 78, 8, 6, Hair); // bangs
        Rect(px, w, h, 30, 76, 4, 5, HairHi);
        // High ponytail trailing back/left
        RectO(px, w, h, 8, 78, 16, 12, Hair, Outline);
        Rect(px, w, h, 10, 80, 8, 6, HairHi);
        ThickLine(px, w, h, 10, 78, 4, 58, 5, Hair, HairHi);
        RectO(px, w, h, 2, 50, 12, 16, Hair, Outline);
        Rect(px, w, h, 4, 52, 6, 10, HairHi);

        return ToSprite(px, w, h, "PixelBeatriz_TruckRepair", Ppu, new Vector2(0.42f, 0.02f));
    }

    static void DualStripe(Color[] px, int w, int h, int x, int y, int len)
    {
        Rect(px, w, h, x, y, len, 2, StripeY);
        Rect(px, w, h, x, y + 2, len, 1, StripeY2);
        Rect(px, w, h, x, y + 3, len, 2, StripeG);
        Rect(px, w, h, x, y + 5, len, 1, StripeG2);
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
                Rect(px, w, h, x - thickness / 4, y - thickness / 4, Mathf.Max(1, thickness / 2),
                    Mathf.Max(1, thickness / 2), core);
        }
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

    static void RectO(Color[] px, int w, int h, int x, int y, int rw, int rh, Color fill, Color outline)
    {
        Rect(px, w, h, x, y, rw, rh, outline);
        if (rw > 2 && rh > 2)
            Rect(px, w, h, x + 1, y + 1, rw - 2, rh - 2, fill);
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
