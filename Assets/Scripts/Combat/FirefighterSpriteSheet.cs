using UnityEngine;
using System.IO;

/// <summary>
/// Loads Jorge's firefighter pixel sheet and slices frames at runtime.
/// Sheet 1376×768 — rows: walk(5), hose aim+collapse(5), extinguisher(3), FX(6).
/// Incomplete for every action; callers fall back to procedural sprites when a frame is null.
/// </summary>
public static class FirefighterSpriteSheet
{
    const string ResourceName = "firefighter-sprite-sheet";
    const string ArtRelative = "Art/Tutorial/Sprites/firefighter-sprite-sheet.jpg";

    static bool loaded;
    static Texture2D atlas;
    static Sprite[] walk;          // 5
    static Sprite[] hoseAim;       // 0 forward, 1 up, 2 up steep, 3 down
    static Sprite collapse;
    static Sprite[] extinguisher;  // 0 forward, 1 up, 2 down
    static Sprite fxSplash;
    static Sprite fxStream;
    static Sprite fxFog;
    static Sprite fxSmokeSmall;
    static Sprite fxSmokeLarge;
    static Sprite fxSmokeGround;

    public static bool Ready { get { EnsureLoaded(); return loaded && atlas != null; } }

    public static Sprite WalkFrame(int i)
    {
        EnsureLoaded();
        if (walk == null || walk.Length == 0) return null;
        return walk[Mathf.Clamp(i, 0, walk.Length - 1)];
    }

    public static Sprite HoseForward => Frame(hoseAim, 0);
    public static Sprite HoseUp => Frame(hoseAim, 1) ?? Frame(hoseAim, 2);
    public static Sprite HoseDown => Frame(hoseAim, 3);
    public static Sprite Collapse => collapse;
    public static Sprite ExtForward => Frame(extinguisher, 0);
    public static Sprite ExtUp => Frame(extinguisher, 1);
    public static Sprite ExtDown => Frame(extinguisher, 2);
    public static Sprite WaterStream => fxStream ?? fxSplash;
    public static Sprite WaterFog => fxFog ?? fxSplash;
    public static Sprite SmokePuff => fxSmokeSmall ?? fxSmokeLarge;

    static Sprite Frame(Sprite[] arr, int i)
    {
        EnsureLoaded();
        if (arr == null || i < 0 || i >= arr.Length) return null;
        return arr[i];
    }

    static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;

        atlas = Resources.Load<Texture2D>(ResourceName);
        if (atlas == null)
            atlas = LoadFromStreamingOrArtPath();

        if (atlas == null)
        {
            Debug.LogWarning("[Redline] Firefighter sprite sheet not found — using procedural placeholders.");
            return;
        }

        atlas.filterMode = FilterMode.Point;
        atlas.wrapMode = TextureWrapMode.Clamp;

        int w = atlas.width;
        int h = atlas.height;
        int rowH = h / 4;

        walk = SliceRow(atlas, 0, rowH, 5, w, h);
        var hoseRow = SliceRow(atlas, 1, rowH, 5, w, h);
        hoseAim = new[] { hoseRow[0], hoseRow[1], hoseRow[2], hoseRow[3] };
        collapse = hoseRow.Length > 4 ? hoseRow[4] : null;
        extinguisher = SliceRow(atlas, 2, rowH, 3, w, h);
        var fx = SliceRow(atlas, 3, rowH, 6, w, h);
        if (fx != null && fx.Length >= 6)
        {
            fxSplash = fx[0];
            fxStream = fx[1];
            fxFog = fx[2];
            fxSmokeSmall = fx[3];
            fxSmokeLarge = fx[4];
            fxSmokeGround = fx[5];
        }
    }

    static Texture2D LoadFromStreamingOrArtPath()
    {
        // Prefer bytes so we do not depend on Unity TextureImporter (no Editor reimport spam).
        string[] candidates =
        {
            Path.Combine(Application.dataPath, ArtRelative),
            Path.Combine(Application.dataPath, "Resources", ResourceName + ".jpg"),
        };

        for (int i = 0; i < candidates.Length; i++)
        {
            if (!File.Exists(candidates[i])) continue;
            byte[] bytes = File.ReadAllBytes(candidates[i]);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (tex.LoadImage(bytes))
            {
                tex.name = ResourceName;
                tex.filterMode = FilterMode.Point;
                return tex;
            }
        }

        return null;
    }

    static Sprite[] SliceRow(Texture2D tex, int rowIndex, int rowH, int frames, int texW, int texH)
    {
        var result = new Sprite[frames];
        float cellW = texW / (float)frames;
        int y = texH - (rowIndex + 1) * rowH; // Unity textures: y=0 at bottom
        for (int i = 0; i < frames; i++)
        {
            int x = Mathf.RoundToInt(i * cellW);
            int cw = Mathf.RoundToInt(cellW);
            if (x + cw > texW) cw = texW - x;
            var rect = new Rect(x, y, cw, rowH);
            // Pivot near feet for character rows; center for FX row.
            Vector2 pivot = rowIndex < 3 ? new Vector2(0.5f, 0.08f) : new Vector2(0.15f, 0.5f);
            result[i] = Sprite.Create(tex, rect, pivot, 64f);
            result[i].name = $"FF_r{rowIndex}_f{i}";
        }
        return result;
    }
}
