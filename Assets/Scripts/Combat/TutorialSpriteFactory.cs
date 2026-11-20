using UnityEngine;

/// <summary>
/// Procedural Texture2D sprites for Level 1 tutorial (storyboard-readable, not final pixel art).
/// Side-view firefighter, trash-barrel fire, hose stream / fog cone, extinguisher + plume.
/// </summary>
public static class TutorialSpriteFactory
{
    static Sprite s_Firefighter;
    static Sprite s_Fire;
    static Sprite s_FireBarrel;
    static Sprite s_HoseIcon;
    static Sprite s_ExtAIcon;
    static Sprite s_Hydrant;
    static Sprite s_Truck;
    static Sprite s_FloorTile;
    static Sprite s_WallPanel;
    static Sprite s_Window;
    static Sprite s_StraightStream;
    static Sprite s_FogCone;
    static Sprite s_HeldHose;
    static Sprite s_HeldExtA;
    static Sprite s_ExtPlume;

    public static Sprite Firefighter => s_Firefighter != null ? s_Firefighter : (s_Firefighter = BuildFirefighter());
    public static Sprite Fire => s_Fire != null ? s_Fire : (s_Fire = BuildFire());
    public static Sprite FireBarrel => s_FireBarrel != null ? s_FireBarrel : (s_FireBarrel = BuildFireBarrel());
    public static Sprite HoseIcon => s_HoseIcon != null ? s_HoseIcon : (s_HoseIcon = BuildHoseIcon());
    public static Sprite ExtAIcon => s_ExtAIcon != null ? s_ExtAIcon : (s_ExtAIcon = BuildExtAIcon());
    public static Sprite Hydrant => s_Hydrant != null ? s_Hydrant : (s_Hydrant = BuildHydrant());
    public static Sprite Truck => s_Truck != null ? s_Truck : (s_Truck = BuildTruck());
    public static Sprite FloorTile => s_FloorTile != null ? s_FloorTile : (s_FloorTile = BuildFloorTile());
    public static Sprite WallPanel => s_WallPanel != null ? s_WallPanel : (s_WallPanel = BuildWallPanel());
    public static Sprite Window => s_Window != null ? s_Window : (s_Window = BuildWindow());
    public static Sprite StraightStream => s_StraightStream != null ? s_StraightStream : (s_StraightStream = BuildStraightStream());
    public static Sprite FogCone => s_FogCone != null ? s_FogCone : (s_FogCone = BuildFogCone());
    public static Sprite HeldHose => s_HeldHose != null ? s_HeldHose : (s_HeldHose = BuildHeldHose());
    public static Sprite HeldExtA => s_HeldExtA != null ? s_HeldExtA : (s_HeldExtA = BuildHeldExtA());
    public static Sprite ExtPlume => s_ExtPlume != null ? s_ExtPlume : (s_ExtPlume = BuildExtPlume());

