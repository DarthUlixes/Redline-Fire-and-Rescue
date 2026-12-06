using UnityEngine;

/// <summary>
/// Procedural side-view Virgilio's Diner (RFR-57 end boss).
/// Art guide: media/concepts/virgilios-diner-ref.jpg + virgilios-diner-burning-concept.
/// Chrome railcar body, red neon "VIRGILIO'S DINER", striped awning, warm windows,
/// bushes, roof HVAC — with burning window/roof fire baked into the burning sprite.
/// </summary>
public static class VirgilioDinerPixelArt
{
    static readonly Color Outline = new Color(0.08f, 0.07f, 0.12f, 1f);
    static readonly Color Chrome = new Color(0.78f, 0.80f, 0.84f, 1f);
    static readonly Color ChromeHi = new Color(0.92f, 0.93f, 0.96f, 1f);
    static readonly Color ChromeSh = new Color(0.52f, 0.54f, 0.58f, 1f);
    static readonly Color NeonRed = new Color(1f, 0.18f, 0.22f, 1f);
    static readonly Color NeonGlow = new Color(1f, 0.35f, 0.40f, 0.85f);
    static readonly Color AwningRed = new Color(0.82f, 0.12f, 0.14f, 1f);
    static readonly Color AwningWhite = new Color(0.96f, 0.95f, 0.93f, 1f);
    static readonly Color WindowWarm = new Color(1f, 0.78f, 0.32f, 1f);
    static readonly Color WindowHot = new Color(1f, 0.55f, 0.12f, 1f);
    static readonly Color FlameCore = new Color(1f, 0.92f, 0.45f, 1f);
    static readonly Color FlameMid = new Color(1f, 0.45f, 0.08f, 1f);
    static readonly Color FlameEdge = new Color(0.85f, 0.18f, 0.05f, 0.95f);
    static readonly Color Smoke = new Color(0.22f, 0.22f, 0.26f, 0.72f);
    static readonly Color Bush = new Color(0.16f, 0.38f, 0.20f, 1f);
    static readonly Color BushDark = new Color(0.10f, 0.24f, 0.14f, 1f);
    static readonly Color Char = new Color(0.12f, 0.10f, 0.10f, 0.9f);
    static readonly Color Lamp = new Color(1f, 0.85f, 0.45f, 1f);
    static readonly Color Sidewalk = new Color(0.35f, 0.34f, 0.36f, 1f);

    const float Ppu = 32f;
    const int CW = 220;
    const int CH = 140;

    static Sprite burning;
    static Sprite intact;
    static bool ready;

    /// <summary>Burning diner for the Balada end boss (bottom pivot).</summary>
    public static Sprite Burning
    {
        get
        {
            Ensure();
            return burning;
        }
    }

    /// <summary>Intact diner (ref look) if needed elsewhere.</summary>
    public static Sprite Intact
    {
        get
        {
            Ensure();
            return intact;
        }
    }

    public static Vector2 WorldSize => new Vector2(CW / Ppu, CH / Ppu);

    /// <summary>
    /// Boss visual: procedural burning diner (concept JPGs in Resources/Art are art guides —
    /// full-scene paintings, not cropped props, so we do not mount them as the collider sprite).
    /// </summary>
    public static Sprite ResolveBossVisual() => Burning;

    static void Ensure()
    {
        if (ready) return;
        ready = true;
        intact = Build(burning: false);
        burning = Build(burning: true);
    }

