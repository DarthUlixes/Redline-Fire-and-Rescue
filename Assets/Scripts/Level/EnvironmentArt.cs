using UnityEngine;

/// <summary>
/// Shared Level 1/2 environment sprites: tiled stone floor + atmospheric sky color.
/// </summary>
public static class EnvironmentArt
{
    public static readonly Color SkyTop = new Color(0.42f, 0.55f, 0.72f, 1f);
    public static readonly Color SkyHorizon = new Color(0.62f, 0.68f, 0.74f, 1f);
    public static readonly Color SkyFill = new Color(0.48f, 0.58f, 0.70f, 1f);
    public static readonly Color GroundTint = new Color(0.85f, 0.86f, 0.88f, 1f);

    static Sprite stone;
    static Sprite skyBand;

    public static Sprite StoneFloor
    {
        get
        {
            if (stone != null) return stone;
            // Prefer floor-stone-v2 (Jorge), then floor-stone.
            stone = LoadStone("Environment/floor-stone-v2") ?? LoadStone("Environment/floor-stone");
            if (stone == null)
                stone = TutorialSpriteFactory.FloorTile;
            return stone;
        }
    }

    static Sprite LoadStone(string resourcesPath)
    {
        var tex = Resources.Load<Texture2D>(resourcesPath);
        if (tex != null)
        {
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            var created = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 32f);
            created.name = "FloorStone";
            return created;
        }
        var sp = Resources.Load<Sprite>(resourcesPath);
        if (sp != null)
        {
            if (sp.texture != null)
            {
                sp.texture.filterMode = FilterMode.Point;
                sp.texture.wrapMode = TextureWrapMode.Repeat;
            }
            return sp;
        }
        return null;
    }

    /// <summary>Soft vertical sky gradient sprite (1×64) for backdrop planes.</summary>
    public static Sprite SkyBand
    {
        get
        {
            if (skyBand != null) return skyBand;
            const int w = 4, h = 64;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                Color c = Color.Lerp(SkyHorizon, SkyTop, t);
                for (int x = 0; x < w; x++)
                    px[y * w + x] = c;
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels(px);
            tex.Apply(false, false);
            skyBand = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 8f);
            skyBand.name = "SkyBand";
            return skyBand;
        }
    }
}
