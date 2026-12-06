using UnityEngine;

/// <summary>
/// Large, dense procedural pixel firefighter (inspired by Jorge's sheet — JPG never loaded).
/// Canvas ~128×144 for rich shading; world size tuned via PPU + BodyColliderSize.
/// </summary>
public static class FirefighterPixelArt
{
    static readonly Color Outline = new Color(0.06f, 0.05f, 0.05f, 1f);
    static readonly Color Olive = new Color(0.46f, 0.51f, 0.31f);
    static readonly Color OliveMid = new Color(0.37f, 0.42f, 0.24f);
    static readonly Color OliveDark = new Color(0.26f, 0.30f, 0.15f);
    static readonly Color OliveHi = new Color(0.58f, 0.63f, 0.40f);
    static readonly Color OliveDeep = new Color(0.18f, 0.20f, 0.10f);
    static readonly Color StripeY = new Color(0.96f, 0.90f, 0.32f);
    static readonly Color StripeY2 = new Color(0.85f, 0.78f, 0.22f);
    static readonly Color StripeG = new Color(0.78f, 0.80f, 0.74f);
    static readonly Color StripeG2 = new Color(0.58f, 0.60f, 0.56f);
    static readonly Color Helmet = new Color(0.88f, 0.15f, 0.10f);
    static readonly Color HelmetMid = new Color(0.72f, 0.10f, 0.08f);
    static readonly Color HelmetDark = new Color(0.45f, 0.06f, 0.05f);
    static readonly Color HelmetHi = new Color(0.98f, 0.40f, 0.30f);
    static readonly Color Crest = new Color(0.96f, 0.86f, 0.22f);
    static readonly Color CrestDark = new Color(0.75f, 0.62f, 0.12f);
    static readonly Color Mask = new Color(0.16f, 0.16f, 0.18f);
    static readonly Color MaskMid = new Color(0.28f, 0.28f, 0.30f);
    static readonly Color MaskLens = new Color(0.20f, 0.30f, 0.36f);
    static readonly Color Skin = new Color(0.72f, 0.48f, 0.34f);
    static readonly Color SkinHi = new Color(0.86f, 0.62f, 0.46f);
    static readonly Color SkinSh = new Color(0.52f, 0.32f, 0.22f);
    static readonly Color Hair = new Color(0.12f, 0.08f, 0.07f);
    static readonly Color HairHi = new Color(0.28f, 0.18f, 0.14f);
    static readonly Color LensGlint = new Color(0.55f, 0.72f, 0.78f, 0.85f);
    static readonly Color Tank = new Color(0.94f, 0.80f, 0.14f);
    static readonly Color TankMid = new Color(0.82f, 0.66f, 0.10f);
    static readonly Color TankDark = new Color(0.58f, 0.45f, 0.07f);
    static readonly Color TankHi = new Color(0.99f, 0.92f, 0.48f);
    static readonly Color Boot = new Color(0.09f, 0.08f, 0.07f);
    static readonly Color BootHi = new Color(0.24f, 0.22f, 0.20f);
    static readonly Color Glove = new Color(0.14f, 0.13f, 0.12f);
    static readonly Color GloveHi = new Color(0.28f, 0.26f, 0.24f);
    static readonly Color Hose = new Color(0.74f, 0.70f, 0.56f);
    static readonly Color HoseMid = new Color(0.60f, 0.56f, 0.44f);
    static readonly Color HoseDark = new Color(0.45f, 0.42f, 0.32f);
    static readonly Color Nozzle = new Color(0.52f, 0.56f, 0.60f);
    static readonly Color NozzleDark = new Color(0.30f, 0.33f, 0.36f);
    static readonly Color NozzleHi = new Color(0.70f, 0.74f, 0.78f);
    static readonly Color ExtRed = new Color(0.90f, 0.16f, 0.12f);
    static readonly Color ExtMid = new Color(0.72f, 0.10f, 0.08f);
    static readonly Color ExtDark = new Color(0.48f, 0.06f, 0.05f);
    static readonly Color ExtLabel = new Color(0.96f, 0.96f, 0.92f);
    static readonly Color AxeHandle = new Color(0.42f, 0.26f, 0.12f);
    static readonly Color AxeHandleHi = new Color(0.58f, 0.38f, 0.18f);
    // Axe head: red body with a white edge/stripe (not grey steel).
    static readonly Color AxeHead = new Color(0.86f, 0.14f, 0.12f);
    static readonly Color AxeHeadMid = new Color(0.72f, 0.10f, 0.09f);
    static readonly Color AxeHeadDark = new Color(0.48f, 0.06f, 0.05f);
    static readonly Color AxeHeadHi = new Color(0.98f, 0.36f, 0.28f);
    static readonly Color AxeEdge = new Color(0.98f, 0.98f, 0.96f);
    static readonly Color WaterCore = new Color(0.60f, 0.86f, 1f, 0.95f);
    static readonly Color WaterMid = new Color(0.32f, 0.62f, 0.95f, 0.88f);
    static readonly Color WaterEdge = new Color(0.88f, 0.96f, 1f, 0.5f);
    static readonly Color WaterWhite = new Color(1f, 1f, 1f, 0.7f);
    static readonly Color FogWhite = new Color(0.94f, 0.96f, 0.99f, 0.58f);
    static readonly Color FogBlue = new Color(0.62f, 0.80f, 0.95f, 0.42f);