    static Sprite Build(bool burning)
    {
        int w = CW, h = CH;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        // Sidewalk slab under diner
        Rect(px, w, h, 8, 0, 204, 6, Sidewalk);
        Rect(px, w, h, 10, 4, 200, 2, ChromeSh);

        // Bushes along base
        for (int i = 0; i < 5; i++)
        {
            int bx = 18 + i * 38;
            Chunk(px, w, h, bx, 6, 22, 12, Bush, BushDark);
            if (burning && i % 2 == 0)
                BlobFlame(px, w, h, bx + 6, 10, 10, 14);
        }

        // Main chrome body (railcar)
        Chunk(px, w, h, 14, 14, 168, 52, Chrome, ChromeSh);
        Rect(px, w, h, 16, 58, 164, 4, ChromeHi);
        // Rounded ends (darker vertical bands)
        Rect(px, w, h, 14, 16, 6, 48, ChromeSh);
        Rect(px, w, h, 176, 16, 6, 48, ChromeSh);

        // Red neon horizontal strip under roof edge
        Rect(px, w, h, 18, 62, 160, 3, NeonRed);
        Rect(px, w, h, 20, 65, 156, 1, NeonGlow);

        // Right utility bump-out + HVAC
        Chunk(px, w, h, 178, 18, 32, 40, ChromeSh, Outline);
        Chunk(px, w, h, 184, 54, 22, 14, Chrome, ChromeSh);
        Rect(px, w, h, 192, 66, 6, 16, ChromeSh); // exhaust pipe
        Rect(px, w, h, 191, 80, 8, 4, Outline);

        // Awning (red/white stripes)
        for (int i = 0; i < 14; i++)
        {
            Color stripe = (i % 2 == 0) ? AwningRed : AwningWhite;
            Rect(px, w, h, 22 + i * 11, 48, 10, 10, stripe);
        }
        Rect(px, w, h, 22, 46, 154, 2, Outline);

        // Five front windows
        int[] wx = { 24, 54, 84, 114, 144 };
        for (int i = 0; i < wx.Length; i++)
        {
            int x = wx[i];
            Chunk(px, w, h, x, 22, 26, 24, Outline, Outline);
            if (burning)
            {
                Rect(px, w, h, x + 2, 24, 22, 20, WindowHot);
                BlobFlame(px, w, h, x + 4, 26, 18, 28);
                // cracked glass lines
                Rect(px, w, h, x + 8, 28, 1, 14, Char);
                Rect(px, w, h, x + 14, 30, 10, 1, Char);
            }
            else
            {
                Rect(px, w, h, x + 2, 24, 22, 20, WindowWarm);
                Rect(px, w, h, x + 4, 36, 6, 4, new Color(0.4f, 0.25f, 0.15f, 0.5f)); // booth hint
            }
            // Wall lamp between bays
            if (i < wx.Length - 1)
            {
                Rect(px, w, h, x + 28, 40, 3, 6, Lamp);
                Pixel(px, w, h, x + 29, 46, Lamp);
            }
        }

        // Charred vines (burning concept)
        if (burning)
        {
            for (int v = 0; v < 6; v++)
            {
                int vx = 30 + v * 26;
                for (int t = 0; t < 18; t++)
                    Pixel(px, w, h, vx + (t % 3) - 1, 14 + t, Char);
            }
        }

        // Roof pad under neon sign
        Chunk(px, w, h, 48, 68, 100, 10, ChromeSh, Outline);

        // Neon sign board "VIRGILIO'S" / "DINER"
        Chunk(px, w, h, 58, 76, 80, 28, new Color(0.15f, 0.08f, 0.1f, 1f), Outline);
        Rect(px, w, h, 60, 78, 76, 2, NeonRed);
        DrawNeonWord(px, w, h, 66, 90, "VIRGILIOS", NeonRed);
        DrawNeonWord(px, w, h, 72, 80, "DINER", NeonRed);
        // Siren light left of sign
        Rect(px, w, h, 50, 86, 6, 6, NeonRed);
        Pixel(px, w, h, 52, 92, Lamp);

        if (burning)
        {
            // Roof flames behind / around sign
            BlobFlame(px, w, h, 70, 95, 28, 36);
            BlobFlame(px, w, h, 110, 98, 22, 30);
            BlobFlame(px, w, h, 90, 100, 18, 24);
            // Smoke plumes
            SmokeBlob(px, w, h, 78, 118, 36, 20);
            SmokeBlob(px, w, h, 118, 122, 28, 16);
        }

        string name = burning ? "VirgilioDiner_Burning" : "VirgilioDiner_Intact";
        return ToSprite(px, w, h, name, Ppu, new Vector2(0.5f, 0f));
    }

    static void DrawNeonWord(Color[] px, int w, int h, int x, int y, string word, Color c)
    {
        // Blocky 3×5 glyph strips — readable at pixel scale.
        int cursor = x;
        for (int i = 0; i < word.Length; i++)
        {
            char ch = word[i];
            if (ch == ' ') { cursor += 4; continue; }
            DrawGlyph(px, w, h, cursor, y, ch, c);
            cursor += 7;
        }
    }

    static void DrawGlyph(Color[] px, int w, int h, int x, int y, char ch, Color c)
    {
        // Minimal 5×5 capitals used on the sign.
        bool[,] g = Glyph(ch);
        for (int gy = 0; gy < 5; gy++)
        for (int gx = 0; gx < 5; gx++)
        {
            if (!g[gy, gx]) continue;
            Pixel(px, w, h, x + gx, y + (4 - gy), c);
            // soft glow
            Pixel(px, w, h, x + gx, y + (4 - gy) + 1, NeonGlow);
        }
    }

