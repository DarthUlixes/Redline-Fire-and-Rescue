using UnityEngine;

/// <summary>
/// Original procedural pixel sprites inspired by Jorge's concept sheet (style reference only —
/// the JPG is never loaded at runtime). Olive bunker, red helmet, yellow O2 tank, hose/ext,
/// aim poses, water FX, collapse.
/// </summary>
public static class FirefighterPixelArt
{
    // Palette from concept look
    static readonly Color Olive = new Color(0.42f, 0.48f, 0.28f);
    static readonly Color OliveDark = new Color(0.30f, 0.34f, 0.18f);
    static readonly Color Stripe = new Color(0.92f, 0.88f, 0.55f);
    static readonly Color Helmet = new Color(0.82f, 0.12f, 0.10f);
    static readonly Color HelmetDark = new Color(0.55f, 0.08f, 0.06f);
    static readonly Color Visor = new Color(0.15f, 0.16f, 0.18f);
    static readonly Color Tank = new Color(0.92f, 0.78f, 0.18f);
    static readonly Color TankDark = new Color(0.72f, 0.58f, 0.10f);
    static readonly Color Boot = new Color(0.12f, 0.10f, 0.08f);
    static readonly Color Glove = new Color(0.35f, 0.38f, 0.22f);
    static readonly Color Hose = new Color(0.55f, 0.52f, 0.42f);
    static readonly Color Nozzle = new Color(0.45f, 0.48f, 0.52f);
    static readonly Color ExtRed = new Color(0.85f, 0.14f, 0.12f);
    static readonly Color Water = new Color(0.45f, 0.75f, 1f, 0.9f);
    static readonly Color WaterSoft = new Color(0.7f, 0.88f, 1f, 0.55f);

    static Sprite[] walk;
    static Sprite hoseFwd, hoseUp, hoseDown;
    static Sprite extFwd, extUp, extDown;
    static Sprite collapse;
    static Sprite stream, fog, plume;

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

    /// <summary>World-space body size for CapsuleCollider2D (matches idle sprite at scale 1).</summary>
    public static Vector2 BodyColliderSize => new Vector2(0.72f, 1.72f);

    static void Ensure()
    {
        if (walk != null) return;
        walk = new Sprite[4];
        for (int i = 0; i < 4; i++)
            walk[i] = BuildPose(AimKind.HoseFwd, i);
        hoseFwd = BuildPose(AimKind.HoseFwd, 0);
        hoseUp = BuildPose(AimKind.HoseUp, 0);
        hoseDown = BuildPose(AimKind.HoseDown, 0);
        extFwd = BuildPose(AimKind.ExtFwd, 0);
        extUp = BuildPose(AimKind.ExtUp, 0);
        extDown = BuildPose(AimKind.ExtDown, 0);
        collapse = BuildCollapse();
        stream = BuildStream();
        fog = BuildFog();
        plume = BuildPlume();
    }

    enum AimKind { HoseFwd, HoseUp, HoseDown, ExtFwd, ExtUp, ExtDown }

    static Sprite BuildPose(AimKind kind, int walkPhase)
    {
        const int w = 48, h = 56;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        int legOff = walkPhase % 2 == 0 ? 0 : 2;
        int legOffB = walkPhase % 2 == 0 ? 2 : 0;
        if (walkPhase >= 2) { legOff = -legOff; legOffB = -legOffB; }

        // Boots + legs
        Rect(px, w, h, 16 + legOff, 1, 7, 5, Boot);
        Rect(px, w, h, 25 + legOffB, 1, 7, 5, Boot);
        Rect(px, w, h, 17 + legOff, 6, 6, 12, OliveDark);
        Rect(px, w, h, 26 + legOffB, 6, 6, 12, OliveDark);

        // Torso (olive bunker)
        Rect(px, w, h, 15, 18, 18, 16, Olive);
        Rect(px, w, h, 15, 24, 18, 2, Stripe);
        Rect(px, w, h, 15, 30, 18, 2, Stripe);

        // Yellow O2 tank on back (left of facing-right silhouette)
        Rect(px, w, h, 9, 20, 7, 14, Tank);
        Rect(px, w, h, 10, 21, 5, 12, TankDark);
        Rect(px, w, h, 11, 33, 4, 2, Nozzle);

        // Helmet + mask
        Rect(px, w, h, 18, 36, 13, 10, Helmet);
        Rect(px, w, h, 16, 36, 17, 3, HelmetDark);
        Rect(px, w, h, 20, 35, 9, 4, Visor);
        Rect(px, w, h, 22, 44, 4, 3, Stripe);

        bool hose = kind == AimKind.HoseFwd || kind == AimKind.HoseUp || kind == AimKind.HoseDown;
        int aimY = kind == AimKind.HoseUp || kind == AimKind.ExtUp ? 4
            : (kind == AimKind.HoseDown || kind == AimKind.ExtDown ? -4 : 0);

        // Arms
        Rect(px, w, h, 28, 24 + aimY / 2, 10, 5, Olive);
        Rect(px, w, h, 36, 23 + aimY / 2, 5, 6, Glove);

        if (hose)
        {
            // Hose line from tank + nozzle
            Rect(px, w, h, 8, 18, 10, 3, Hose);
            Rect(px, w, h, 30, 22 + aimY, 12, 4, Hose);
            Rect(px, w, h, 40, 21 + aimY, 6, 6, Nozzle);
            Rect(px, w, h, 45, 23 + aimY, 3, 3, Water);
        }
        else
        {
            // Red extinguisher
            Rect(px, w, h, 34, 16 + aimY, 7, 14, ExtRed);
            Rect(px, w, h, 35, 22 + aimY, 5, 4, new Color(0.95f, 0.95f, 0.9f));
            Rect(px, w, h, 36, 28 + aimY, 4, 3, Nozzle);
            Rect(px, w, h, 39, 26 + aimY, 6, 2, Nozzle);
        }

        return ToSprite(px, w, h, "PixelFF_" + kind + walkPhase, 32f, new Vector2(0.5f, 0.05f));
    }