    // Dense frames; PPU keeps on-screen size large (~2.7–3.2u tall before visualScale).
    const float Ppu = 46f;
    const int CW = 128;
    const int CH = 144;

    static Sprite[] walk;
    static Sprite[] axeWalk;
    static Sprite[] extWalk;
    static Sprite hoseFwd, hoseUp, hoseDown;
    static Sprite extFwd, extUp, extDown;
    static Sprite axeIdle, axeSwing;
    static Sprite collapse;
    static Sprite stream, fog, plume;
    static bool ready;

    // Beatriz combat look: no gas mask / open face (Balada).
    static Sprite[] walkOpen;
    static Sprite[] axeWalkOpen;
    static Sprite[] extWalkOpen;
    static Sprite hoseFwdOpen, hoseUpOpen, hoseDownOpen;
    static Sprite extFwdOpen, extUpOpen, extDownOpen;
    static Sprite axeIdleOpen, axeSwingOpen;
    static Sprite collapseOpen;
    static bool readyOpen;

    public static Sprite Walk(int i)
    {
        Ensure();
        return walk[Mathf.Clamp(i, 0, walk.Length - 1)];
    }

    public static Sprite AxeWalk(int i)
    {
        Ensure();
        return axeWalk[Mathf.Clamp(i, 0, axeWalk.Length - 1)];
    }

    /// <summary>Walk cycle while ExtA / Class B (ExtC) is equipped.</summary>
    public static Sprite ExtWalk(int i)
    {
        Ensure();
        return extWalk[Mathf.Clamp(i, 0, extWalk.Length - 1)];
    }

    public static Sprite HoseForward { get { Ensure(); return hoseFwd; } }
    public static Sprite HoseUp { get { Ensure(); return hoseUp; } }
    public static Sprite HoseDown { get { Ensure(); return hoseDown; } }
    public static Sprite ExtForward { get { Ensure(); return extFwd; } }
    public static Sprite ExtUp { get { Ensure(); return extUp; } }
    public static Sprite ExtDown { get { Ensure(); return extDown; } }
    public static Sprite AxeIdle { get { Ensure(); return axeIdle; } }
    public static Sprite AxeSwing { get { Ensure(); return axeSwing; } }
    public static Sprite Collapse { get { Ensure(); return collapse; } }

    public static Sprite WalkOpen(int i) { EnsureOpen(); return walkOpen[Mathf.Clamp(i, 0, walkOpen.Length - 1)]; }
    public static Sprite AxeWalkOpen(int i) { EnsureOpen(); return axeWalkOpen[Mathf.Clamp(i, 0, axeWalkOpen.Length - 1)]; }
    public static Sprite ExtWalkOpen(int i) { EnsureOpen(); return extWalkOpen[Mathf.Clamp(i, 0, extWalkOpen.Length - 1)]; }
    public static Sprite HoseForwardOpen { get { EnsureOpen(); return hoseFwdOpen; } }
    public static Sprite HoseUpOpen { get { EnsureOpen(); return hoseUpOpen; } }
    public static Sprite HoseDownOpen { get { EnsureOpen(); return hoseDownOpen; } }
    public static Sprite ExtForwardOpen { get { EnsureOpen(); return extFwdOpen; } }
    public static Sprite ExtUpOpen { get { EnsureOpen(); return extUpOpen; } }
    public static Sprite ExtDownOpen { get { EnsureOpen(); return extDownOpen; } }
    public static Sprite AxeIdleOpen { get { EnsureOpen(); return axeIdleOpen; } }
    public static Sprite AxeSwingOpen { get { EnsureOpen(); return axeSwingOpen; } }
    public static Sprite CollapseOpen { get { EnsureOpen(); return collapseOpen; } }
    public static Sprite WaterStream { get { Ensure(); return stream; } }
    public static Sprite WaterFog { get { Ensure(); return fog; } }
    public static Sprite ExtPlume { get { Ensure(); return plume; } }

