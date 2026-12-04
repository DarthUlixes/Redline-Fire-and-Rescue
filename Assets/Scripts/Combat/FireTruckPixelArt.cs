using UnityEngine;

/// <summary>
/// Procedural side-view fire truck prop (Jorge’s maroon/white pixel style).
/// Style ref: fire-truck-style.jpg — not loaded as atlas; drawn procedurally.
/// </summary>
public static class FireTruckPixelArt
{
    static readonly Color Outline = new Color(0.08f, 0.07f, 0.12f, 1f);
    static readonly Color Maroon = new Color(0.55f, 0.10f, 0.16f);
    static readonly Color MaroonHi = new Color(0.72f, 0.18f, 0.24f);
    static readonly Color MaroonSh = new Color(0.36f, 0.06f, 0.10f);
    static readonly Color White = new Color(0.94f, 0.94f, 0.96f);
    static readonly Color WhiteSh = new Color(0.78f, 0.78f, 0.82f);
    static readonly Color Glass = new Color(0.55f, 0.78f, 0.92f, 0.92f);
    static readonly Color GlassHi = new Color(0.85f, 0.94f, 1f, 0.95f);
    static readonly Color Silver = new Color(0.72f, 0.74f, 0.78f);
    static readonly Color SilverHi = new Color(0.88f, 0.90f, 0.93f);
    static readonly Color SilverSh = new Color(0.48f, 0.50f, 0.54f);
    static readonly Color Tire = new Color(0.12f, 0.12f, 0.14f);
    static readonly Color Rim = new Color(0.55f, 0.56f, 0.60f);
    static readonly Color Hub = new Color(0.85f, 0.14f, 0.12f);
    static readonly Color LightOrange = new Color(1f, 0.55f, 0.12f);
    static readonly Color LightRed = new Color(0.95f, 0.18f, 0.12f);
    static readonly Color Under = new Color(0.18f, 0.18f, 0.22f);

    const float Ppu = 40f;
    const int CW = 192;
    const int CH = 96;

    static Sprite side;
    static bool ready;

    /// <summary>Side profile, cab on the right (faces +X / toward Level1 fire).</summary>
    public static Sprite Side
    {
        get
        {
            Ensure();
            return side;
        }
    }

    /// <summary>World size at scale 1 (192×96 @ 40ppu).</summary>
    public static Vector2 WorldSize => new Vector2(CW / Ppu, CH / Ppu);

    /// <summary>Nudge a bottom-pivoted truck so tire contact sits on <paramref name="groundTopY"/>.</summary>
    public static void SeatOnGround(Transform truck, float groundTopY)
    {
        if (truck == null) return;
        var sr = truck.GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;
        float bottom = sr.bounds.min.y;
        var p = truck.position;
        truck.position = new Vector3(p.x, p.y + (groundTopY - bottom), p.z);
    }

    static void Ensure()
    {
        if (ready) return;
        ready = true;
        side = BuildSide();
    }