    /// <summary>Side-view turnout + helmet silhouette, arms forward (storyboard combat pose).</summary>
    static Sprite BuildFirefighter()
    {
        const int w = 40, h = 52;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        Color boot = new Color(0.14f, 0.1f, 0.07f);
        Color pants = new Color(0.82f, 0.58f, 0.08f);
        Color coat = new Color(0.95f, 0.74f, 0.12f);
        Color stripe = new Color(0.96f, 0.96f, 0.88f);
        Color helmet = new Color(0.9f, 0.12f, 0.1f);
        Color visor = new Color(0.28f, 0.48f, 0.68f, 0.9f);
        Color scba = new Color(0.42f, 0.45f, 0.5f);
        Color glove = new Color(0.75f, 0.55f, 0.1f);

        // Boots (side stance — rear foot slightly back)
        Rect(px, w, h, 10, 1, 8, 6, boot);
        Rect(px, w, h, 20, 1, 9, 6, boot);

        // Legs / turnout pants (lean forward)
        Rect(px, w, h, 12, 7, 8, 14, pants);
        Rect(px, w, h, 19, 7, 8, 14, pants);
        Rect(px, w, h, 11, 18, 16, 3, pants);

        // Coat torso
        Rect(px, w, h, 10, 20, 18, 16, coat);
        Rect(px, w, h, 10, 26, 18, 3, stripe);
        Rect(px, w, h, 10, 32, 18, 2, stripe);

        // SCBA tank (back / left of silhouette)
        Rect(px, w, h, 6, 22, 6, 14, scba);
        Rect(px, w, h, 7, 34, 4, 3, new Color(0.35f, 0.38f, 0.42f));

        // Forward arms holding tool (right side)
        Rect(px, w, h, 24, 24, 12, 5, coat);
        Rect(px, w, h, 34, 23, 5, 6, glove);
        // Rear arm hint
        Rect(px, w, h, 16, 22, 6, 4, new Color(0.88f, 0.66f, 0.1f));

        // Helmet + brim
        Rect(px, w, h, 14, 38, 14, 9, helmet);
        Rect(px, w, h, 12, 38, 18, 3, new Color(0.78f, 0.1f, 0.08f));
        Rect(px, w, h, 17, 36, 9, 3, visor);
        // Helmet crest
        Rect(px, w, h, 19, 45, 4, 3, new Color(0.95f, 0.85f, 0.2f));

        return ToSprite(px, w, h, "TutorialFirefighter", 36f);
    }

    /// <summary>Flame plume only (child of barrel fire object).</summary>
    static Sprite BuildFire()
    {
        const int w = 36, h = 44;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        Color outer = new Color(1f, 0.28f, 0.04f, 0.95f);
        Color mid = new Color(1f, 0.58f, 0.08f, 0.95f);
        Color core = new Color(1f, 0.9f, 0.4f, 0.95f);
        Color tip = new Color(1f, 0.95f, 0.7f, 0.85f);

        for (int y = 0; y < h; y++)
        {
            float t = y / (float)(h - 1);
            float widthMul = Mathf.Lerp(0.35f, 1f, 1f - t * t);
            int half = Mathf.RoundToInt(15f * widthMul * (0.7f + 0.3f * Mathf.Sin(y * 0.55f + 0.8f)));
            int cx = w / 2 + Mathf.RoundToInt(Mathf.Sin(y * 0.35f) * 1.5f);
            for (int x = cx - half; x <= cx + half; x++)
            {
                if (x < 0 || x >= w) continue;
                float nx = Mathf.Abs(x - cx) / (float)Mathf.Max(1, half);
                Color c = nx > 0.72f ? outer : (nx > 0.38f ? mid : core);
                if (t > 0.78f && nx < 0.45f)
                    c = tip;
                if (t < 0.12f)
                    c = Color.Lerp(c, new Color(0.35f, 0.12f, 0.04f, 0.95f), 0.45f);
                px[y * w + x] = c;
            }
        }

        // Twin tips for recognizable flame silhouette
        for (int y = h - 10; y < h; y++)
        {
            float tipT = (y - (h - 10)) / 9f;
            int half = Mathf.RoundToInt(Mathf.Lerp(5f, 1f, tipT));
            for (int x = 10 - half; x <= 10 + half; x++)
                if (x >= 0 && x < w) px[y * w + x] = tip;
            for (int x = 26 - half; x <= 26 + half; x++)
                if (x >= 0 && x < w) px[y * w + x] = mid;
        }

        return ToSprite(px, w, h, "TutorialFire", 32f);
    }