    /// <summary>World capsule at scale 1 (128×144 @ 46 ppu ≈ 2.78×3.13).</summary>
    public static Vector2 BodyColliderSize => new Vector2(1.15f, 2.85f);

    /// <summary>Recommended Level1 visual scale for a big readable character.</summary>
    public const float RecommendedVisualScale = 1.22f;

    /// <summary>
    /// Local offset from firefighter root to hose/ext nozzle tip (accounts for visualScale).
    /// aimPitch: -1 down … +1 up. facing: sign of facing direction.
    /// </summary>
    public static Vector2 NozzleTipLocal(float facing, float aimPitch, bool hose, float visualScale = RecommendedVisualScale)
    {
        // Pixel tip relative to sprite pivot (0.48, 0.03) on 128×144 canvas — from DrawHoseNozzle / DrawExtinguisher.
        float tipPxX;
        float tipPxY;
        float t = Mathf.Clamp(aimPitch, -1f, 1f);
        if (hose)
        {
            // Forward tip ≈ (116, 59); up ≈ (116, 75); down ≈ (116, 43).
            tipPxX = 116f;
            tipPxY = Mathf.Lerp(59f, t >= 0f ? 75f : 43f, Mathf.Abs(t));
        }
        else
        {
            // Match DrawExtinguisher horn mouth: tipX = 84+28, tipY = 75 + aim*14
            // (idle baseY=4 → ty=40 → DrawExt y = 44+aim*10, horn center = y+31+dy).
            tipPxX = 112f;
            tipPxY = 75f + t * 14f;
        }

        float ox = (tipPxX / CW - 0.48f) * (CW / Ppu) * visualScale;
        float oy = (tipPxY / CH - 0.03f) * (CH / Ppu) * visualScale;
        float face = facing >= 0f ? 1f : -1f;
        return new Vector2(ox * face, oy);
    }

    static void Ensure()
    {
        if (ready) return;
        ready = true;
        walk = new Sprite[5];
        axeWalk = new Sprite[5];
        extWalk = new Sprite[5];
        for (int i = 0; i < 5; i++)
        {
            walk[i] = BuildPose(AimKind.HoseFwd, i, true, false);
            axeWalk[i] = BuildPose(AimKind.AxeIdle, i, true, false);
            extWalk[i] = BuildPose(AimKind.ExtFwd, i, true, false);
        }
        hoseFwd = BuildPose(AimKind.HoseFwd, 0, false, false);
        hoseUp = BuildPose(AimKind.HoseUp, 0, false, false);
        hoseDown = BuildPose(AimKind.HoseDown, 0, false, false);
        extFwd = BuildPose(AimKind.ExtFwd, 0, false, false);
        extUp = BuildPose(AimKind.ExtUp, 0, false, false);
        extDown = BuildPose(AimKind.ExtDown, 0, false, false);
        axeIdle = BuildPose(AimKind.AxeIdle, 0, false, false);
        axeSwing = BuildPose(AimKind.AxeSwing, 0, false, false);
        collapse = BuildCollapse();
        stream = BuildStream();
        fog = BuildFog();
        plume = BuildPlume();
    }

