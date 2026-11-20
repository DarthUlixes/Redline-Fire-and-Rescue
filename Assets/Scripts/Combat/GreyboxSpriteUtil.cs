using UnityEngine;

/// <summary>Shared 1×1 white sprite for greybox quads.</summary>
public static class GreyboxSpriteUtil
{
    static Sprite s_White;

    public static Sprite White
    {
        get
        {
            if (s_White != null)
                return s_White;

            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.name = "GreyboxWhiteTex";
            tex.SetPixel(0, 0, Color.white);
            tex.Apply(false, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            s_White = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            s_White.name = "GreyboxWhite";
            return s_White;
        }
    }
}