    /// <summary>Trash / drum burnable object with flame glyph on the side (storyboard barrel).</summary>
    static Sprite BuildFireBarrel()
    {
        const int w = 32, h = 36;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        Color drum = new Color(0.42f, 0.38f, 0.32f);
        Color rim = new Color(0.28f, 0.26f, 0.22f);
        Color band = new Color(0.55f, 0.5f, 0.4f);
        Color lid = new Color(0.22f, 0.2f, 0.18f);

        // Drum body
        Rect(px, w, h, 6, 2, 20, 26, drum);
        // Vertical rivets / seams
        for (int y = 4; y < 26; y += 3)
        {
            Set(px, w, h, 8, y, rim);
            Set(px, w, h, 23, y, rim);
        }
        // Metal bands
        Rect(px, w, h, 5, 8, 22, 2, band);
        Rect(px, w, h, 5, 18, 22, 2, band);
        // Rim / lid
        Rect(px, w, h, 5, 26, 22, 4, lid);
        Rect(px, w, h, 7, 28, 18, 2, new Color(0.35f, 0.32f, 0.28f));

        // Flame hazard mark on side (storyboard icon)
        Color mark = new Color(0.95f, 0.45f, 0.1f);
        Rect(px, w, h, 13, 11, 6, 5, mark);
        Rect(px, w, h, 14, 15, 4, 3, new Color(1f, 0.75f, 0.2f));
        Rect(px, w, h, 15, 10, 2, 2, mark);

        // Soft ground shadow under drum
        Rect(px, w, h, 8, 0, 16, 2, new Color(0.08f, 0.07f, 0.06f, 0.55f));

        return ToSprite(px, w, h, "TutorialFireBarrel", 28f);
    }