    static void EnsureOpen()
    {
        if (readyOpen) return;
        readyOpen = true;
        walkOpen = new Sprite[5];
        axeWalkOpen = new Sprite[5];
        extWalkOpen = new Sprite[5];
        for (int i = 0; i < 5; i++)
        {
            walkOpen[i] = BuildPose(AimKind.HoseFwd, i, true, true);
            axeWalkOpen[i] = BuildPose(AimKind.AxeIdle, i, true, true);
            extWalkOpen[i] = BuildPose(AimKind.ExtFwd, i, true, true);
        }
        hoseFwdOpen = BuildPose(AimKind.HoseFwd, 0, false, true);
        hoseUpOpen = BuildPose(AimKind.HoseUp, 0, false, true);
        hoseDownOpen = BuildPose(AimKind.HoseDown, 0, false, true);
        extFwdOpen = BuildPose(AimKind.ExtFwd, 0, false, true);
        extUpOpen = BuildPose(AimKind.ExtUp, 0, false, true);
        extDownOpen = BuildPose(AimKind.ExtDown, 0, false, true);
        axeIdleOpen = BuildPose(AimKind.AxeIdle, 0, false, true);
        axeSwingOpen = BuildPose(AimKind.AxeSwing, 0, false, true);
        collapseOpen = BuildCollapse(); // same silhouette; mask not visible in collapse
    }

    enum AimKind { HoseFwd, HoseUp, HoseDown, ExtFwd, ExtUp, ExtDown, AxeIdle, AxeSwing }

    static Sprite BuildPose(AimKind kind, int walkPhase, bool walking, bool openFace)
    {
        int w = CW, h = CH;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        // Tighter carry-walk: less horizontal splay for hose / axe / extinguisher / all held tools.
        int[] frontLeg = { 0, 3, 5, 2, -2 };
        int[] backLeg = { 0, -2, -4, 1, 3 };
        int fl = walking ? frontLeg[walkPhase % 5] : 0;
        int bl = walking ? backLeg[walkPhase % 5] : 0;
        int bob = walking && (walkPhase == 1 || walkPhase == 3) ? 2 : 0;
        int baseY = 4 + bob;
        // Pull boots inward a bit while walking so stance stays under the hips.
        int stance = walking ? 3 : 0;

        bool hose = kind <= AimKind.HoseDown;
        bool axe = kind == AimKind.AxeIdle || kind == AimKind.AxeSwing;
        bool swinging = kind == AimKind.AxeSwing;
        int aim = kind == AimKind.HoseUp || kind == AimKind.ExtUp ? 1
            : (kind == AimKind.HoseDown || kind == AimKind.ExtDown ? -1 : 0);
        if (swinging) aim = -1;

        // Legs
        DrawBoot(px, w, h, 44 + stance + bl, baseY, true);
        DrawBoot(px, w, h, 68 - stance + fl, baseY, false);
        DrawLeg(px, w, h, 48 + stance + bl, baseY + 10, OliveDark, OliveMid, true);
        DrawLeg(px, w, h, 70 - stance + fl, baseY + 10, OliveMid, Olive, false);

        int ty = baseY + 36;
        DrawCoat(px, w, h, 40, ty);
        DrawTank(px, w, h, 18, ty + 4, withMaskHose: !openFace);

        if (hose)
        {
            // Trailing supply hose
            ThickLine(px, w, h, 22, ty + 2, 48, ty - 2, 5, HoseDark, Hose);
            RectO(px, w, h, 14, ty + 16, 10, 6, HoseMid, Outline);
        }

        int hy = ty + 38;
        DrawHead(px, w, h, 52, hy, openFace);

        int armY = ty + 12 + aim * 6;
        if (swinging) armY = ty + 2;
        else if (axe) armY = ty + 14;
        DrawArm(px, w, h, 72, armY, swinging ? -1 : (axe ? 0 : aim));

        if (hose)
            DrawHoseNozzle(px, w, h, 88, armY + 2 + aim * 4, aim);
        else if (axe)
            DrawAxe(px, w, h, 86, armY + (swinging ? -2 : 4), swinging);
        else
            DrawExtinguisher(px, w, h, 84, armY - 8 + aim * 4, aim);

        string tag = openFace ? "PixelBea_" : "PixelFF_";
        return ToSprite(px, w, h, tag + kind + "_w" + walkPhase, Ppu, new Vector2(0.48f, 0.03f));
    }

    static void DrawBoot(Color[] px, int w, int h, int x, int y, bool rear)
    {
        RectO(px, w, h, x, y, 18, 10, Boot, Outline);
        Rect(px, w, h, x + 2, y + 6, 12, 2, BootHi);
        Rect(px, w, h, x + 2, y + 1, 10, 3, BootHi);
        if (!rear)
            RectO(px, w, h, x + 14, y, 8, 6, Boot, Outline); // toe
        // Sole
        Rect(px, w, h, x + 1, y, 16, 2, Outline);
    }

