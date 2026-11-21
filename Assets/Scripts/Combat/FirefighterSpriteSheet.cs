using System.IO;
using UnityEngine;

/// <summary>
/// Runtime slice of Jorge’s locked firefighter sheet (gameplay look).
/// Source: Resources/Characters/firefighter-final-sheet-blackboots (720×1280, 11×4).
/// Procedural <see cref="FirefighterPixelArt"/> is stand-in only for spray FX / fallback.
/// </summary>
public static class FirefighterSpriteSheet
{
    const string ResourcePath = "Characters/firefighter-final-sheet-blackboots";
    const string ArtFileName = "firefighter-final-sheet-blackboots.png";
    const int Cols = 4;
    const int Rows = 11;
    const int CellW = 180; // 720/4
    const int CellH = 116; // 10×116 + last 120
    const float Ppu = 48f;

    // Row indices (0-based) — Jorge grid
    const int RowHoseIdle = 0;
    const int RowHoseWalk = 1;
    const int RowHoseAimFwd = 2;
    const int RowHoseAimUp = 3;
    const int RowHoseAimDown = 4;
    const int RowExtIdle = 5;
    const int RowExtWalk = 6;
    const int RowExtAimFwd = 7;
    const int RowExtAimUp = 8;
    const int RowExtAimDown = 9;
    const int RowDefeat = 10;

    static Sprite[,] frames; // [row, col]
    static bool ready;
    static bool failed;

    public static bool Ready
    {
        get
        {
            Ensure();
            return ready;
        }
    }

    /// <summary>World capsule at visual scale 1 (standing sheet cell).</summary>
    public static Vector2 BodyColliderSize => new Vector2(1.05f, 2.35f);

    public const float RecommendedVisualScale = 1.35f;

    public static Sprite WalkFrame(int i)
    {
        Ensure();
        if (!ready) return FirefighterPixelArt.Walk(i);
        return frames[RowHoseWalk, Mathf.Clamp(i, 0, Cols - 1)];
    }

    public static Sprite ExtWalkFrame(int i)
    {
        Ensure();
        if (!ready) return FirefighterPixelArt.Walk(i);
        return frames[RowExtWalk, Mathf.Clamp(i, 0, Cols - 1)];
    }

    public static Sprite HoseIdle
    {
        get { Ensure(); return ready ? frames[RowHoseIdle, 0] : FirefighterPixelArt.HoseForward; }
    }

    public static Sprite HoseForward
    {
        get { Ensure(); return ready ? frames[RowHoseAimFwd, 0] : FirefighterPixelArt.HoseForward; }
    }

    public static Sprite HoseUp
    {
        get { Ensure(); return ready ? frames[RowHoseAimUp, 0] : FirefighterPixelArt.HoseUp; }
    }

    public static Sprite HoseDown
    {
        get { Ensure(); return ready ? frames[RowHoseAimDown, 0] : FirefighterPixelArt.HoseDown; }
    }

    public static Sprite ExtIdle
    {
        get { Ensure(); return ready ? frames[RowExtIdle, 0] : FirefighterPixelArt.ExtForward; }
    }

    public static Sprite ExtForward
    {
        get { Ensure(); return ready ? frames[RowExtAimFwd, 0] : FirefighterPixelArt.ExtForward; }
    }

    public static Sprite ExtUp
    {
        get { Ensure(); return ready ? frames[RowExtAimUp, 0] : FirefighterPixelArt.ExtUp; }
    }

    public static Sprite ExtDown
    {
        get { Ensure(); return ready ? frames[RowExtAimDown, 0] : FirefighterPixelArt.ExtDown; }
    }

    public static Sprite Collapse
    {
        get { Ensure(); return ready ? frames[RowDefeat, 0] : FirefighterPixelArt.Collapse; }
    }

    static void Ensure()
    {
        if (ready || failed) return;

        Texture2D sheet = LoadSheetTexture();
        if (sheet == null)
        {
            failed = true;
            Debug.LogWarning("FirefighterSpriteSheet: could not load " + ResourcePath);
            return;
        }

        // Knock out light page background so cells are transparent sprites.
        Color[] pixels = sheet.GetPixels();
        for (int i = 0; i < pixels.Length; i++)
        {
            Color c = pixels[i];
            if (IsPageBackground(c))
                pixels[i] = new Color(c.r, c.g, c.b, 0f);
        }
        sheet.SetPixels(pixels);
        sheet.Apply(false, false);
        sheet.filterMode = FilterMode.Point;
        sheet.wrapMode = TextureWrapMode.Clamp;

        frames = new Sprite[Rows, Cols];
        for (int row = 0; row < Rows; row++)
        {
            int y = row * CellH;
            int h = row == Rows - 1 ? sheet.height - y : CellH;
            if (h <= 0) h = CellH;
            for (int col = 0; col < Cols; col++)
            {
                int x = col * CellW;
                // Unity Sprite rect origin is bottom-left of texture.
                float rectY = sheet.height - y - h;
                var rect = new Rect(x, rectY, CellW, h);
                // Feet near bottom of cell; slight X bias toward body (right half of cell).
                var pivot = new Vector2(0.58f, 0.04f);
                frames[row, col] = Sprite.Create(sheet, rect, pivot, Ppu);
                frames[row, col].name = $"FF_r{row}_c{col}";
            }
        }

        ready = true;
    }

    static bool IsPageBackground(Color c)
    {
        // Sheet sits on light gray/white page (opaque).
        if (c.a < 0.05f) return true;
        float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
        float min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
        return max > 0.86f && (max - min) < 0.08f;
    }

    static Texture2D LoadSheetTexture()
    {
        // Prefer raw PNG bytes so we always get a readable copy (Play Mode / builds).
        byte[] bytes = null;

        // Prefer filesystem PNG (readable). Fallback: Resources Texture2D blit.
        var texRes = Resources.Load<Texture2D>(ResourcePath);
        string artPath = Path.Combine(Application.dataPath, "Art", "Characters", ArtFileName);
        string resPath = Path.Combine(Application.dataPath, "Resources", "Characters", ArtFileName);

        if (File.Exists(artPath))
            bytes = File.ReadAllBytes(artPath);
        else if (File.Exists(resPath))
            bytes = File.ReadAllBytes(resPath);

        if (bytes != null && bytes.Length > 0)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (tex.LoadImage(bytes, false))
            {
                tex.name = "FirefighterFinalSheet";
                return tex;
            }
        }

        if (texRes != null)
        {
            // Blit to readable Texture2D
            var copy = new Texture2D(texRes.width, texRes.height, TextureFormat.RGBA32, false);
            try
            {
                var rt = RenderTexture.GetTemporary(texRes.width, texRes.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(texRes, rt);
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                copy.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                copy.Apply(false, false);
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                copy.name = "FirefighterFinalSheet";
                return copy;
            }
            catch
            {
                Object.Destroy(copy);
            }
        }

        return null;
    }
}
