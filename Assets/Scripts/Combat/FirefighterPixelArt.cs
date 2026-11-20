using UnityEngine;

/// <summary>
/// Higher-detail procedural pixel firefighter inspired by Jorge's concept sheet
/// (olive bunker, red helmet, yellow tank) — JPG is never loaded at runtime.
/// </summary>
public static class FirefighterPixelArt
{
    // --- Palette (concept-inspired) ---
    static readonly Color Outline = new Color(0.08f, 0.07f, 0.06f, 1f);
    static readonly Color Olive = new Color(0.45f, 0.50f, 0.30f);
    static readonly Color OliveMid = new Color(0.38f, 0.42f, 0.24f);
    static readonly Color OliveDark = new Color(0.28f, 0.32f, 0.16f);
    static readonly Color OliveHi = new Color(0.55f, 0.60f, 0.38f);
    static readonly Color StripeY = new Color(0.95f, 0.88f, 0.35f);
    static readonly Color StripeG = new Color(0.75f, 0.78f, 0.72f);
    static readonly Color Helmet = new Color(0.86f, 0.14f, 0.10f);
    static readonly Color HelmetMid = new Color(0.72f, 0.10f, 0.08f);
    static readonly Color HelmetDark = new Color(0.48f, 0.07f, 0.05f);
    static readonly Color HelmetHi = new Color(0.95f, 0.35f, 0.28f);
    static readonly Color Crest = new Color(0.95f, 0.85f, 0.25f);
    static readonly Color Mask = new Color(0.18f, 0.18f, 0.20f);
    static readonly Color MaskLens = new Color(0.22f, 0.28f, 0.32f);
    static readonly Color Tank = new Color(0.93f, 0.78f, 0.16f);
    static readonly Color TankMid = new Color(0.82f, 0.66f, 0.10f);
    static readonly Color TankDark = new Color(0.62f, 0.48f, 0.08f);
    static readonly Color TankHi = new Color(0.98f, 0.90f, 0.45f);
    static readonly Color Boot = new Color(0.10f, 0.09f, 0.08f);
    static readonly Color BootHi = new Color(0.22f, 0.20f, 0.18f);
    static readonly Color Glove = new Color(0.16f, 0.15f, 0.14f);
    static readonly Color Hose = new Color(0.72f, 0.68f, 0.55f);
    static readonly Color HoseDark = new Color(0.52f, 0.48f, 0.38f);
    static readonly Color Nozzle = new Color(0.50f, 0.54f, 0.58f);
    static readonly Color NozzleDark = new Color(0.32f, 0.35f, 0.38f);
    static readonly Color ExtRed = new Color(0.88f, 0.16f, 0.12f);
    static readonly Color ExtDark = new Color(0.55f, 0.08f, 0.06f);
    static readonly Color ExtLabel = new Color(0.95f, 0.95f, 0.90f);
    static readonly Color WaterCore = new Color(0.55f, 0.82f, 1f, 0.95f);
    static readonly Color WaterMid = new Color(0.35f, 0.65f, 0.95f, 0.85f);
    static readonly Color WaterEdge = new Color(0.85f, 0.95f, 1f, 0.45f);
    static readonly Color FogWhite = new Color(0.92f, 0.95f, 0.98f, 0.55f);
    static readonly Color FogBlue = new Color(0.65f, 0.82f, 0.95f, 0.4f);

    const float Ppu = 40f;
    const int CanvasW = 64;
    const int CanvasH = 72;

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

    /// <summary>
    /// World-space capsule size at visual scale 1 (sprite ~64×72 @ 40 ppu → ~1.6×1.8).
    /// Slightly inset from silhouette so feet/helmet tips don't snag.
    /// </summary>
    public static Vector2 BodyColliderSize => new Vector2(0.78f, 1.78f);

    static void Ensure()
    {
        if (ready) return;
        ready = true;
        walk = new Sprite[5];
        for (int i = 0; i < 5; i++)
            walk[i] = BuildPose(AimKind.HoseFwd, i, walking: true);
        hoseFwd = BuildPose(AimKind.HoseFwd, 0, walking: false);
        hoseUp = BuildPose(AimKind.HoseUp, 0, walking: false);
        hoseDown = BuildPose(AimKind.HoseDown, 0, walking: false);
        extFwd = BuildPose(AimKind.ExtFwd, 0, walking: false);
        extUp = BuildPose(AimKind.ExtUp, 0, walking: false);
        extDown = BuildPose(AimKind.ExtDown, 0, walking: false);
        collapse = BuildCollapse();
        stream = BuildStream();
        fog = BuildFog();
        plume = BuildPlume();
    }

