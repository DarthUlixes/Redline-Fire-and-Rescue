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
    static readonly Color Asphalt = new Color(0.28f, 0.30f, 0.34f, 1f);
    static readonly Color AsphaltHi = new Color(0.40f, 0.42f, 0.46f, 1f);
    static readonly Color LaneDash = new Color(0.92f, 0.90f, 0.78f, 1f);
    static readonly Color Tree = new Color(0.28f, 0.52f, 0.28f, 1f);
    static readonly Color TreeHi = new Color(0.40f, 0.66f, 0.36f, 1f);
    static readonly Color TreeSh = new Color(0.16f, 0.34f, 0.18f, 1f);
    static readonly Color Trunk = new Color(0.36f, 0.24f, 0.14f, 1f);
    static readonly Color Grass = new Color(0.34f, 0.62f, 0.28f, 1f);
    static readonly Color GrassHi = new Color(0.46f, 0.74f, 0.34f, 1f);
    static readonly Color GrassSh = new Color(0.22f, 0.44f, 0.18f, 1f);
    static readonly Color ConeOrange = new Color(0.95f, 0.42f, 0.12f, 1f);
    static readonly Color ConeWhite = new Color(0.94f, 0.94f, 0.92f, 1f);
    static readonly Color LadderWood = new Color(0.55f, 0.38f, 0.20f, 1f);
    static readonly Color Cloud = new Color(0.96f, 0.97f, 0.99f, 0.92f);

    /// <summary>Cheerful clear-blue menu sky (not the dull level grey-blue).</summary>
    public static readonly Color MenuSkyTop = new Color(0.45f, 0.72f, 0.95f, 1f);
    public static readonly Color MenuSkyHorizon = new Color(0.72f, 0.86f, 0.98f, 1f);
    public static readonly Color MenuSkyFill = new Color(0.55f, 0.78f, 0.96f, 1f);

    const float Ppu = 32f;

    static Sprite station, trees, bush, pavement, grass, grassUnder, cone, ladder, cloud, lightOrb, menuSkyBand;
    static Sprite clockHourHand, clockMinuteHand, clockHub;
    static Sprite trafficCarBody, trafficWheel;
    static Sprite[] mexicoFlagFrames;
    static bool ready;

    public static Sprite Station { get { Ensure(); return station; } }
    public static Sprite Trees { get { Ensure(); return trees; } }
    /// <summary>Single round bush blob (keep uniform XY scale so it stays circular).</summary>
    public static Sprite Bush { get { Ensure(); return bush; } }
    public static Sprite Pavement { get { Ensure(); return pavement; } }
    public static Sprite GrassStrip { get { Ensure(); return grass; } }
    /// <summary>Césped under the road (pivot top) to fill bottom of Game view.</summary>
    public static Sprite GrassUnderRoad { get { Ensure(); return grassUnder; } }
    public static Sprite ClockHourHand { get { Ensure(); return clockHourHand; } }
    public static Sprite ClockMinuteHand { get { Ensure(); return clockMinuteHand; } }
    public static Sprite ClockHub { get { Ensure(); return clockHub; } }

    /// <summary>Clock face center in station sprite local units (pivot = bottom-center).</summary>
    public static Vector2 StationClockCenterLocal => new Vector2((179f - 110f) / 32f, 103f / 32f);
    public static Sprite Cone { get { Ensure(); return cone; } }
    public static Sprite Ladder { get { Ensure(); return ladder; } }
    public static Sprite SoftCloud { get { Ensure(); return cloud; } }
    public static Sprite LightOrb { get { Ensure(); return lightOrb; } }
    public static Sprite MenuSkyBand { get { Ensure(); return menuSkyBand; } }
    /// <summary>Tintable civilian car body (no wheels — wheels are separate for spin).</summary>
    public static Sprite TrafficCarBody { get { Ensure(); return trafficCarBody; } }
    public static Sprite TrafficWheel { get { Ensure(); return trafficWheel; } }

    public static Sprite MexicoFlagFrame(int i)
    {
        Ensure();
        return mexicoFlagFrames[Mathf.Clamp(i, 0, mexicoFlagFrames.Length - 1)];
    }

    public static int MexicoFlagFrameCount { get { Ensure(); return mexicoFlagFrames.Length; } }

    static void Ensure()
    {
        if (ready) return;
        ready = true;
        station = BuildStation();
        trees = BuildTrees();
        bush = BuildBush();
        pavement = BuildPavement();
        grass = BuildGrass();
        grassUnder = BuildGrassUnderRoad();
        cone = BuildCone();
        ladder = BuildLadder();
        cloud = BuildCloud();
        lightOrb = BuildLightOrb();
        menuSkyBand = BuildMenuSkyBand();
        mexicoFlagFrames = BuildMexicoFlagFrames();
        clockHourHand = BuildClockHand(3, 11, "MenuClockHour");
        clockMinuteHand = BuildClockHand(2, 14, "MenuClockMinute");
        clockHub = BuildClockHub();
        trafficCarBody = BuildTrafficCarBody();
        trafficWheel = BuildTrafficWheel();
    }

    static Sprite BuildMenuSkyBand()
    {
        const int w = 4, h = 64;
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float t = y / (float)(h - 1);
            Color c = Color.Lerp(MenuSkyHorizon, MenuSkyTop, t);
            for (int x = 0; x < w; x++)
                px[y * w + x] = c;
        }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels(px);
        tex.Apply(false, false);
        var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 8f);
        sp.name = "MenuSkyBand";
        return sp;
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
        // Cupola + thin flagpole only (no baked white flag — Mexico flag is a separate sprite)
        Rect(px, w, h, 168, 128, 22, 8, Roof);
        Rect(px, w, h, 178, 128, 2, 14, new Color(0.55f, 0.55f, 0.58f, 1f));
        Rect(px, w, h, 177, 141, 4, 2, new Color(0.45f, 0.45f, 0.48f, 1f));

        // Garage bay (quiet / clean — no fire inside)
        Rect(px, w, h, 48, 18, 72, 62, Bay);
        for (int i = 0; i < 10; i++)
            Rect(px, w, h, 48 + i, 78 + i / 2, 72 - i * 2, 1, Bay);
        Rect(px, w, h, 46, 18, 76, 3, Outline);
        // Soft interior wall hint
        Rect(px, w, h, 52, 22, 64, 4, new Color(0.16f, 0.17f, 0.20f, 1f));
        Rect(px, w, h, 54, 40, 8, 18, new Color(0.14f, 0.15f, 0.18f, 1f));

        // Windows row
        for (int i = 0; i < 3; i++)
        {
            int wx = 36 + i * 36;
            Rect(px, w, h, wx, 88, 18, 14, Outline);
            Rect(px, w, h, wx + 2, 90, 14, 10, Glass);
            Rect(px, w, h, wx + 3, 96, 4, 2, White);
        }

        // Tower clock face only (hands are live overlays)
        Rect(px, w, h, 164, 88, 30, 30, Outline);
        Rect(px, w, h, 166, 90, 26, 26, White);
        // 12 / 3 / 6 / 9 tick marks
        Rect(px, w, h, 178, 91, 2, 3, Outline);
        Rect(px, w, h, 178, 112, 2, 3, Outline);
        Rect(px, w, h, 168, 102, 3, 2, Outline);
        Rect(px, w, h, 187, 102, 3, 2, Outline);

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
        // Kept for compatibility; menu uses round Bush blobs instead.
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

    /// <summary>One circular bush blob (square canvas + stacked discs → stays round under uniform scale).</summary>
    static Sprite BuildBush()
    {
        const int w = 64, h = 64;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        int cx = 32, cy = 28;
        Disc(px, w, h, cx, cy, 26, TreeSh);
        Disc(px, w, h, cx - 2, cy + 2, 22, Tree);
        Disc(px, w, h, cx + 8, cy + 4, 16, Tree);
        Disc(px, w, h, cx - 10, cy + 6, 14, Tree);
        Disc(px, w, h, cx - 4, cy + 10, 12, TreeHi);
        Disc(px, w, h, cx + 6, cy + 12, 9, TreeHi);
        // Soft ground shadow so it reads as a mound, still round.
        Disc(px, w, h, cx, 10, 10, new Color(TreeSh.r, TreeSh.g, TreeSh.b, 0.55f));
        return ToSprite(px, w, h, "MenuBush", Ppu, new Vector2(0.5f, 0f));
    }

    static Sprite BuildPavement()
    {
        // Wide strip so Game view edge-to-edge road is possible at common aspects.
        const int w = 640, h = 48;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        Rect(px, w, h, 0, 0, w, h, Asphalt);
        for (int x = 0; x < w; x += 28)
            Rect(px, w, h, x, 20, 18, 3, LaneDash);
        Rect(px, w, h, 0, h - 5, w, 5, new Color(0.18f, 0.19f, 0.22f, 1f));
        // curb
        Rect(px, w, h, 0, 34, w, 3, new Color(0.55f, 0.56f, 0.58f, 1f));
        Rect(px, w, h, 0, 0, w, 2, AsphaltHi);
        return ToSprite(px, w, h, "MenuPavement", Ppu, new Vector2(0.5f, 1f));
    }

    static Sprite BuildGrass()
    {
        // Full-width césped strip between bushes and road.
        const int w = 640, h = 28;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        Rect(px, w, h, 0, 0, w, h, Grass);
        Rect(px, w, h, 0, h - 6, w, 6, GrassSh);
        Rect(px, w, h, 0, 0, w, 4, GrassHi);
        // Blade ticks
        for (int x = 2; x < w; x += 5)
        {
            int bh = 3 + (x * 7) % 5;
            Rect(px, w, h, x, h - bh - 2, 1, bh, ((x / 5) & 1) == 0 ? GrassHi : TreeHi);
        }
        for (int x = 4; x < w; x += 9)
            Rect(px, w, h, x, 6 + (x % 3), 2, 1, GrassSh);
        return ToSprite(px, w, h, "MenuGrass", Ppu, new Vector2(0.5f, 0f));
    }

    static Sprite BuildGrassUnderRoad()
    {
        // Tall strip hanging below asphalt (pivot = top edge).
        const int w = 640, h = 64;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        Rect(px, w, h, 0, 0, w, h, Grass);
        Rect(px, w, h, 0, h - 10, w, 10, GrassSh);
        Rect(px, w, h, 0, 0, w, 5, GrassHi);
        for (int x = 1; x < w; x += 4)
        {
            int bh = 4 + (x * 11) % 7;
            Rect(px, w, h, x, h - bh - 1, 1, bh, ((x / 4) & 1) == 0 ? GrassHi : TreeHi);
        }
        for (int x = 3; x < w; x += 7)
            Rect(px, w, h, x, 10 + (x % 5), 2, 1, GrassSh);
        return ToSprite(px, w, h, "MenuGrassUnder", Ppu, new Vector2(0.5f, 1f));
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

    static Sprite BuildClockHand(int thickness, int length, string name)
    {
        int w = Mathf.Max(3, thickness + 2);
        int h = length + 2;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        int x0 = (w - thickness) / 2;
        Rect(px, w, h, x0, 1, thickness, length, Outline);
        if (thickness >= 3)
            Rect(px, w, h, x0 + 1, 2, thickness - 2, Mathf.Max(1, length - 2), new Color(0.18f, 0.18f, 0.2f, 1f));
        // Pivot at bottom-center so rotation 0 points up from clock center.
        return ToSprite(px, w, h, name, Ppu, new Vector2(0.5f, 0f));
    }

    static Sprite BuildClockHub()
    {
        const int w = 5, h = 5;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        Disc(px, w, h, 2, 2, 2, Outline);
        Pixel(px, w, h, 2, 2, White);
        return ToSprite(px, w, h, "MenuClockHub", Ppu, new Vector2(0.5f, 0.5f));
    }

    static Sprite BuildTrafficCarBody()
    {
        // Neutral light body so SpriteRenderer.color tint yields distinct car colors.
        const int w = 48, h = 22;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        var body = new Color(0.92f, 0.92f, 0.94f, 1f);
        var bodySh = new Color(0.72f, 0.72f, 0.76f, 1f);
        var glass = new Color(0.45f, 0.62f, 0.78f, 0.95f);
        // Chassis
        Rect(px, w, h, 4, 4, 40, 10, Outline);
        Rect(px, w, h, 5, 5, 38, 8, body);
        Rect(px, w, h, 5, 5, 38, 2, bodySh);
        // Cabin
        Rect(px, w, h, 16, 12, 18, 8, Outline);
        Rect(px, w, h, 17, 13, 16, 6, body);
        Rect(px, w, h, 18, 14, 6, 4, glass);
        Rect(px, w, h, 26, 14, 6, 4, glass);
        Rect(px, w, h, 19, 15, 2, 1, White);
        // Bumper / lights
        Rect(px, w, h, 42, 7, 3, 3, new Color(1f, 0.85f, 0.35f, 1f));
        Rect(px, w, h, 3, 7, 2, 3, new Color(0.85f, 0.2f, 0.15f, 1f));
        // Wheel wells (transparent gaps for spinning wheels)
        Disc(px, w, h, 12, 4, 5, Color.clear);
        Disc(px, w, h, 36, 4, 5, Color.clear);
        return ToSprite(px, w, h, "MenuTrafficCar", Ppu, new Vector2(0.5f, 0f));
    }

    static Sprite BuildTrafficWheel()
    {
        const int w = 10, h = 10;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        Disc(px, w, h, 5, 5, 4, Outline);
        Disc(px, w, h, 5, 5, 3, new Color(0.14f, 0.14f, 0.16f, 1f));
        Disc(px, w, h, 5, 5, 1, new Color(0.7f, 0.72f, 0.76f, 1f));
        // Spoke so spin is visible
        Rect(px, w, h, 4, 2, 2, 6, new Color(0.55f, 0.56f, 0.6f, 1f));
        Rect(px, w, h, 2, 4, 6, 2, new Color(0.55f, 0.56f, 0.6f, 1f));
        return ToSprite(px, w, h, "MenuTrafficWheel", Ppu, new Vector2(0.5f, 0.5f));
    }

    static Sprite[] BuildMexicoFlagFrames()
    {
        var src = Resources.Load<Texture2D>("UI/mexico-flag-pixel");
        if (src == null)
        {
            // Fallback tiny procedural tricolor if asset missing.
            return new[]
            {
                BuildFallbackMexico(0), BuildFallbackMexico(1),
                BuildFallbackMexico(2), BuildFallbackMexico(3)
            };
        }

        // Readable copy (imported texture may not be readable depending on platform).
        int sw = src.width, sh = src.height;
        var readable = new Texture2D(sw, sh, TextureFormat.RGBA32, false);
        try
        {
            readable.SetPixels(src.GetPixels());
        }
        catch
        {
            // Blit via RenderTexture if GetPixels fails.
            var rt = RenderTexture.GetTemporary(sw, sh, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            readable.ReadPixels(new Rect(0, 0, sw, sh), 0, 0);
            readable.Apply(false, false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
        }
        readable.filterMode = FilterMode.Point;
        readable.Apply(false, false);

        // Downscale to old menu-flag pixel footprint so it replaces (not dwarfs) the roof flag.
        const int dw = 32, dh = 20;
        var small = DownscalePoint(readable, dw, dh);

        var frames = new Sprite[4];
        for (int f = 0; f < 4; f++)
            frames[f] = WarpFlagFrame(small, dw, dh, f);
        return frames;
    }

    static Color[] DownscalePoint(Texture2D src, int dw, int dh)
    {
        var srcPx = src.GetPixels();
        int sw = src.width, sh = src.height;
        var dst = new Color[dw * dh];
        for (int y = 0; y < dh; y++)
        {
            int sy = Mathf.Clamp((y * sh) / dh, 0, sh - 1);
            for (int x = 0; x < dw; x++)
            {
                int sx = Mathf.Clamp((x * sw) / dw, 0, sw - 1);
                dst[y * dw + x] = srcPx[sy * sw + sx];
            }
        }
        return dst;
    }

    static Sprite WarpFlagFrame(Color[] srcPx, int w, int h, int frame)
    {
        var dst = new Color[w * h];
        Fill(dst, Color.clear);

        float phase = frame * 0.55f;
        for (int y = 0; y < h; y++)
        {
            // Wind wave: columns shift more toward the free (right) edge.
            for (int x = 0; x < w; x++)
            {
                float edge = x / (float)Mathf.Max(1, w - 1);
                int xOff = Mathf.RoundToInt(Mathf.Sin(phase + y * 0.22f + edge * 2.2f) * edge * 1.6f);
                int yOff = Mathf.RoundToInt(Mathf.Sin(phase * 1.3f + x * 0.15f) * edge * 0.8f);
                int sx = Mathf.Clamp(x - xOff, 0, w - 1);
                int sy = Mathf.Clamp(y - yOff, 0, h - 1);
                dst[y * w + x] = srcPx[sy * w + sx];
            }
        }

        return ToSprite(dst, w, h, "MexicoFlag_" + frame, Ppu, new Vector2(0f, 1f));
    }

    static Sprite BuildFallbackMexico(int frame)
    {
        const int w = 28, h = 16;
        var px = new Color[w * h];
        Fill(px, Color.clear);
        int wave = frame - 1;
        Rect(px, w, h, 0, 0, 2, 16, new Color(0.55f, 0.55f, 0.58f, 1f));
        for (int y = 2; y < 14; y++)
        {
            int xOff = ((y + wave * 2) % 4 < 2) ? wave : -wave;
            Rect(px, w, h, 3 + xOff, y, 7, 1, new Color(0.05f, 0.45f, 0.22f, 1f));
            Rect(px, w, h, 10 + xOff, y, 7, 1, White);
            Rect(px, w, h, 17 + xOff, y, 7, 1, new Color(0.78f, 0.12f, 0.16f, 1f));
        }
        Rect(px, w, h, 12, 7, 3, 3, new Color(0.45f, 0.28f, 0.12f, 1f));
        return ToSprite(px, w, h, "MexicoFlagFallback_" + frame, Ppu, new Vector2(0f, 1f));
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