    static Sprite BuildHoseIcon()
    {
        const int w = 24, h = 24;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0.12f, 0.14f, 0.16f, 0.55f));
        for (int i = 0; i < 3; i++)
            Ring(px, w, h, 12, 12, 8 - i * 2, new Color(0.75f, 0.18f, 0.12f));
        Rect(px, w, h, 16, 10, 6, 4, new Color(0.55f, 0.58f, 0.62f));
        Rect(px, w, h, 20, 11, 3, 2, new Color(0.45f, 0.75f, 1f));
        return ToSprite(px, w, h, "TutorialHoseIcon", 24f);
    }

    static Sprite BuildExtAIcon()
    {
        const int w = 24, h = 24;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0.12f, 0.14f, 0.16f, 0.55f));
        Rect(px, w, h, 8, 4, 8, 16, new Color(0.85f, 0.2f, 0.15f));
        Rect(px, w, h, 9, 14, 6, 4, new Color(0.95f, 0.95f, 0.9f));
        Rect(px, w, h, 10, 19, 4, 3, new Color(0.4f, 0.42f, 0.45f));
        Rect(px, w, h, 14, 16, 6, 2, new Color(0.35f, 0.38f, 0.4f));
        Rect(px, w, h, 10, 6, 4, 2, new Color(0.15f, 0.15f, 0.18f));
        return ToSprite(px, w, h, "TutorialExtAIcon", 24f);
    }

    static Sprite BuildHydrant()
    {
        const int w = 20, h = 28;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));
        Color blue = new Color(0.15f, 0.45f, 0.85f);
        Rect(px, w, h, 6, 2, 8, 18, blue);
        Rect(px, w, h, 4, 14, 12, 4, blue);
        Rect(px, w, h, 8, 18, 4, 6, new Color(0.75f, 0.2f, 0.15f));
        Rect(px, w, h, 5, 0, 10, 3, new Color(0.35f, 0.35f, 0.38f));
        return ToSprite(px, w, h, "TutorialHydrant", 20f);
    }

    static Sprite BuildTruck()
    {
        const int w = 48, h = 28;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));
        Color red = new Color(0.85f, 0.12f, 0.1f);
        Rect(px, w, h, 4, 6, 36, 14, red);
        Rect(px, w, h, 28, 12, 14, 10, new Color(0.75f, 0.1f, 0.08f));
        Rect(px, w, h, 32, 14, 8, 6, new Color(0.45f, 0.7f, 0.9f, 0.85f));
        Rect(px, w, h, 8, 2, 6, 6, new Color(0.12f, 0.12f, 0.14f));
        Rect(px, w, h, 30, 2, 6, 6, new Color(0.12f, 0.12f, 0.14f));
        Rect(px, w, h, 6, 18, 22, 2, new Color(0.9f, 0.75f, 0.2f));
        return ToSprite(px, w, h, "TutorialTruck", 24f);
    }

    static Sprite BuildFloorTile()
    {
        const int w = 16, h = 16;
        var px = new Color[w * h];
        Color a = new Color(0.38f, 0.32f, 0.26f);
        Color b = new Color(0.32f, 0.28f, 0.22f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = ((x < 8) ^ (y < 8)) ? a : b;
        for (int i = 0; i < w; i++)
        {
            px[7 * w + i] = new Color(0.22f, 0.2f, 0.18f);
            px[i * w + 7] = new Color(0.22f, 0.2f, 0.18f);
        }
        return ToSprite(px, w, h, "TutorialFloor", 16f);
    }

    static Sprite BuildWallPanel()
    {
        const int w = 16, h = 16;
        var px = new Color[w * h];
        Color baseC = new Color(0.55f, 0.52f, 0.46f);
        Fill(px, w, h, baseC);
        for (int y = 0; y < h; y += 4)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color(0.45f, 0.42f, 0.38f);
        for (int y = 1; y < h; y += 4)
            for (int x = 0; x < w; x++)
                if ((x + y) % 5 == 0)
                    px[y * w + x] = new Color(0.5f, 0.47f, 0.42f);
        return ToSprite(px, w, h, "TutorialWall", 16f);
    }

    static Sprite BuildWindow()
    {
        const int w = 16, h = 16;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0.25f, 0.28f, 0.32f));
        Rect(px, w, h, 2, 2, 12, 12, new Color(0.42f, 0.62f, 0.78f, 0.8f));
        Rect(px, w, h, 7, 2, 2, 12, new Color(0.22f, 0.24f, 0.28f));
        Rect(px, w, h, 2, 7, 12, 2, new Color(0.22f, 0.24f, 0.28f));
        return ToSprite(px, w, h, "TutorialWindow", 16f);
    }

    /// <summary>Narrow horizontal water jet (chorro directo). Pivot at nozzle.</summary>
    static Sprite BuildStraightStream()
    {
        const int w = 48, h = 12;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        Color core = new Color(0.55f, 0.85f, 1f, 0.95f);
        Color edge = new Color(0.35f, 0.65f, 0.95f, 0.55f);
        Color tip = new Color(0.8f, 0.92f, 1f, 0.35f);

        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            int half = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(2.2f, 1.2f, t)));
            int cy = h / 2;
            for (int y = cy - half; y <= cy + half; y++)
            {
                if (y < 0 || y >= h) continue;
                float ny = Mathf.Abs(y - cy) / (float)Mathf.Max(1, half);
                Color c = ny > 0.55f ? edge : core;
                if (t > 0.82f)
                    c = Color.Lerp(c, tip, (t - 0.82f) / 0.18f);
                px[y * w + x] = c;
            }
        }

        return ToSpritePivot(px, w, h, "TutorialStraightStream", 24f, new Vector2(0f, 0.5f));
    }

    /// <summary>Wide triangular fog / cone spray (cono). Pivot at nozzle.</summary>
    static Sprite BuildFogCone()
    {
        const int w = 40, h = 36;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        Color mist = new Color(0.78f, 0.9f, 1f, 0.55f);
        Color edge = new Color(0.65f, 0.82f, 0.98f, 0.28f);

        int cy = h / 2;
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            int half = Mathf.RoundToInt(Mathf.Lerp(1.5f, h * 0.48f, t * t));
            for (int y = cy - half; y <= cy + half; y++)
            {
                if (y < 0 || y >= h) continue;
                float ny = Mathf.Abs(y - cy) / (float)Mathf.Max(1, half);
                bool hatch = ((y + x * 2) % 5) < 2;
                Color c = ny > 0.75f ? edge : mist;
                if (hatch)
                    c.a *= 0.55f;
                else
                    c.a *= 0.9f;
                if (t > 0.7f)
                    c.a *= Mathf.Lerp(1f, 0.25f, (t - 0.7f) / 0.3f);
                px[y * w + x] = c;
            }
        }

        return ToSpritePivot(px, w, h, "TutorialFogCone", 24f, new Vector2(0f, 0.5f));
    }

    /// <summary>Hose nozzle + short hose segment held in hands.</summary>
    static Sprite BuildHeldHose()
    {
        const int w = 28, h = 14;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        Color hose = new Color(0.72f, 0.16f, 0.12f);
        Color nozzle = new Color(0.55f, 0.58f, 0.62f);
        Color tip = new Color(0.4f, 0.42f, 0.46f);

        Rect(px, w, h, 0, 5, 16, 4, hose);
        Rect(px, w, h, 1, 4, 4, 6, hose);
        Rect(px, w, h, 15, 3, 8, 8, nozzle);
        Rect(px, w, h, 22, 5, 5, 4, tip);
        Rect(px, w, h, 25, 6, 3, 2, new Color(0.45f, 0.75f, 1f, 0.8f));

        return ToSpritePivot(px, w, h, "TutorialHeldHose", 28f, new Vector2(0.15f, 0.5f));
    }

    /// <summary>Handheld Ext A cylinder (storyboard extinguisher).</summary>
    static Sprite BuildHeldExtA()
    {
        const int w = 18, h = 28;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        Color body = new Color(0.88f, 0.18f, 0.14f);
        Color label = new Color(0.95f, 0.95f, 0.9f);
        Color metal = new Color(0.45f, 0.48f, 0.52f);

        Rect(px, w, h, 4, 2, 9, 18, body);
        Rect(px, w, h, 5, 12, 7, 5, label);
        Rect(px, w, h, 6, 14, 5, 2, new Color(0.15f, 0.15f, 0.18f));
        Rect(px, w, h, 6, 19, 5, 3, metal);
        Rect(px, w, h, 5, 21, 3, 4, metal);
        Rect(px, w, h, 10, 18, 7, 2, metal);
        Rect(px, w, h, 15, 16, 3, 3, new Color(0.55f, 0.58f, 0.6f));

        return ToSpritePivot(px, w, h, "TutorialHeldExtA", 28f, new Vector2(0.35f, 0.35f));
    }

    /// <summary>Short extinguisher agent plume. Pivot at nozzle.</summary>
    static Sprite BuildExtPlume()
    {
        const int w = 28, h = 18;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        Color powder = new Color(0.92f, 0.92f, 0.95f, 0.75f);
        Color edge = new Color(0.8f, 0.82f, 0.88f, 0.35f);
        int cy = h / 2;
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            int half = Mathf.RoundToInt(Mathf.Lerp(1.2f, h * 0.4f, Mathf.Sqrt(t)));
            for (int y = cy - half; y <= cy + half; y++)
            {
                if (y < 0 || y >= h) continue;
                float ny = Mathf.Abs(y - cy) / (float)Mathf.Max(1, half);
                Color c = ny > 0.65f ? edge : powder;
                c.a *= Mathf.Lerp(0.95f, 0.2f, t);
                px[y * w + x] = c;
            }
        }

        return ToSpritePivot(px, w, h, "TutorialExtPlume", 24f, new Vector2(0f, 0.5f));
    }

    static void Fill(Color[] px, int w, int h, Color c)
    {
        for (int i = 0; i < px.Length; i++)
            px[i] = c;
    }

    static void Set(Color[] px, int w, int h, int x, int y, Color c)
    {
        if (x < 0 || x >= w || y < 0 || y >= h) return;
        px[y * w + x] = c;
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

    static void Ring(Color[] px, int w, int h, int cx, int cy, int r, Color c)
    {
        for (int a = 0; a < 360; a += 4)
        {
            float rad = a * Mathf.Deg2Rad;
            int x = cx + Mathf.RoundToInt(Mathf.Cos(rad) * r);
            int y = cy + Mathf.RoundToInt(Mathf.Sin(rad) * r);
            if (x >= 0 && x < w && y >= 0 && y < h)
                px[y * w + x] = c;
        }
    }

    static Sprite ToSprite(Color[] px, int w, int h, string name, float ppu)
    {
        return ToSpritePivot(px, w, h, name, ppu, new Vector2(0.5f, 0.5f));
    }

    static Sprite ToSpritePivot(Color[] px, int w, int h, string name, float ppu, Vector2 pivot)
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
