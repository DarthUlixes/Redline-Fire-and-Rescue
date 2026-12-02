using UnityEngine;

/// <summary>
/// Original procedural pixel title logo inspired by the concept layout
/// (REDLINE: + FIRE AND RESCUE with flame accents) — not the concept image asset.
/// </summary>
public static class RedlineMenuTitleArt
{
    static readonly Color Outline = new Color(0.05f, 0.05f, 0.07f, 1f);
    static readonly Color RedTop = new Color(0.95f, 0.22f, 0.14f, 1f);
    static readonly Color RedBot = new Color(0.62f, 0.08f, 0.10f, 1f);
    static readonly Color SilverTop = new Color(0.92f, 0.93f, 0.96f, 1f);
    static readonly Color SilverBot = new Color(0.62f, 0.64f, 0.70f, 1f);
    static readonly Color FlameOuter = new Color(1f, 0.42f, 0.10f, 1f);
    static readonly Color FlameInner = new Color(1f, 0.88f, 0.28f, 1f);

    static Texture2D logoTex;
    static bool ready;

    public static Texture2D Logo
    {
        get
        {
            Ensure();
            return logoTex;
        }
    }

    static void Ensure()
    {
        if (ready) return;
        ready = true;
        logoTex = BuildLogo();
    }

    static Texture2D BuildLogo()
    {
        const int scale = 3;
        const int pad = 4;
        // Layout in glyph cells (before scale).
        string line1 = "REDLINE:";
        string line2 = "FIRE AND RESCUE";
        int cellW = 6, cellH = 8;
        int gap = 1;
        int w1 = line1.Length * (cellW + gap) - gap;
        int w2 = line2.Length * (cellW + gap) - gap;
        int contentW = Mathf.Max(w1, w2);
        int flameH = 5;
        int contentH = cellH + 2 + flameH + cellH;
        int tw = (contentW + pad * 2) * scale;
        int th = (contentH + pad * 2) * scale;
        var px = new Color[tw * th];
        for (int i = 0; i < px.Length; i++) px[i] = Color.clear;

        int x1 = pad + (contentW - w1) / 2;
        int y1 = pad + flameH + cellH + 2;
        DrawString(px, tw, th, line1, x1, y1, cellW, cellH, gap, scale, true);

        int x2 = pad + (contentW - w2) / 2;
        int y2 = pad;
        DrawString(px, tw, th, line2, x2, y2, cellW, cellH, gap, scale, false);

        // Flames on F I R E (first 4 letters of line2)
        for (int i = 0; i < 4; i++)
        {
            int fx = x2 + i * (cellW + gap) + cellW / 2 - 1;
            int fy = y2 + cellH + 1;
            DrawFlame(px, tw, th, fx, fy, scale);
        }

        var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false);
        tex.name = "RedlineMenuTitleLogo";
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels(px);
        tex.Apply(false, false);
        return tex;
    }

    static void DrawString(Color[] px, int tw, int th, string s, int x, int y, int cellW, int cellH, int gap, int scale, bool red)
    {
        for (int i = 0; i < s.Length; i++)
        {
            int gx = x + i * (cellW + gap);
            DrawGlyph(px, tw, th, s[i], gx, y, scale, red);
        }
    }

    static void DrawGlyph(Color[] px, int tw, int th, char c, int ox, int oy, int scale, bool red)
    {
        string[] g = Glyph(c);
        if (g == null) return;
        // Outline pass
        for (int gy = 0; gy < g.Length; gy++)
        {
            string row = g[gy];
            for (int gx = 0; gx < row.Length; gx++)
            {
                if (row[gx] != '#') continue;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    FillCell(px, tw, th, ox + gx + dx, oy + (g.Length - 1 - gy) + dy, scale, Outline);
            }
        }
        // Fill pass
        for (int gy = 0; gy < g.Length; gy++)
        {
            string row = g[gy];
            float v = gy / (float)Mathf.Max(1, g.Length - 1);
            Color fill = red ? Color.Lerp(RedTop, RedBot, v) : Color.Lerp(SilverTop, SilverBot, v);
            for (int gx = 0; gx < row.Length; gx++)
            {
                if (row[gx] != '#') continue;
                FillCell(px, tw, th, ox + gx, oy + (g.Length - 1 - gy), scale, fill);
            }
        }
    }

    static void DrawFlame(Color[] px, int tw, int th, int ox, int oy, int scale)
    {
        // Tiny pixel flame (3x5)
        string[] f =
        {
            ".#.",
            "###",
            "#.#",
            ".#.",
            ".#."
        };
        for (int gy = 0; gy < f.Length; gy++)
        {
            string row = f[gy];
            for (int gx = 0; gx < row.Length; gx++)
            {
                if (row[gx] != '#') continue;
                Color c = (gx == 1 && gy >= 1 && gy <= 2) ? FlameInner : FlameOuter;
                FillCell(px, tw, th, ox + gx, oy + (f.Length - 1 - gy), scale, c);
            }
        }
    }

    static void FillCell(Color[] px, int tw, int th, int cx, int cy, int scale, Color c)
    {
        for (int sy = 0; sy < scale; sy++)
        for (int sx = 0; sx < scale; sx++)
        {
            int x = cx * scale + sx;
            int y = cy * scale + sy;
            if ((uint)x >= (uint)tw || (uint)y >= (uint)th) continue;
            px[y * tw + x] = c;
        }
    }

    // 5×7-ish block glyphs (# = solid). Space and colon included.
    static string[] Glyph(char c)
    {
        switch (char.ToUpperInvariant(c))
        {
            case 'A': return new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" };
            case 'C': return new[] { ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###." };
            case 'D': return new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." };
            case 'E': return new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" };
            case 'F': return new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." };
            case 'I': return new[] { ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###." };
            case 'L': return new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" };
            case 'N': return new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" };
            case 'R': return new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" };
            case 'S': return new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." };
            case 'U': return new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." };
            case ':': return new[] { ".....", "..#..", "..#..", ".....", "..#..", "..#..", "....." };
            case '&': return new[] { ".##..", "#..#.", ".##..", ".#.#.", "#..##", "#..#.", ".##.#" };
            case ' ': return new[] { ".....", ".....", ".....", ".....", ".....", ".....", "....." };
            default: return null;
        }
    }
}