    static bool[,] Glyph(char ch)
    {
        // row-major top→bottom; 1 = lit
        switch (ch)
        {
            case 'V': return G(
                "10001", "10001", "01010", "01010", "00100");
            case 'I': return G(
                "11111", "00100", "00100", "00100", "11111");
            case 'R': return G(
                "11110", "10001", "11110", "10100", "10010");
            case 'G': return G(
                "01110", "10001", "10111", "10001", "01110");
            case 'L': return G(
                "10000", "10000", "10000", "10000", "11111");
            case 'O': return G(
                "01110", "10001", "10001", "10001", "01110");
            case 'S': return G(
                "01111", "10000", "01110", "00001", "11110");
            case 'D': return G(
                "11110", "10001", "10001", "10001", "11110");
            case 'N': return G(
                "10001", "11001", "10101", "10011", "10001");
            case 'E': return G(
                "11111", "10000", "11110", "10000", "11111");
            default: return G(
                "11111", "10001", "10001", "10001", "11111");
        }
    }

    static bool[,] G(string r0, string r1, string r2, string r3, string r4)
    {
        var m = new bool[5, 5];
        string[] rows = { r0, r1, r2, r3, r4 };
        for (int y = 0; y < 5; y++)
        for (int x = 0; x < 5; x++)
            m[y, x] = rows[y][x] == '1';
        return m;
    }

    static void BlobFlame(Color[] px, int w, int h, int x, int y, int rw, int rh)
    {
        for (int yy = 0; yy < rh; yy++)
        for (int xx = 0; xx < rw; xx++)
        {
            float u = (xx + 0.5f) / rw;
            float v = (yy + 0.5f) / rh;
            float edge = Mathf.Abs(u - 0.5f) * 2f;
            float taper = 1f - v;
            if (edge > taper * 0.95f) continue;
            Color c = FlameEdge;
            if (edge < taper * 0.55f) c = FlameMid;
            if (edge < taper * 0.28f && v > 0.15f) c = FlameCore;
            // Flicker holes
            if (((xx * 17 + yy * 13) % 11) == 0 && v > 0.4f) continue;
            Pixel(px, w, h, x + xx, y + yy, c);
        }
    }

    static void SmokeBlob(Color[] px, int w, int h, int x, int y, int rw, int rh)
    {
        for (int yy = 0; yy < rh; yy++)
        for (int xx = 0; xx < rw; xx++)
        {
            float u = (xx + 0.5f) / rw;
            float v = (yy + 0.5f) / rh;
            float d = Mathf.Abs(u - 0.5f) * 2f + v * 0.35f;
            if (d > 1f) continue;
            var c = Smoke;
            c.a *= 1f - d;
            Pixel(px, w, h, x + xx, y + yy, c);
        }
    }

    static void Chunk(Color[] px, int w, int h, int x, int y, int rw, int rh, Color fill, Color shade)
    {
        Rect(px, w, h, x, y, rw, rh, Outline);
        if (rw > 4 && rh > 4)
        {
            Rect(px, w, h, x + 1, y + 1, rw - 2, rh - 2, fill);
            Rect(px, w, h, x + rw - 4, y + 1, 3, rh - 2, shade);
            Rect(px, w, h, x + 1, y + rh - 3, rw - 2, 2, shade);
            Rect(px, w, h, x + 1, y + rh - 4, rw - 2, 1, ChromeHi);
        }
        else if (rw > 2 && rh > 2)
            Rect(px, w, h, x + 1, y + 1, rw - 2, rh - 2, fill);
    }

    static void Pixel(Color[] px, int w, int h, int x, int y, Color c)
    {
        if ((uint)x >= (uint)w || (uint)y >= (uint)h) return;
        // Alpha blend over existing
        int i = y * w + x;
        Color dst = px[i];
        if (dst.a < 0.01f) { px[i] = c; return; }
        float a = c.a;
        px[i] = new Color(
            c.r * a + dst.r * (1f - a),
            c.g * a + dst.g * (1f - a),
            c.b * a + dst.b * (1f - a),
            Mathf.Max(dst.a, c.a));
    }

    static void Fill(Color[] px, int w, int h, Color c)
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