    enum AimKind { HoseFwd, HoseUp, HoseDown, ExtFwd, ExtUp, ExtDown }

    static Sprite BuildPose(AimKind kind, int walkPhase, bool walking)
    {
        int w = CanvasW, h = CanvasH;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        // Walk offsets: 0 idle-ish, 1–4 stride
        int[] frontLeg = { 0, 3, 5, 2, -2 };
        int[] backLeg = { 0, -2, -4, 1, 3 };
        int fl = walking ? frontLeg[walkPhase % 5] : 0;
        int bl = walking ? backLeg[walkPhase % 5] : 0;
        int bob = walking && (walkPhase == 1 || walkPhase == 3) ? 1 : 0;

        int baseY = 2 + bob;
        bool hose = kind <= AimKind.HoseDown;
        int aim = kind == AimKind.HoseUp || kind == AimKind.ExtUp ? 1
            : (kind == AimKind.HoseDown || kind == AimKind.ExtDown ? -1 : 0);

        // --- Legs / boots ---
        DrawBoot(px, w, h, 22 + bl, baseY, true);
        DrawBoot(px, w, h, 34 + fl, baseY, false);
        DrawLeg(px, w, h, 24 + bl, baseY + 5, OliveDark, OliveMid);
        DrawLeg(px, w, h, 35 + fl, baseY + 5, OliveMid, Olive);
        // Shin reflective bands
        HStripe(px, w, h, 24 + bl, baseY + 10, 7, StripeY, StripeG);
        HStripe(px, w, h, 35 + fl, baseY + 10, 7, StripeY, StripeG);

        // --- Torso bunker coat ---
        int ty = baseY + 18;
        DrawCoat(px, w, h, 20, ty);

        // --- SCBA yellow tank (back / left) ---
        DrawTank(px, w, h, 10, ty + 2);

        // Hose trailing from tank (always when hose tool)
        if (hose)
        {
            RectO(px, w, h, 12, ty - 2, 14, 3, Hose, HoseDark);
            RectO(px, w, h, 8, ty + 8, 5, 3, HoseDark, Outline);
        }

        // --- Head: mask + red helmet ---
        int hy = ty + 18;
        DrawHead(px, w, h, 26, hy);

        // --- Arms + tool ---
        int armY = ty + 6 + aim * 3;
        DrawArm(px, w, h, 36, armY, aim);

        if (hose)
            DrawHoseNozzle(px, w, h, 42, armY + 1 + aim * 2, aim);
        else
            DrawExtinguisher(px, w, h, 40, armY - 4 + aim * 2, aim);

        return ToSprite(px, w, h, "PixelFF_" + kind + "_w" + walkPhase, Ppu, new Vector2(0.48f, 0.04f));
    }

    static void DrawBoot(Color[] px, int w, int h, int x, int y, bool rear)
    {
        RectO(px, w, h, x, y, 9, 5, Boot, Outline);
        Rect(px, w, h, x + 1, y + 3, 6, 1, BootHi);
        if (!rear)
            Rect(px, w, h, x + 6, y, 4, 3, Boot); // toe
    }

    static void DrawLeg(Color[] px, int w, int h, int x, int y, Color shade, Color lit)
    {
        RectO(px, w, h, x, y, 8, 14, shade, Outline);
        Rect(px, w, h, x + 1, y + 1, 3, 12, lit);
        Rect(px, w, h, x + 5, y + 2, 2, 10, OliveDark);
    }

    static void DrawCoat(Color[] px, int w, int h, int x, int y)
    {
        RectO(px, w, h, x, y, 22, 20, Olive, Outline);
        Rect(px, w, h, x + 1, y + 1, 8, 17, OliveHi);      // shoulder highlight
        Rect(px, w, h, x + 14, y + 2, 7, 16, OliveMid);     // front shade
        Rect(px, w, h, x + 2, y + 16, 18, 3, OliveDark);     // waist shadow
        // Dual reflective stripes (yellow + grey)
        HStripe(px, w, h, x + 1, y + 6, 20, StripeY, StripeG);
        HStripe(px, w, h, x + 1, y + 12, 20, StripeY, StripeG);
        // Collar
        RectO(px, w, h, x + 6, y + 17, 12, 3, OliveDark, Outline);
    }

