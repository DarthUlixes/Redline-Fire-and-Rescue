using UnityEngine;

/// <summary>
/// Procedural Level-1 scenic NPC: Beatriz beside the real Truck (character only — no mini-truck).
/// Uniform palette matches FirefighterPixelArt (Dante). No helmet; ponytail; wrench OK.
/// </summary>
public static class BeatrizRepairPixelArt
{
    // Exact Dante / FirefighterPixelArt turnout colors.
    static readonly Color Outline = new Color(0.06f, 0.05f, 0.05f, 1f);
    static readonly Color Olive = new Color(0.46f, 0.51f, 0.31f);
    static readonly Color OliveMid = new Color(0.37f, 0.42f, 0.24f);
    static readonly Color OliveDark = new Color(0.26f, 0.30f, 0.15f);
    static readonly Color OliveHi = new Color(0.58f, 0.63f, 0.40f);
    static readonly Color OliveDeep = new Color(0.18f, 0.20f, 0.10f);
    static readonly Color StripeY = new Color(0.96f, 0.90f, 0.32f);
    static readonly Color StripeY2 = new Color(0.85f, 0.78f, 0.22f);
    static readonly Color StripeG = new Color(0.78f, 0.80f, 0.74f);
    static readonly Color StripeG2 = new Color(0.58f, 0.60f, 0.56f);
    static readonly Color Boot = new Color(0.09f, 0.08f, 0.07f);
    static readonly Color BootHi = new Color(0.24f, 0.22f, 0.20f);
    static readonly Color Glove = new Color(0.14f, 0.13f, 0.12f);
    static readonly Color GloveHi = new Color(0.28f, 0.26f, 0.24f);
    static readonly Color Skin = new Color(0.72f, 0.48f, 0.34f);
    static readonly Color SkinHi = new Color(0.86f, 0.62f, 0.46f);
    static readonly Color SkinSh = new Color(0.52f, 0.32f, 0.22f);
    static readonly Color Hair = new Color(0.12f, 0.08f, 0.07f);
    static readonly Color HairHi = new Color(0.28f, 0.18f, 0.14f);
    static readonly Color Wrench = new Color(0.70f, 0.74f, 0.78f);
    static readonly Color WrenchHi = new Color(0.90f, 0.92f, 0.95f);

    const float Ppu = 46f;
    const int CW = 96;
    const int CH = 144;
    const int IdleFrameCount = 6;

    static Sprite[] idle;
    static bool ready;

    /// <summary>Idle breathe + ponytail sway frames (0..5). Bottom pivot.</summary>
    public static Sprite Idle(int frame)
    {
        Ensure();
        return idle[Mathf.Clamp(frame, 0, idle.Length - 1)];
    }

    public static int FrameCount => IdleFrameCount;

    /// <summary>Recommended Level 1 visual scale (near Dante readability).</summary>
    public const float RecommendedScale = 1.15f;

    static void Ensure()
    {
        if (ready) return;
        ready = true;
        idle = new Sprite[IdleFrameCount];
        for (int i = 0; i < IdleFrameCount; i++)
            idle[i] = BuildIdle(i);
    }

    static Sprite BuildIdle(int frame)
    {
        int w = CW, h = CH;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        // Subtle breathe: torso/head bob 0..2 px; chest expand on inhale.
        int[] bobY = { 0, 1, 2, 1, 0, 0 };
        int[] chest = { 0, 1, 2, 1, 0, 0 };
        // Ponytail sway (pixels left/right of rest).
        int[] hairX = { 0, -2, -3, -1, 2, 3 };
        int bob = bobY[frame % IdleFrameCount];
        int cx = chest[frame % IdleFrameCount];
        int hx = hairX[frame % IdleFrameCount];

        // Boots flush with sprite bottom (pivot y=0) so feet sit raz del piso.
        const int baseY = 0;
        DrawBoot(px, w, h, 28, baseY, true);
        DrawBoot(px, w, h, 50, baseY, false);
        // Legs — olive-dark pants with Dante stripes
        DrawLeg(px, w, h, 32, baseY + 10, OliveDark, OliveMid, true);
        DrawLeg(px, w, h, 52, baseY + 10, OliveMid, Olive, false);

        int ty = baseY + 36 + bob;
        DrawCoat(px, w, h, 28 - cx / 2, ty, 40 + cx);
        // Back hand tucked on hip (no floating empty glove). Front holds wrench.
        DrawHipHand(px, w, h, 22, ty + 16);
        DrawArm(px, w, h, 62, ty + 12, true);
        DrawWrench(px, w, h, 78, ty + 14);

        int hy = ty + 38;
        DrawHead(px, w, h, 36, hy, hx);

        return ToSprite(px, w, h, "PixelBeatriz_Idle_" + frame, Ppu, new Vector2(0.5f, 0f));
    }

    static void DrawBoot(Color[] px, int w, int h, int x, int y, bool rear)
    {
        RectO(px, w, h, x, y, 18, 10, Boot, Outline);
        Rect(px, w, h, x + 2, y + 6, 12, 2, BootHi);
        Rect(px, w, h, x + 2, y + 1, 10, 3, BootHi);
        if (!rear)
            RectO(px, w, h, x + 14, y, 8, 6, Boot, Outline);
        Rect(px, w, h, x + 1, y, 16, 2, Outline);
    }