    static void DrawLeg(Color[] px, int w, int h, int x, int y, Color shade, Color lit, bool rear)
    {
        RectO(px, w, h, x, y, 16, 28, shade, Outline);
        Rect(px, w, h, x + 2, y + 2, 6, 24, lit);
        Rect(px, w, h, x + 10, y + 4, 4, 20, OliveDeep);
        // Knee pad hint
        RectO(px, w, h, x + 3, y + 10, 10, 6, OliveMid, Outline);
        DualStripe(px, w, h, x + 2, y + 18, 12);
        if (!rear)
            Rect(px, w, h, x + 4, y + 2, 3, 8, OliveHi);
    }

    static void DrawCoat(Color[] px, int w, int h, int x, int y)
    {
        RectO(px, w, h, x, y, 44, 40, Olive, Outline);
        // Volume shading
        Rect(px, w, h, x + 2, y + 2, 16, 34, OliveHi);
        Rect(px, w, h, x + 28, y + 4, 14, 32, OliveMid);
        Rect(px, w, h, x + 4, y + 32, 36, 6, OliveDark);
        // Pocket flaps
        RectO(px, w, h, x + 6, y + 8, 12, 8, OliveMid, Outline);
        RectO(px, w, h, x + 26, y + 8, 12, 8, OliveDark, Outline);
        DualStripe(px, w, h, x + 2, y + 14, 40);
        DualStripe(px, w, h, x + 2, y + 24, 40);
        // Collar / zipper
        RectO(px, w, h, x + 14, y + 34, 18, 6, OliveDark, Outline);
        Rect(px, w, h, x + 20, y + 4, 3, 30, OliveDeep);
        // Shoulder seam
        Rect(px, w, h, x + 2, y + 36, 40, 2, OliveHi);
    }

    static void DrawTank(Color[] px, int w, int h, int x, int y, bool withMaskHose = true)
    {
        RectO(px, w, h, x, y, 20, 36, TankMid, Outline);
        Rect(px, w, h, x + 2, y + 2, 8, 32, TankHi);
        Rect(px, w, h, x + 12, y + 4, 6, 28, TankDark);
        // Cylinder bands
        Rect(px, w, h, x + 1, y + 10, 18, 2, TankDark);
        Rect(px, w, h, x + 1, y + 22, 18, 2, TankDark);
        // Harness straps
        RectO(px, w, h, x + 18, y + 8, 8, 4, OliveDark, Outline);
        RectO(px, w, h, x + 18, y + 24, 8, 4, OliveDark, Outline);
        // Valve / first stage
        RectO(px, w, h, x + 4, y + 32, 12, 8, Nozzle, Outline);
        Rect(px, w, h, x + 6, y + 34, 8, 4, NozzleDark);
        Rect(px, w, h, x + 8, y + 36, 4, 3, NozzleHi);
        if (withMaskHose)
        {
            // Breathing tube to mask
            ThickLine(px, w, h, x + 14, y + 28, x + 42, y + 36, 3, Mask, MaskMid);
            RectO(px, w, h, x + 40, y + 34, 6, 6, MaskMid, Outline);
        }
    }

