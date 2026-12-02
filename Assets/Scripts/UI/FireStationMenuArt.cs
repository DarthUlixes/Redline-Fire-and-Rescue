using UnityEngine;

/// <summary>
/// Procedural pixel sprites for the MainMenu fire-station diorama
/// (inspired by title-screen-firefront concept — not a photo stretch).
/// </summary>
public static class FireStationMenuArt
{
    static readonly Color Outline = new Color(0.08f, 0.07f, 0.10f, 1f);
    static readonly Color Brick = new Color(0.62f, 0.22f, 0.18f, 1f);
    static readonly Color BrickHi = new Color(0.74f, 0.32f, 0.26f, 1f);
    static readonly Color BrickSh = new Color(0.42f, 0.14f, 0.12f, 1f);
    static readonly Color Mortar = new Color(0.78f, 0.62f, 0.52f, 1f);
    static readonly Color Roof = new Color(0.22f, 0.24f, 0.28f, 1f);
    static readonly Color RoofHi = new Color(0.38f, 0.40f, 0.46f, 1f);
    static readonly Color Bay = new Color(0.10f, 0.11f, 0.14f, 1f);
    static readonly Color Glass = new Color(0.55f, 0.78f, 0.90f, 0.95f);
    static readonly Color White = new Color(0.94f, 0.94f, 0.96f, 1f);
    static readonly Color Pavement = new Color(0.28f, 0.30f, 0.34f, 1f);
    static readonly Color PavementHi = new Color(0.40f, 0.42f, 0.46f, 1f);
    static readonly Color Tree = new Color(0.28f, 0.52f, 0.28f, 1f);
    static readonly Color TreeHi = new Color(0.40f, 0.66f, 0.36f, 1f);
    static readonly Color TreeSh = new Color(0.16f, 0.34f, 0.18f, 1f);
    static readonly Color Trunk = new Color(0.36f, 0.24f, 0.14f, 1f);
    static readonly Color ConeOrange = new Color(0.95f, 0.42f, 0.12f, 1f);
    static readonly Color ConeWhite = new Color(0.94f, 0.94f, 0.92f, 1f);
    static readonly Color FlagRed = new Color(0.82f, 0.12f, 0.14f, 1f);
    static readonly Color FlagBlue = new Color(0.12f, 0.18f, 0.48f, 1f);
    static readonly Color Smoke = new Color(0.78f, 0.80f, 0.84f, 0.45f);
    static readonly Color Ember = new Color(1f, 0.55f, 0.18f, 1f);
    static readonly Color EmberHot = new Color(1f, 0.85f, 0.35f, 1f);
    static readonly Color LadderWood = new Color(0.55f, 0.38f, 0.20f, 1f);
    static readonly Color Cloud = new Color(0.92f, 0.94f, 0.97f, 0.85f);

    const float Ppu = 32f;

    static Sprite station, trees, pavement, cone, ladder, smoke, ember, cloud, lightOrb;
    static Sprite[] flagFrames;
    static bool ready;

    public static Sprite Station { get { Ensure(); return station; } }
    public static Sprite Trees { get { Ensure(); return trees; } }
    public static Sprite Pavement { get { Ensure(); return pavement; } }
    public static Sprite Cone { get { Ensure(); return cone; } }
    public static Sprite Ladder { get { Ensure(); return ladder; } }
    public static Sprite SmokePuff { get { Ensure(); return smoke; } }
    public static Sprite EmberDot { get { Ensure(); return ember; } }
    public static Sprite SoftCloud { get { Ensure(); return cloud; } }
    public static Sprite LightOrb { get { Ensure(); return lightOrb; } }
    public static Sprite FlagFrame(int i)
    {
        Ensure();
        return flagFrames[Mathf.Clamp(i, 0, flagFrames.Length - 1)];
    }
    public static int FlagFrameCount { get { Ensure(); return flagFrames.Length; } }

    static void Ensure()
    {
        if (ready) return;
        ready = true;
        station = BuildStation();
        trees = BuildTrees();
        pavement = BuildPavement();
        cone = BuildCone();
        ladder = BuildLadder();
        smoke = BuildSmoke();
        ember = BuildEmber();
        cloud = BuildCloud();
        lightOrb = BuildLightOrb();
        flagFrames = new[] { BuildFlag(0), BuildFlag(1), BuildFlag(2), BuildFlag(3) };
    }