    static void DrawLeg(Color[] px, int w, int h, int x, int y, Color shade, Color lit, bool rear)
    {
        RectO(px, w, h, x, y, 16, 28, shade, Outline);
        Rect(px, w, h, x + 2, y + 2, 6, 24, lit);
        Rect(px, w, h, x + 10, y + 4, 4, 20, OliveDeep);
        RectO(px, w, h, x + 3, y + 10, 10, 6, OliveMid, Outline);
        DualStripe(px, w, h, x + 2, y + 18, 12);
        if (!rear)
            Rect(px, w, h, x + 4, y + 2, 3, 8, OliveHi);
    }

    static void DrawCoat(Color[] px, int w, int h, int x, int y, int coatW)
    {
        RectO(px, w, h, x, y, coatW, 40, Olive, Outline);
        Rect(px, w, h, x + 2, y + 2, 16, 34, OliveHi);
        Rect(px, w, h, x + coatW - 16, y + 4, 12, 32, OliveMid);
        Rect(px, w, h, x + 4, y + 32, coatW - 8, 6, OliveDark);
        RectO(px, w, h, x + 6, y + 8, 12, 8, OliveMid, Outline);
        RectO(px, w, h, x + coatW - 18, y + 8, 12, 8, OliveDark, Outline);
        DualStripe(px, w, h, x + 2, y + 14, coatW - 4);
        DualStripe(px, w, h, x + 2, y + 24, coatW - 4);
        RectO(px, w, h, x + coatW / 2 - 9, y + 34, 18, 6, OliveDark, Outline);
        Rect(px, w, h, x + coatW / 2 - 1, y + 4, 3, 30, OliveDeep);
        Rect(px, w, h, x + 2, y + 36, coatW - 4, 2, OliveHi);
    }

    static void DrawHipHand(Color[] px, int w, int h, int x, int y)
    {
        // Short sleeve against the coat + glove on hip — reads as resting, not empty reach.
        RectO(px, w, h, x, y, 14, 10, OliveMid, Outline);
        Rect(px, w, h, x + 2, y + 2, 6, 6, OliveHi);
        DualStripe(px, w, h, x + 2, y + 3, 10);
        RectO(px, w, h, x + 2, y + 8, 12, 12, Glove, Outline);
        Rect(px, w, h, x + 4, y + 10, 6, 6, GloveHi);
    }

    static void DrawArm(Color[] px, int w, int h, int x, int y, bool front)
    {
        RectO(px, w, h, x, y, 22, 12, OliveMid, Outline);
        Rect(px, w, h, x + 2, y + 2, 10, 8, OliveHi);
        Rect(px, w, h, x + 12, y + 3, 8, 7, OliveDark);
        DualStripe(px, w, h, x + 2, y + 4, 16);
        RectO(px, w, h, x + 16, y - 2, 14, 16, Glove, Outline);
        Rect(px, w, h, x + 18, y, 8, 10, GloveHi);
        if (front)
            Rect(px, w, h, x + 24, y + 2, 4, 8, Boot);
    }

    static void DrawWrench(Color[] px, int w, int h, int x, int y)
    {
        ThickLine(px, w, h, x, y + 4, x + 14, y + 2, 3, Wrench, WrenchHi);
        RectO(px, w, h, x + 12, y - 2, 10, 10, Wrench, Outline);
        Rect(px, w, h, x + 14, y, 6, 6, OliveDeep); // jaw opening
        Rect(px, w, h, x + 15, y + 1, 4, 2, WrenchHi);
    }

    static void DrawHead(Color[] px, int w, int h, int x, int y, int hairSway)
    {
        // Face — no helmet
        RectO(px, w, h, x + 4, y, 28, 22, Skin, Outline);
        Rect(px, w, h, x + 6, y + 2, 12, 16, SkinHi);
        Rect(px, w, h, x + 22, y + 4, 6, 14, SkinSh);
        Rect(px, w, h, x + 24, y + 12, 5, 3, Outline);
        Rect(px, w, h, x + 25, y + 13, 2, 1, new Color(0.95f, 0.95f, 0.98f));
        Rect(px, w, h, x + 22, y + 6, 5, 2, SkinSh);
        // Hair crown + bangs
        RectO(px, w, h, x, y + 14, 36, 16, Hair, Outline);
        Rect(px, w, h, x + 2, y + 16, 14, 10, HairHi);
        Rect(px, w, h, x + 6, y + 10, 10, 8, Hair);
        Rect(px, w, h, x + 14, y + 8, 6, 6, HairHi);
        // High ponytail — sway offset
        int tx = x - 14 + hairSway;
        RectO(px, w, h, tx, y + 18, 16, 12, Hair, Outline);
        Rect(px, w, h, tx + 2, y + 20, 8, 6, HairHi);
        ThickLine(px, w, h, tx + 4, y + 18, tx - 2 + hairSway / 2, y - 8, 5, Hair, HairHi);
        RectO(px, w, h, tx - 4 + hairSway / 2, y - 16, 12, 18, Hair, Outline);
        Rect(px, w, h, tx - 2 + hairSway / 2, y - 14, 6, 12, HairHi);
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