    static void DrawHead(Color[] px, int w, int h, int x, int y, bool openFace = false)
    {
        if (openFace)
        {
            // Match BeatrizRepairPixelArt.DrawHead — open face, hair crown/bangs/ponytail; no helmet/mask.
            RectO(px, w, h, x + 4, y, 28, 22, Skin, Outline);
            Rect(px, w, h, x + 6, y + 2, 12, 16, SkinHi);
            Rect(px, w, h, x + 22, y + 4, 6, 14, SkinSh);
            Rect(px, w, h, x + 24, y + 12, 5, 3, Outline); // eye
            Rect(px, w, h, x + 25, y + 13, 2, 1, new Color(0.95f, 0.95f, 0.98f));
            Rect(px, w, h, x + 22, y + 6, 5, 2, SkinSh);
            // Hair crown + bangs
            RectO(px, w, h, x, y + 14, 36, 16, Hair, Outline);
            Rect(px, w, h, x + 2, y + 16, 14, 10, HairHi);
            Rect(px, w, h, x + 6, y + 10, 10, 8, Hair);
            Rect(px, w, h, x + 14, y + 8, 6, 6, HairHi);
            // High ponytail (same silhouette as Level 1 repair NPC)
            int tx = x - 14;
            RectO(px, w, h, tx, y + 18, 16, 12, Hair, Outline);
            Rect(px, w, h, tx + 2, y + 20, 8, 6, HairHi);
            ThickLine(px, w, h, tx + 4, y + 18, tx - 2, y - 8, 5, Hair, HairHi);
            RectO(px, w, h, tx - 4, y - 16, 12, 18, Hair, Outline);
            Rect(px, w, h, tx - 2, y - 14, 6, 12, HairHi);
            return; // no helmet
        }

        // Facepiece (Dante / masked look)
        RectO(px, w, h, x + 4, y, 28, 20, Mask, Outline);
        Rect(px, w, h, x + 6, y + 2, 10, 16, MaskMid);
        RectO(px, w, h, x + 10, y + 4, 16, 10, MaskLens, Outline);
        Rect(px, w, h, x + 12, y + 6, 5, 4, LensGlint);
        Rect(px, w, h, x + 20, y + 8, 3, 2, LensGlint);
        Rect(px, w, h, x + 2, y + 8, 4, 8, MaskMid);
        // Helmet
        RectO(px, w, h, x, y + 12, 36, 24, HelmetMid, Outline);
        Rect(px, w, h, x + 2, y + 16, 20, 16, Helmet);
        Rect(px, w, h, x + 2, y + 28, 28, 6, HelmetHi);
        Rect(px, w, h, x + 24, y + 14, 10, 18, HelmetDark);
        RectO(px, w, h, x - 4, y + 12, 44, 6, HelmetDark, Outline);
        Rect(px, w, h, x - 2, y + 14, 40, 2, HelmetMid);
        RectO(px, w, h, x + 12, y + 30, 12, 10, Crest, Outline);
        Rect(px, w, h, x + 14, y + 32, 8, 6, CrestDark);
        Rect(px, w, h, x + 16, y + 34, 4, 3, StripeY);
    }

    static void DrawArm(Color[] px, int w, int h, int x, int y, int aim)
    {
        int dy = aim * 4;
        RectO(px, w, h, x, y + dy, 24, 12, OliveMid, Outline);
        Rect(px, w, h, x + 2, y + 2 + dy, 10, 8, OliveHi);
        Rect(px, w, h, x + 14, y + 3 + dy, 8, 7, OliveDark);
        DualStripe(px, w, h, x + 2, y + 4 + dy, 20);
        // Elbow
        RectO(px, w, h, x + 8, y + 2 + dy, 8, 8, Olive, Outline);
        // Glove
        RectO(px, w, h, x + 20, y - 2 + dy, 14, 16, Glove, Outline);
        Rect(px, w, h, x + 22, y + dy, 8, 10, GloveHi);
        Rect(px, w, h, x + 28, y + 2 + dy, 4, 8, Boot); // fingers mass
    }

    static void DrawHoseNozzle(Color[] px, int w, int h, int x, int y, int aim)
    {
        int dy = aim * 6;
        RectO(px, w, h, x - 12, y + 2 + dy, 20, 8, Hose, Outline);
        Rect(px, w, h, x - 10, y + 4 + dy, 16, 4, HoseMid);
        Rect(px, w, h, x - 8, y + 3 + dy, 4, 6, HoseDark); // rib
        Rect(px, w, h, x - 2, y + 3 + dy, 4, 6, HoseDark);
        // Nozzle
        RectO(px, w, h, x + 6, y + dy, 20, 14, Nozzle, Outline);
        Rect(px, w, h, x + 8, y + 2 + dy, 12, 10, NozzleDark);
        Rect(px, w, h, x + 10, y + 4 + dy, 6, 4, NozzleHi);
        RectO(px, w, h, x + 22, y + 4 + dy, 8, 6, NozzleDark, Outline);
        Rect(px, w, h, x + 28, y + 5 + dy, 6, 4, WaterCore);
        if (aim > 0)
            RectO(px, w, h, x + 18, y + 12 + dy, 10, 6, Nozzle, Outline);
        else if (aim < 0)
            RectO(px, w, h, x + 18, y - 4 + dy, 10, 6, Nozzle, Outline);
    }

