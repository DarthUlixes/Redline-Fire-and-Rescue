using UnityEngine;

/// <summary>
/// Procedural Texture2D sprites for Level 1 tutorial (recognizable, not final pixel art).
/// Runtime-only; no ScreenCapture dependency.
/// </summary>
public static class TutorialSpriteFactory
{
    static Sprite s_Firefighter;
    static Sprite s_Fire;
    static Sprite s_HoseIcon;
    static Sprite s_ExtAIcon;
    static Sprite s_Hydrant;
    static Sprite s_Truck;
    static Sprite s_FloorTile;
    static Sprite s_WallPanel;
    static Sprite s_Window;

    public static Sprite Firefighter => s_Firefighter != null ? s_Firefighter : (s_Firefighter = BuildFirefighter());
    public static Sprite Fire => s_Fire != null ? s_Fire : (s_Fire = BuildFire());
    public static Sprite HoseIcon => s_HoseIcon != null ? s_HoseIcon : (s_HoseIcon = BuildHoseIcon());
    public static Sprite ExtAIcon => s_ExtAIcon != null ? s_ExtAIcon : (s_ExtAIcon = BuildExtAIcon());
    public static Sprite Hydrant => s_Hydrant != null ? s_Hydrant : (s_Hydrant = BuildHydrant());
    public static Sprite Truck => s_Truck != null ? s_Truck : (s_Truck = BuildTruck());
    public static Sprite FloorTile => s_FloorTile != null ? s_FloorTile : (s_FloorTile = BuildFloorTile());
    public static Sprite WallPanel => s_WallPanel != null ? s_WallPanel : (s_WallPanel = BuildWallPanel());
    public static Sprite Window => s_Window != null ? s_Window : (s_Window = BuildWindow());

    static Sprite BuildFirefighter()
    {
        const int w = 32, h = 48;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        // Boots
        Rect(px, w, h, 8, 2, 7, 6, new Color(0.18f, 0.12f, 0.08f));
        Rect(px, w, h, 17, 2, 7, 6, new Color(0.18f, 0.12f, 0.08f));
        // Legs / turnout pants
        Rect(px, w, h, 9, 8, 14, 12, new Color(0.78f, 0.55f, 0.08f));
        // Coat
        Rect(px, w, h, 7, 18, 18, 16, new Color(0.92f, 0.72f, 0.12f));
        // Reflective stripe
        Rect(px, w, h, 7, 24, 18, 3, new Color(0.95f, 0.95f, 0.85f));
        // Arms
        Rect(px, w, h, 3, 20, 5, 10, new Color(0.88f, 0.68f, 0.1f));
        Rect(px, w, h, 24, 20, 5, 10, new Color(0.88f, 0.68f, 0.1f));
        // Helmet
        Rect(px, w, h, 9, 36, 14, 8, new Color(0.88f, 0.15f, 0.12f));
        Rect(px, w, h, 11, 34, 10, 3, new Color(0.75f, 0.12f, 0.1f));
        // Visor / face
        Rect(px, w, h, 12, 32, 8, 4, new Color(0.35f, 0.55f, 0.75f, 0.85f));
        // SCBA tank hint
        Rect(px, w, h, 22, 22, 5, 12, new Color(0.45f, 0.48f, 0.52f));

        return ToSprite(px, w, h, "TutorialFirefighter", 32f);
    }

    static Sprite BuildFire()
    {
        const int w = 32, h = 40;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        Color outer = new Color(1f, 0.35f, 0.05f, 0.95f);
        Color mid = new Color(1f, 0.65f, 0.12f, 0.95f);
        Color core = new Color(1f, 0.92f, 0.45f, 0.95f);

        // Layered flame silhouette
        for (int y = 0; y < h; y++)
        {
            float t = y / (float)(h - 1);
            int half = Mathf.RoundToInt(Mathf.Lerp(2f, 14f, 1f - t * t) * (0.55f + 0.45f * Mathf.Sin(y * 0.45f)));
            int cx = w / 2;
            for (int x = cx - half; x <= cx + half; x++)
            {
                if (x < 0 || x >= w) continue;
                float nx = Mathf.Abs(x - cx) / (float)Mathf.Max(1, half);
                Color c = nx > 0.7f ? outer : (nx > 0.35f ? mid : core);
                if (t > 0.82f && nx < 0.4f)
                    c = new Color(0.25f, 0.12f, 0.06f, 0.9f); // ember base
                px[y * w + x] = c;
            }
        }

        return ToSprite(px, w, h, "TutorialFire", 32f);
    }

    static Sprite BuildHoseIcon()
    {
        const int w = 24, h = 24;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0.12f, 0.14f, 0.16f, 0.55f));
        // Coil
        for (int i = 0; i < 3; i++)
            Ring(px, w, h, 12, 12, 8 - i * 2, new Color(0.75f, 0.18f, 0.12f));
        // Nozzle tip
        Rect(px, w, h, 16, 10, 6, 4, new Color(0.55f, 0.58f, 0.62f));
        Rect(px, w, h, 20, 11, 3, 2, new Color(0.45f, 0.75f, 1f));
        return ToSprite(px, w, h, "TutorialHoseIcon", 24f);
    }

    static Sprite BuildExtAIcon()
    {
        const int w = 24, h = 24;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0.12f, 0.14f, 0.16f, 0.55f));
        // Cylinder
        Rect(px, w, h, 8, 4, 8, 16, new Color(0.85f, 0.2f, 0.15f));
        Rect(px, w, h, 9, 14, 6, 4, new Color(0.95f, 0.95f, 0.9f));
        // Handle / hose
        Rect(px, w, h, 10, 19, 4, 3, new Color(0.4f, 0.42f, 0.45f));
        Rect(px, w, h, 14, 16, 6, 2, new Color(0.35f, 0.38f, 0.4f));
        // "A"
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
        // Cab window
        Rect(px, w, h, 32, 14, 8, 6, new Color(0.45f, 0.7f, 0.9f, 0.85f));
        // Wheels
        Rect(px, w, h, 8, 2, 6, 6, new Color(0.12f, 0.12f, 0.14f));
        Rect(px, w, h, 30, 2, 6, 6, new Color(0.12f, 0.12f, 0.14f));
        // Ladder hint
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
        // Grout lines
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
        Color baseC = new Color(0.42f, 0.4f, 0.36f);
        Fill(px, w, h, baseC);
        for (int y = 0; y < h; y += 4)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color(0.32f, 0.3f, 0.28f);
        return ToSprite(px, w, h, "TutorialWall", 16f);
    }

    static Sprite BuildWindow()
    {
        const int w = 16, h = 16;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0.25f, 0.28f, 0.32f));
        Rect(px, w, h, 2, 2, 12, 12, new Color(0.35f, 0.55f, 0.7f, 0.75f));
        Rect(px, w, h, 7, 2, 2, 12, new Color(0.22f, 0.24f, 0.28f));
        Rect(px, w, h, 2, 7, 12, 2, new Color(0.22f, 0.24f, 0.28f));
        return ToSprite(px, w, h, "TutorialWindow", 16f);
    }

    static void Fill(Color[] px, int w, int h, Color c)
    {
        for (int i = 0; i < px.Length; i++)
            px[i] = c;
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
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.name = name + "Tex";
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels(px);
        tex.Apply(false, false);
        var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
        sp.name = name;
        return sp;
    }
}