    static void DrawTank(Color[] px, int w, int h, int x, int y)
    {
        RectO(px, w, h, x, y, 10, 18, TankMid, Outline);
        Rect(px, w, h, x + 1, y + 1, 4, 16, TankHi);
        Rect(px, w, h, x + 6, y + 2, 3, 14, TankDark);
        // Straps
        Rect(px, w, h, x + 9, y + 4, 3, 2, OliveDark);
        Rect(px, w, h, x + 9, y + 12, 3, 2, OliveDark);
        // Valve / regulator
        RectO(px, w, h, x + 2, y + 16, 6, 4, Nozzle, Outline);
        Rect(px, w, h, x + 3, y + 17, 4, 2, NozzleDark);
        // Breathing tube toward mask
        Rect(px, w, h, x + 7, y + 14, 8, 2, Mask);
        Rect(px, w, h, x + 14, y + 12, 2, 4, Mask);
    }

    static void DrawHead(Color[] px, int w, int h, int x, int y)
    {
        // Mask / SCBA facepiece
        RectO(px, w, h, x + 2, y, 14, 10, Mask, Outline);
        Rect(px, w, h, x + 4, y + 2, 8, 5, MaskLens);
        Rect(px, w, h, x + 5, y + 3, 3, 2, new Color(0.4f, 0.55f, 0.6f, 0.7f)); // lens glint
        // Helmet shell
        RectO(px, w, h, x, y + 6, 18, 12, HelmetMid, Outline);
        Rect(px, w, h, x + 1, y + 8, 10, 8, Helmet);
        Rect(px, w, h, x + 1, y + 14, 14, 3, HelmetHi);
        Rect(px, w, h, x + 12, y + 7, 5, 9, HelmetDark);
        // Brim
        RectO(px, w, h, x - 2, y + 6, 22, 3, HelmetDark, Outline);
        // Crest / badge
        RectO(px, w, h, x + 6, y + 15, 6, 5, Crest, Outline);
        Rect(px, w, h, x + 7, y + 16, 4, 3, StripeY);
    }

    static void DrawArm(Color[] px, int w, int h, int x, int y, int aim)
    {
        int dy = aim * 2;
        RectO(px, w, h, x, y + dy, 12, 6, OliveMid, Outline);
        Rect(px, w, h, x + 1, y + 1 + dy, 5, 4, OliveHi);
        HStripe(px, w, h, x + 1, y + 2 + dy, 10, StripeY, StripeG);
        // Glove
        RectO(px, w, h, x + 10, y - 1 + dy, 7, 8, Glove, Outline);
        Rect(px, w, h, x + 11, y + dy, 4, 5, BootHi);
    }

    static void DrawHoseNozzle(Color[] px, int w, int h, int x, int y, int aim)
    {
        int dy = aim * 3;
        // Hose segment in hands
        RectO(px, w, h, x - 6, y + 1 + dy, 10, 4, Hose, Outline);
        Rect(px, w, h, x - 5, y + 2 + dy, 8, 2, HoseDark);
        // Nozzle body
        RectO(px, w, h, x + 2, y + dy, 10, 7, Nozzle, Outline);
        Rect(px, w, h, x + 3, y + 1 + dy, 6, 5, NozzleDark);
        Rect(px, w, h, x + 10, y + 2 + dy, 4, 3, WaterCore); // tip drip
        // Angle hint for up/down
        if (aim > 0)
            Rect(px, w, h, x + 8, y + 6 + dy, 5, 3, Nozzle);
        else if (aim < 0)
            Rect(px, w, h, x + 8, y - 2 + dy, 5, 3, Nozzle);
    }

    static void DrawExtinguisher(Color[] px, int w, int h, int x, int y, int aim)
    {
        int dy = aim * 2;
        RectO(px, w, h, x, y + dy, 9, 18, ExtRed, Outline);
        Rect(px, w, h, x + 1, y + 1 + dy, 3, 16, new Color(1f, 0.35f, 0.28f));
        Rect(px, w, h, x + 6, y + 2 + dy, 2, 14, ExtDark);
        RectO(px, w, h, x + 1, y + 7 + dy, 7, 5, ExtLabel, Outline);
        Rect(px, w, h, x + 2, y + 9 + dy, 5, 2, Outline); // "A" bar
        // Handle + hose
        RectO(px, w, h, x + 2, y + 16 + dy, 5, 4, Nozzle, Outline);
        RectO(px, w, h, x + 6, y + 14 + dy, 8, 3, NozzleDark, Outline);
        Rect(px, w, h, x + 12, y + 13 + dy + aim, 4, 3, FogWhite);
    }