    static void DrawExtinguisher(Color[] px, int w, int h, int x, int y, int aim)
    {
        int dy = aim * 4;
        RectO(px, w, h, x, y + dy, 18, 36, ExtRed, Outline);
        Rect(px, w, h, x + 2, y + 2 + dy, 6, 32, new Color(1f, 0.38f, 0.30f));
        Rect(px, w, h, x + 12, y + 4 + dy, 4, 28, ExtDark);
        RectO(px, w, h, x + 2, y + 14 + dy, 14, 10, ExtLabel, Outline);
        Rect(px, w, h, x + 4, y + 17 + dy, 10, 4, Outline);
        Rect(px, w, h, x + 6, y + 18 + dy, 6, 2, ExtMid); // A mark
        // Valve / handle / horn — discharge puff sits on the horn mouth (all aims).
        RectO(px, w, h, x + 4, y + 32 + dy, 10, 8, Nozzle, Outline);
        RectO(px, w, h, x + 12, y + 28 + dy, 16, 6, NozzleDark, Outline);
        Rect(px, w, h, x + 28, y + 29 + dy, 8, 4, FogWhite);
    }

    static void DrawAxe(Color[] px, int w, int h, int x, int y, bool swinging)
    {
        // Wooden haft; red head + white edge stripe (idle / walk / swing).
        if (swinging)
        {
            // Horizontal chop — blade forward.
            ThickLine(px, w, h, x - 4, y + 6, x + 28, y + 2, 5, AxeHandle, AxeHandleHi);
            RectO(px, w, h, x + 22, y - 8, 18, 22, AxeHead, Outline);
            Rect(px, w, h, x + 24, y - 6, 8, 18, AxeHeadHi);
            Rect(px, w, h, x + 32, y - 4, 6, 14, AxeHeadDark);
            // White cutting-edge stripe
            Rect(px, w, h, x + 36, y - 2, 3, 10, AxeEdge);
            Rect(px, w, h, x + 28, y + 2, 10, 2, AxeEdge);
        }
        else
        {
            // Carry pose — haft up, blade near shoulder.
            ThickLine(px, w, h, x + 4, y - 4, x + 10, y + 28, 5, AxeHandle, AxeHandleHi);
            RectO(px, w, h, x - 2, y + 22, 22, 16, AxeHead, Outline);
            Rect(px, w, h, x, y + 24, 10, 12, AxeHeadHi);
            Rect(px, w, h, x + 12, y + 26, 6, 10, AxeHeadDark);
            // White edge stripe along the blade face
            Rect(px, w, h, x + 16, y + 24, 3, 12, AxeEdge);
            Rect(px, w, h, x + 2, y + 34, 16, 2, AxeEdge);
        }
    }