    static Sprite BuildCollapse()
    {
        const int w = 56, h = 40;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));
        // Kneeling / hunched lose pose
        Rect(px, w, h, 10, 1, 10, 5, Boot);
        Rect(px, w, h, 28, 1, 10, 5, Boot);
        Rect(px, w, h, 12, 5, 26, 10, OliveDark);
        Rect(px, w, h, 14, 12, 22, 10, Olive);
        Rect(px, w, h, 14, 16, 22, 2, Stripe);
        Rect(px, w, h, 8, 10, 7, 12, Tank);
        Rect(px, w, h, 20, 20, 14, 9, Helmet);
        Rect(px, w, h, 22, 19, 10, 4, Visor);
        Rect(px, w, h, 18, 8, 8, 5, Glove);
        Rect(px, w, h, 32, 8, 8, 5, Glove);
        return ToSprite(px, w, h, "PixelFF_Collapse", 32f, new Vector2(0.5f, 0.05f));
    }

    static Sprite BuildStream()
    {
        const int w = 64, h = 16;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));
        int cy = h / 2;
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            int half = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(1.5f, 3.5f, t)));
            for (int y = cy - half; y <= cy + half; y++)
            {
                if (y < 0 || y >= h) continue;
                float ny = Mathf.Abs(y - cy) / (float)half;
                Color c = ny > 0.55f ? WaterSoft : Water;
                c.a *= Mathf.Lerp(1f, 0.35f, t);
                px[y * w + x] = c;
            }
        }
        return ToSprite(px, w, h, "PixelWaterStream", 32f, new Vector2(0f, 0.5f));
    }

    static Sprite BuildFog()
    {
        const int w = 56, h = 36;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));
        int cy = h / 2;
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            int half = Mathf.RoundToInt(Mathf.Lerp(2f, h * 0.45f, Mathf.Sqrt(t)));
            for (int y = cy - half; y <= cy + half; y++)
            {
                if (y < 0 || y >= h) continue;
                float ny = Mathf.Abs(y - cy) / (float)Mathf.Max(1, half);
                Color c = Color.Lerp(Water, WaterSoft, ny);
                c.a *= Mathf.Lerp(0.85f, 0.2f, t) * (1f - ny * 0.5f);
                if (((x + y) % 4) == 0) c.a *= 0.5f;
                px[y * w + x] = c;
            }
        }
        return ToSprite(px, w, h, "PixelWaterFog", 32f, new Vector2(0f, 0.5f));
    }

    static Sprite BuildPlume()
    {
        const int w = 32, h = 20;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));
        Color powder = new Color(0.92f, 0.92f, 0.95f, 0.8f);
        int cy = h / 2;
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            int half = Mathf.RoundToInt(Mathf.Lerp(1.2f, h * 0.4f, Mathf.Sqrt(t)));
            for (int y = cy - half; y <= cy + half; y++)
            {
                if (y < 0 || y >= h) continue;
                Color c = powder;
                c.a *= Mathf.Lerp(0.95f, 0.2f, t);
                px[y * w + x] = c;
            }
        }
        return ToSprite(px, w, h, "PixelExtPlume", 32f, new Vector2(0f, 0.5f));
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