    static Sprite BuildCollapse()
    {
        int w = 72, h = 48;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        // Hands on ground
        RectO(px, w, h, 14, 2, 10, 6, Glove, Outline);
        RectO(px, w, h, 42, 2, 10, 6, Glove, Outline);
        // Knees / shins
        RectO(px, w, h, 18, 4, 12, 10, OliveDark, Outline);
        RectO(px, w, h, 38, 4, 12, 10, OliveDark, Outline);
        HStripe(px, w, h, 19, 8, 10, StripeY, StripeG);
        HStripe(px, w, h, 39, 8, 10, StripeY, StripeG);
        // Hunched torso
        RectO(px, w, h, 20, 12, 28, 14, Olive, Outline);
        Rect(px, w, h, 21, 13, 10, 11, OliveHi);
        HStripe(px, w, h, 21, 16, 26, StripeY, StripeG);
        HStripe(px, w, h, 21, 21, 26, StripeY, StripeG);
        // Tank on side/back
        RectO(px, w, h, 12, 14, 10, 14, TankMid, Outline);
        Rect(px, w, h, 13, 15, 4, 12, TankHi);
        // Bowed head + helmet
        RectO(px, w, h, 28, 22, 16, 12, HelmetMid, Outline);
        Rect(px, w, h, 29, 24, 10, 8, Helmet);
        RectO(px, w, h, 30, 20, 12, 6, Mask, Outline);
        RectO(px, w, h, 32, 30, 6, 4, Crest, Outline);

        return ToSprite(px, w, h, "PixelFF_Collapse", Ppu, new Vector2(0.5f, 0.06f));
    }

    static Sprite BuildStream()
    {
        const int w = 80, h = 20;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));
        int cy = h / 2;
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            int half = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(1.2f, 4.2f, Mathf.Pow(t, 0.65f))));
            for (int y = cy - half - 1; y <= cy + half + 1; y++)
            {
                if (y < 0 || y >= h) continue;
                float ny = Mathf.Abs(y - cy) / (float)Mathf.Max(1, half);
                Color c = ny > 0.85f ? WaterEdge : (ny > 0.4f ? WaterMid : WaterCore);
                c.a *= Mathf.Lerp(1f, 0.25f, t) * (1f - ny * 0.35f);
                // Frothy tip
                if (t > 0.75f && ny < 0.7f)
                    c = Color.Lerp(c, WaterEdge, (t - 0.75f) * 3f);
                // Droplet gaps
                if (t > 0.5f && ((x + y * 3) % 7) == 0)
                    c.a *= 0.35f;
                px[y * w + x] = c;
            }
        }
        return ToSprite(px, w, h, "PixelWaterStream", Ppu, new Vector2(0f, 0.5f));
    }

    static Sprite BuildFog()
    {
        const int w = 72, h = 48;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));
        int cy = h / 2;
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            int half = Mathf.RoundToInt(Mathf.Lerp(2f, h * 0.48f, Mathf.Sqrt(t)));
            for (int y = cy - half; y <= cy + half; y++)
            {
                if (y < 0 || y >= h) continue;
                float ny = Mathf.Abs(y - cy) / (float)Mathf.Max(1, half);
                // Soft cone with billow noise
                float billow = 0.5f + 0.5f * Mathf.Sin(x * 0.35f + y * 0.22f);
                Color c = Color.Lerp(FogBlue, FogWhite, ny * 0.6f + billow * 0.3f);
                c.a *= Mathf.Lerp(0.75f, 0.12f, t) * (1f - ny * 0.55f) * Mathf.Lerp(0.7f, 1f, billow);
                if (((x * 3 + y * 5) % 6) == 0) c.a *= 0.4f;
                px[y * w + x] = c;
            }
        }
        return ToSprite(px, w, h, "PixelWaterFog", Ppu, new Vector2(0f, 0.5f));
    }

    static Sprite BuildPlume()
    {
        const int w = 40, h = 24;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));
        Color powder = new Color(0.94f, 0.94f, 0.96f, 0.85f);
        Color edge = new Color(0.8f, 0.82f, 0.88f, 0.35f);
        int cy = h / 2;
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            int half = Mathf.RoundToInt(Mathf.Lerp(1.5f, h * 0.42f, Mathf.Sqrt(t)));
            for (int y = cy - half; y <= cy + half; y++)
            {
                if (y < 0 || y >= h) continue;
                float ny = Mathf.Abs(y - cy) / (float)Mathf.Max(1, half);
                Color c = ny > 0.65f ? edge : powder;
                c.a *= Mathf.Lerp(0.95f, 0.15f, t);
                px[y * w + x] = c;
            }
        }
        return ToSprite(px, w, h, "PixelExtPlume", Ppu, new Vector2(0f, 0.5f));
    }

    // --- Drawing helpers ---

    static void HStripe(Color[] px, int w, int h, int x, int y, int len, Color a, Color b)
    {
        Rect(px, w, h, x, y, len, 1, a);
        Rect(px, w, h, x, y + 1, len, 1, b);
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

    /// <summary>Filled rect with 1px outline.</summary>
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