    static Sprite BuildCollapse()
    {
        int w = 160, h = 96;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));

        RectO(px, w, h, 28, 4, 20, 12, Glove, Outline);
        RectO(px, w, h, 100, 4, 20, 12, Glove, Outline);
        RectO(px, w, h, 36, 8, 24, 20, OliveDark, Outline);
        RectO(px, w, h, 88, 8, 24, 20, OliveDark, Outline);
        DualStripe(px, w, h, 38, 16, 20);
        DualStripe(px, w, h, 90, 16, 20);
        RectO(px, w, h, 44, 24, 56, 28, Olive, Outline);
        Rect(px, w, h, 46, 26, 20, 22, OliveHi);
        DualStripe(px, w, h, 46, 32, 52);
        DualStripe(px, w, h, 46, 42, 52);
        RectO(px, w, h, 24, 28, 20, 28, TankMid, Outline);
        Rect(px, w, h, 26, 30, 8, 24, TankHi);
        RectO(px, w, h, 60, 44, 32, 24, HelmetMid, Outline);
        Rect(px, w, h, 62, 48, 20, 16, Helmet);
        RectO(px, w, h, 64, 40, 24, 12, Mask, Outline);
        RectO(px, w, h, 70, 60, 12, 8, Crest, Outline);

        return ToSprite(px, w, h, "PixelFF_Collapse", Ppu, new Vector2(0.5f, 0.05f));
    }

    static Sprite BuildStream()
    {
        // Taller filled stream so Chorro Y-scale fills the spray graphic (not a hairline).
        const int w = 160, h = 64;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));
        int cy = h / 2;
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            // Near-nozzle thin → tip thick, filling most of the texture height.
            int half = Mathf.Max(3, Mathf.RoundToInt(Mathf.Lerp(6f, h * 0.46f, Mathf.Pow(t, 0.55f))));
            for (int y = cy - half; y <= cy + half; y++)
            {
                if (y < 0 || y >= h) continue;
                float ny = Mathf.Abs(y - cy) / (float)Mathf.Max(1, half);
                Color c = ny > 0.85f ? WaterEdge : (ny > 0.4f ? WaterMid : WaterCore);
                if (t > 0.65f && ny < 0.8f)
                    c = Color.Lerp(c, WaterWhite, (t - 0.65f) * 2.0f);
                c.a *= Mathf.Lerp(1f, 0.28f, t) * (1f - ny * 0.28f);
                if (t > 0.5f && ((x + y * 3) % 11) == 0) c.a *= 0.45f;
                if (ny < 0.22f) c = Color.Lerp(c, WaterWhite, 0.4f);
                px[y * w + x] = c;
            }
        }
        return ToSprite(px, w, h, "PixelWaterStream", Ppu, new Vector2(0f, 0.5f));
    }

    static Sprite BuildFog()
    {
        const int w = 144, h = 88;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));
        int cy = h / 2;
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            int half = Mathf.RoundToInt(Mathf.Lerp(3f, h * 0.48f, Mathf.Sqrt(t)));
            for (int y = cy - half; y <= cy + half; y++)
            {
                if (y < 0 || y >= h) continue;
                float ny = Mathf.Abs(y - cy) / (float)Mathf.Max(1, half);
                float billow = 0.5f + 0.5f * Mathf.Sin(x * 0.22f + y * 0.16f);
                float billow2 = 0.5f + 0.5f * Mathf.Sin(x * 0.11f - y * 0.19f + 1.7f);
                Color c = Color.Lerp(FogBlue, FogWhite, ny * 0.5f + billow * 0.35f);
                c.a *= Mathf.Lerp(0.8f, 0.1f, t) * (1f - ny * 0.5f) * Mathf.Lerp(0.55f, 1f, billow * billow2);
                if (((x * 2 + y * 5) % 7) == 0) c.a *= 0.35f;
                px[y * w + x] = c;
            }
        }
        return ToSprite(px, w, h, "PixelWaterFog", Ppu, new Vector2(0f, 0.5f));
    }

    static Sprite BuildPlume()
    {
        const int w = 72, h = 40;
        var px = new Color[w * h];
        Fill(px, w, h, new Color(0, 0, 0, 0));
        Color powder = new Color(0.95f, 0.95f, 0.97f, 0.88f);
        Color edge = new Color(0.78f, 0.80f, 0.86f, 0.35f);
        int cy = h / 2;
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            int half = Mathf.RoundToInt(Mathf.Lerp(2f, h * 0.45f, Mathf.Sqrt(t)));
            for (int y = cy - half; y <= cy + half; y++)
            {
                if (y < 0 || y >= h) continue;
                float ny = Mathf.Abs(y - cy) / (float)Mathf.Max(1, half);
                Color c = ny > 0.65f ? edge : powder;
                c.a *= Mathf.Lerp(0.95f, 0.12f, t);
                if (((x + y) % 5) == 0) c.a *= 0.5f;
                px[y * w + x] = c;
            }
        }
        return ToSprite(px, w, h, "PixelExtPlume", Ppu, new Vector2(0f, 0.5f));
    }

    static void DualStripe(Color[] px, int w, int h, int x, int y, int len)
    {
        Rect(px, w, h, x, y, len, 2, StripeY);
        Rect(px, w, h, x, y + 2, len, 1, StripeY2);
        Rect(px, w, h, x, y + 3, len, 2, StripeG);
        Rect(px, w, h, x, y + 5, len, 1, StripeG2);
    }

    static void ThickLine(Color[] px, int w, int h, int x0, int y0, int x1, int y1, int thickness, Color edge, Color core)
    {
        int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), 1);
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
            int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
            Rect(px, w, h, x - thickness / 2, y - thickness / 2, thickness, thickness, edge);
            if (thickness > 2)
                Rect(px, w, h, x - thickness / 4, y - thickness / 4, Mathf.Max(1, thickness / 2), Mathf.Max(1, thickness / 2), core);
        }
    }

    static void Fill(Color[] px, int w, int h, Color c)
    {
        for (int i = 0; i < px.Length; i++) px[i] = c;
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

    static void RectO(Color[] px, int w, int h, int x, int y, int rw, int rh, Color fill, Color outline)
    {
        Rect(px, w, h, x, y, rw, rh, outline);
        if (rw > 2 && rh > 2)
            Rect(px, w, h, x + 1, y + 1, rw - 2, rh - 2, fill);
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