    static Sprite BuildStation()
    {
        const int w = 220, h = 140;
        var px = new Color[w * h];
        Fill(px, Color.clear);

        // Main brick body
        BrickFill(px, w, h, 20, 18, 140, 88);
        // Clock tower
        BrickFill(px, w, h, 155, 18, 48, 108);
        // Roofs
        Rect(px, w, h, 16, 102, 148, 10, Roof);
        Rect(px, w, h, 18, 108, 144, 3, RoofHi);
        Rect(px, w, h, 152, 120, 54, 10, Roof);
        Rect(px, w, h, 154, 126, 50, 3, RoofHi);
        // Cupola
        Rect(px, w, h, 168, 128, 22, 8, Roof);
        Rect(px, w, h, 172, 134, 14, 4, White);

        // Garage bay (dark arch)
        Rect(px, w, h, 48, 18, 72, 62, Bay);
        for (int i = 0; i < 10; i++)
            Rect(px, w, h, 48 + i, 78 + i / 2, 72 - i * 2, 1, Bay);
        Rect(px, w, h, 46, 18, 76, 3, Outline);

        // Windows row
        for (int i = 0; i < 3; i++)
        {
            int wx = 36 + i * 36;
            Rect(px, w, h, wx, 88, 18, 14, Outline);
            Rect(px, w, h, wx + 2, 90, 14, 10, Glass);
            Rect(px, w, h, wx + 3, 96, 4, 2, White);
        }

        // Tower clock
        Rect(px, w, h, 164, 88, 30, 30, Outline);
        Rect(px, w, h, 166, 90, 26, 26, White);
        Rect(px, w, h, 178, 96, 2, 10, Outline); // hour
        Rect(px, w, h, 178, 102, 8, 2, Outline); // minute

        // "FIRE STATION" hint bar
        Rect(px, w, h, 42, 72, 84, 8, BrickSh);
        for (int x = 46; x < 120; x += 4)
            Rect(px, w, h, x, 74, 2, 4, White);

        // Door trim right of bay
        Rect(px, w, h, 124, 18, 16, 40, Outline);
        Rect(px, w, h, 126, 20, 12, 36, BrickHi);

        return ToSprite(px, w, h, "MenuStation", Ppu, new Vector2(0.5f, 0f));
    }

    static void BrickFill(Color[] px, int w, int h, int x, int y, int rw, int rh)
    {
        Rect(px, w, h, x, y, rw, rh, Outline);
        Rect(px, w, h, x + 1, y + 1, rw - 2, rh - 2, Brick);
        for (int by = y + 4; by < y + rh - 2; by += 6)
        {
            Rect(px, w, h, x + 2, by, rw - 4, 1, Mortar);
            int offset = ((by / 6) & 1) == 0 ? 0 : 4;
            for (int bx = x + 2 + offset; bx < x + rw - 3; bx += 8)
                Rect(px, w, h, bx, by - 4, 1, 5, Mortar);
        }
        Rect(px, w, h, x + 2, y + rh - 6, rw - 4, 3, BrickSh);
        Rect(px, w, h, x + 2, y + 2, rw - 4, 2, BrickHi);
    }

    static Sprite BuildTrees()
    {
        const int w = 280, h = 64;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        DrawTree(px, w, h, 20, 4, 28);
        DrawTree(px, w, h, 70, 0, 34);
        DrawTree(px, w, h, 130, 6, 26);
        DrawTree(px, w, h, 180, 2, 32);
        DrawTree(px, w, h, 230, 8, 24);
        DrawTree(px, w, h, 255, 4, 22);
        return ToSprite(px, w, h, "MenuTrees", Ppu, new Vector2(0.5f, 0f));
    }

    static void DrawTree(Color[] px, int w, int h, int x, int y, int r)
    {
        Rect(px, w, h, x + r - 3, y, 6, r / 2 + 4, Trunk);
        for (int i = 0; i < 3; i++)
        {
            int cy = y + r / 2 + 6 + i * (r / 4);
            int cr = r - i * 3;
            Disc(px, w, h, x + r, cy, cr, TreeSh);
            Disc(px, w, h, x + r - 2, cy + 2, cr - 3, Tree);
            Disc(px, w, h, x + r - 4, cy + 4, cr / 2, TreeHi);
        }
    }

    static Sprite BuildPavement()
    {
        const int w = 320, h = 40;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        Rect(px, w, h, 0, 0, w, h, Pavement);
        for (int x = 0; x < w; x += 24)
            Rect(px, w, h, x, 18, 16, 2, PavementHi);
        Rect(px, w, h, 0, h - 4, w, 4, new Color(0.18f, 0.19f, 0.22f, 1f));
        // curb
        Rect(px, w, h, 0, 28, w, 3, new Color(0.55f, 0.56f, 0.58f, 1f));
        return ToSprite(px, w, h, "MenuPavement", Ppu, new Vector2(0.5f, 1f));
    }