    static Sprite BuildSide()
    {
        int w = CW, h = CH;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        // Chassis / undercarriage
        Rect(px, w, h, 18, 14, 150, 8, Under);
        Rect(px, w, h, 70, 10, 28, 8, SilverSh); // tank between wheels

        // Main body (maroon) — rear left, cab right
        Chunk(px, w, h, 16, 20, 110, 36, Maroon, MaroonSh);
        Rect(px, w, h, 18, 48, 106, 4, MaroonHi); // top highlight
        // White side stripe
        Rect(px, w, h, 18, 34, 106, 4, White);
        Rect(px, w, h, 18, 33, 106, 1, WhiteSh);

        // Compartment shutters (silver roll-ups)
        DrawShutter(px, w, h, 28, 22, 40, 28);
        DrawShutter(px, w, h, 74, 22, 32, 24);

        // Cab: white upper + maroon lower
        Chunk(px, w, h, 122, 20, 52, 22, Maroon, MaroonSh);
        Chunk(px, w, h, 122, 40, 52, 28, White, WhiteSh);
        // Windshield + side glass
        Chunk(px, w, h, 128, 44, 28, 18, Glass, SilverSh);
        Rect(px, w, h, 132, 52, 8, 3, GlassHi); // reflection streak
        Rect(px, w, h, 148, 50, 4, 8, GlassHi);
        Chunk(px, w, h, 158, 44, 12, 16, Glass, SilverSh);
        // Grille
        Chunk(px, w, h, 170, 24, 10, 18, SilverSh, Outline);
        for (int gy = 26; gy < 40; gy += 3)
            Rect(px, w, h, 172, gy, 6, 1, Outline);
        // Bumper
        Chunk(px, w, h, 168, 16, 18, 8, White, WhiteSh);
        Pixel(px, w, h, 172, 18, LightOrange);
        Pixel(px, w, h, 180, 18, LightOrange);

        // Roof light bar
        Chunk(px, w, h, 128, 66, 36, 8, White, WhiteSh);
        Rect(px, w, h, 130, 68, 10, 4, LightOrange);
        Rect(px, w, h, 142, 68, 8, 4, LightRed);
        Rect(px, w, h, 152, 68, 10, 4, LightOrange);

        // Ladder on roof (rear body)
        Chunk(px, w, h, 22, 56, 100, 12, Silver, SilverSh);
        Rect(px, w, h, 24, 58, 96, 2, SilverHi);
        Rect(px, w, h, 24, 64, 96, 2, SilverHi);
        for (int lx = 28; lx < 118; lx += 8)
            Rect(px, w, h, lx, 58, 2, 8, Outline);

        // Wheels — cy=0 so tire contact sits on the sprite pivot (no float gap).
        DrawWheel(px, w, h, 40, 0);
        DrawWheel(px, w, h, 148, 0);

        // Rear bumper hint
        Chunk(px, w, h, 12, 18, 8, 10, WhiteSh, Outline);

        return ToSprite(px, w, h, "PixelFireTruck_Side", Ppu, new Vector2(0.5f, 0f));
    }

    static void DrawShutter(Color[] px, int w, int h, int x, int y, int rw, int rh)
    {
        Chunk(px, w, h, x, y, rw, rh, Silver, SilverSh);
        for (int sy = y + 3; sy < y + rh - 2; sy += 3)
            Rect(px, w, h, x + 2, sy, rw - 4, 1, SilverSh);
        Rect(px, w, h, x + 2, y + rh - 5, rw - 4, 2, Outline); // handle bar
    }

    static void DrawWheel(Color[] px, int w, int h, int cx, int cy)
    {
        // Chunky tire disc
        int r = 14;
        for (int y = cy; y < cy + r * 2; y++)
        for (int x = cx; x < cx + r * 2; x++)
        {
            float dx = (x - (cx + r)) + 0.5f;
            float dy = (y - (cy + r)) + 0.5f;
            float d = dx * dx + dy * dy;
            if (d > r * r) continue;
            Color c = Tire;
            if (d < (r - 4) * (r - 4)) c = Rim;
            if (d < 9) c = Hub;
            if (d > (r - 1.5f) * (r - 1.5f)) c = Outline;
            Pixel(px, w, h, x, y, c);
        }
        // Flat contact with ground
        Rect(px, w, h, cx + 4, cy, r * 2 - 8, 2, Tire);
    }

    static void Chunk(Color[] px, int w, int h, int x, int y, int rw, int rh, Color fill, Color shade)
    {
        Rect(px, w, h, x, y, rw, rh, Outline);
        if (rw > 4 && rh > 4)
        {
            Rect(px, w, h, x + 2, y + 2, rw - 4, rh - 4, fill);
            Rect(px, w, h, x + rw - 5, y + 2, 3, rh - 4, shade);
            if (rh > 8)
                Rect(px, w, h, x + 2, y + 2, rw - 4, 2, fill);
            if (rh > 10)
                Rect(px, w, h, x + 2, y + rh - 5, rw - 4, 3, shade);
        }
        else if (rw > 2 && rh > 2)
            Rect(px, w, h, x + 1, y + 1, rw - 2, rh - 2, fill);
    }

    static void Pixel(Color[] px, int w, int h, int x, int y, Color c)
    {
        if ((uint)x >= (uint)w || (uint)y >= (uint)h) return;
        px[y * w + x] = c;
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