    static Sprite BuildCone()
    {
        const int w = 16, h = 22;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        for (int y = 2; y < 18; y++)
        {
            int half = Mathf.Max(1, (18 - y) / 2);
            Rect(px, w, h, 8 - half, y, half * 2, 1, y % 5 < 2 ? ConeWhite : ConeOrange);
        }
        Rect(px, w, h, 2, 0, 12, 3, Outline);
        return ToSprite(px, w, h, "MenuCone", Ppu, new Vector2(0.5f, 0f));
    }

    static Sprite BuildLadder()
    {
        const int w = 18, h = 70;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        Rect(px, w, h, 2, 0, 3, 70, LadderWood);
        Rect(px, w, h, 13, 0, 3, 70, LadderWood);
        for (int y = 4; y < 68; y += 8)
            Rect(px, w, h, 2, y, 14, 2, LadderWood);
        return ToSprite(px, w, h, "MenuLadder", Ppu, new Vector2(0.5f, 0f));
    }

    static Sprite BuildSmoke()
    {
        const int w = 24, h = 24;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        Disc(px, w, h, 12, 10, 8, Smoke);
        Disc(px, w, h, 8, 14, 6, new Color(Smoke.r, Smoke.g, Smoke.b, 0.35f));
        Disc(px, w, h, 16, 16, 5, new Color(Smoke.r, Smoke.g, Smoke.b, 0.3f));
        return ToSprite(px, w, h, "MenuSmoke", Ppu, new Vector2(0.5f, 0.5f));
    }

    static Sprite BuildEmber()
    {
        const int w = 6, h = 6;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        Rect(px, w, h, 2, 2, 2, 2, EmberHot);
        Rect(px, w, h, 1, 1, 4, 4, Ember);
        px[2 * w + 2] = EmberHot;
        return ToSprite(px, w, h, "MenuEmber", Ppu, new Vector2(0.5f, 0.5f));
    }

    static Sprite BuildCloud()
    {
        const int w = 48, h = 20;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        Disc(px, w, h, 14, 8, 8, Cloud);
        Disc(px, w, h, 24, 10, 9, Cloud);
        Disc(px, w, h, 34, 8, 7, Cloud);
        return ToSprite(px, w, h, "MenuCloud", Ppu, new Vector2(0.5f, 0.5f));
    }

    static Sprite BuildLightOrb()
    {
        const int w = 10, h = 10;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        Disc(px, w, h, 5, 5, 4, new Color(1f, 0.25f, 0.12f, 0.95f));
        Disc(px, w, h, 5, 5, 2, new Color(1f, 0.85f, 0.4f, 1f));
        return ToSprite(px, w, h, "MenuLightOrb", Ppu, new Vector2(0.5f, 0.5f));
    }

    static Sprite BuildFlag(int frame)
    {
        const int w = 28, h = 16;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        int wave = frame - 1;
        Rect(px, w, h, 0, 0, 2, 16, new Color(0.55f, 0.55f, 0.58f, 1f)); // pole tip share
        for (int y = 2; y < 14; y++)
        {
            int xOff = ((y + wave * 2) % 4 < 2) ? wave : -wave;
            bool blue = y < 8 && (y / 2 + frame) % 2 == 0;
            Color c = blue ? FlagBlue : ((y / 2) % 2 == 0 ? FlagRed : White);
            Rect(px, w, h, 3 + xOff, y, 22, 1, c);
        }
        // canton
        Rect(px, w, h, 3, 2, 10, 6, FlagBlue);
        for (int i = 0; i < 4; i++)
            Rect(px, w, h, 5 + (i % 2) * 4, 3 + (i / 2) * 2, 1, 1, White);
        return ToSprite(px, w, h, "MenuFlag_" + frame, Ppu, new Vector2(0f, 1f));
    }

    static void Disc(Color[] px, int w, int h, int cx, int cy, int r, Color c)
    {
        int r2 = r * r;
        for (int y = cy - r; y <= cy + r; y++)
        for (int x = cx - r; x <= cx + r; x++)
        {
            int dx = x - cx, dy = y - cy;
            if (dx * dx + dy * dy <= r2)
                Pixel(px, w, h, x, y, c);
        }
    }

    static void Fill(Color[] px, Color c)
    {
        for (int i = 0; i < px.Length; i++) px[i] = c;
    }

    static void Rect(Color[] px, int w, int h, int x, int y, int rw, int rh, Color c)
    {
        for (int yy = y; yy < y + rh; yy++)
        {
            if ((uint)yy >= (uint)h) continue;
            for (int xx = x; xx < x + rw; xx++)
            {
                if ((uint)xx >= (uint)w) continue;
                px[yy * w + xx] = c;
            }
        }
    }

    static void Pixel(Color[] px, int w, int h, int x, int y, Color c)
    {
        if ((uint)x >= (uint)w || (uint)y >= (uint)h) return;
        px[y * w + x] = c;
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
