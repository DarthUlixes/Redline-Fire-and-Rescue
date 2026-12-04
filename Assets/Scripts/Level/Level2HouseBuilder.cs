using UnityEngine;

/// <summary>
/// Level 2 — casa habitación: long outdoor approach (stone + blue sky) to gated door,
/// then interior fires / civilian / boss door. Axe obstacles; hydrant after truck.
/// </summary>
public class Level2HouseBuilder : MonoBehaviour
{
    // Extra spacing outdoor → entry door → room → boss door → boss.
    const float DoorX = 46f;
    const float BossDoorX = 96f;
    // Fallback center; runtime art span is sized past PlayBounds (see GetArtSpan).
    const float GroundCenterX = 62f;
    const float GroundCenterY = -0.5f;
    const float GroundHeight = 1f;
    const float GroundTopY = 0f;
    /// <summary>Extra world units of wall/floor/sky past each PlayBound for camera fringe.</summary>
    const float ArtPadBeyondBound = 16f;
    static readonly Vector3 PlayerSpawn = new Vector3(2.2f, 0.02f, 0f);
    static readonly Vector3 TruckPos = new Vector3(0.6f, GroundTopY, 0f);
    // Wide clear gap truck ↔ hydrant (was 8.4).
    static readonly Vector3 HydrantPos = new Vector3(13.2f, GroundTopY, 0f);
    const float BossFireX = 122f;
    // Short dresser top height — flames sit low so hose needs Space+S.
    const float DresserTopY = 0.72f;

    [SerializeField] bool buildOnAwake = true;

    void Awake()
    {
        if (buildOnAwake) Build();
    }

    [ContextMenu("Build Level 2 House")]
    public void Build()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }

        var interiorWalls = BuildBackdrop();
        BuildGround();

        // Outdoor: axe dressers + low dresser-top small fire (aim Space+S).
        // Space prompt only on the first dresser (teach); later ones are [3] only in label.
        var firstDresser = CreateShortDresserObstacle("Dresser_YardA", 17.5f, axeHits: 1, spacePrompt: true);
        CreateShortDresserObstacle("Dresser_YardB", 26.5f, axeHits: 2, spacePrompt: false);
        var smallFire = CreateDresserFire("Fire_Small", 35.5f, 42f, 0.72f, "CLASE A · BAJO");
        CreateShortDresserObstacle("Dresser_Porch", 41.5f, axeHits: 2, spacePrompt: false);

        // Entry door — opens when small fire is out.
        var door = CreateDoor(new Vector3(DoorX, 1.5f, 0f), smallFire);
        door.SetLockedHint("PUERTA BLOQUEADA\nApaga el foco de la entrada");

        // Interior spacing: dressers + mid fire + civilian.
        CreateShortDresserObstacle("Dresser_Hall", 54.0f, axeHits: 2, spacePrompt: false);
        var midFire = CreateDresserFire("Fire_Mid", 64.0f, 90f, 0.78f, "CLASE A · BAJO");
        CreateShortDresserObstacle("Dresser_Room", 73.0f, axeHits: 2, spacePrompt: false);

        var civilian = CreateCivilian(new Vector3(81.0f, 0.05f, 0f));
        civilian.BindTruckTarget(new Vector3(TruckPos.x + 1.1f, 0.05f, 0f));

        CreateShortDresserObstacle("Dresser_Back", 88.0f, axeHits: 3, spacePrompt: false);

        // Boss door — stays shut until OTHER fires (small + mid) are out.
        var bossDoor = CreateDoor(new Vector3(BossDoorX, 1.5f, 0f), null);
        bossDoor.BindAll(smallFire, midFire);
        bossDoor.SetLockedHint("PUERTA DEL JEFE\nApaga los otros focos primero");

        // Boss Class B spark fire — concept face; Ext Tipo B [4] required.
        var bossFire = CreateBossFire("Fire_Boss", new Vector3(BossFireX, 1.55f, 0f), 200f, 2.15f, "CLASE B · JEFE");
        bossFire.ConfigureHazard(7.2f, 5.5f, 48f);
        bossFire.ConfigureRegen(9f, 0.65f);
        var sparkGo = new GameObject("SparkEmitter");
        sparkGo.transform.SetParent(bossFire.transform, false);
        sparkGo.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        var sparks = sparkGo.AddComponent<SparkEmitter>();
        sparks.Bind(bossFire);

        // Class B extinguisher — in the boss room past the last door (must pick up there).
        var classBPickup = CreateClassBPickup(new Vector3(BossDoorX + 4.0f, GroundTopY + 0.35f, 0f));

        // Interior walls: reddish-white while mid/boss lit; white when both out.
        var tintGo = new GameObject("InteriorWallFireTint");
        tintGo.transform.SetParent(transform, false);
        tintGo.AddComponent<InteriorWallFireTint>().Bind(interiorWalls, midFire, bossFire);

        var player = CreateFirefighter(PlayerSpawn);
        var oxygen = player.GetComponent<OxygenSystem>();
        oxygen.ConfigureRates(0.2f, 2.4f, 1.3f, 28f);
        oxygen.ResetOxygen(100f);
        var heat = player.GetComponent<HeatSystem>();
        heat.ConfigureDistanceAmbient(20f, 30f, center: BossFireX, risePerSec: 100f, fallPerSec: 55f, permanentLose: true);

        var cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            cam = camGo.AddComponent<Camera>();
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 5.4f;
        cam.backgroundColor = EnvironmentArt.SkyFill;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(PlayerSpawn.x + 2f, 2.3f, -10f);
        var follow = cam.GetComponent<CameraFollow2D>() ?? cam.gameObject.AddComponent<CameraFollow2D>();
        follow.enabled = true;
        follow.SetOffset(new Vector3(1.2f, 1.35f, -10f));
        follow.SetTarget(player.transform);
        // Camera max past boss fire so walk-around stays on-screen.
        follow.SetBounds(new Vector2(2.8f, 2.0f), new Vector2(BossFireX + 20f, 4.5f));

        var fillGo = new GameObject("ViewportFill");
        fillGo.AddComponent<CameraViewportFill>().Bind(cam, EnvironmentArt.SkyFill);

        var combat = player.GetComponent<FirefighterCombatController>();
        var truckGo = CreateSprite("SupplyTruck", TruckPos, new Vector3(2.2f, 2.2f, 1f),
            FireTruckPixelArt.Side, Color.white);
        truckGo.GetComponent<SpriteRenderer>().sortingOrder = 3;
        FireTruckPixelArt.SeatOnGround(truckGo.transform, GroundTopY);
        var truckCol = truckGo.AddComponent<BoxCollider2D>();
        truckCol.isTrigger = true;
        truckCol.size = new Vector2(2.0f, 1.6f);
        truckCol.offset = new Vector2(0f, 0.9f);
        var water = truckGo.AddComponent<TruckWaterSystem>();
        // Partial tank so outdoor hydrant after the truck matters.
        water.Configure(500f, 160f);

        var hydrant = CreateHydrant(HydrantPos, water);
        combat.Bind(water, hydrant, door);

        var hudGo = new GameObject("CombatHUD");
        hudGo.transform.SetParent(transform, false);
        hudGo.AddComponent<CombatHUD>().Bind(combat, useSpanish: true);
        if (GetComponentInChildren<GamePauseMenu>(true) == null)
        {
            var pauseGo = new GameObject("PauseMenu");
            pauseGo.transform.SetParent(transform, false);
            pauseGo.AddComponent<GamePauseMenu>();
        }
        GameplaySfx.Ensure().Bind(combat);

        var fxGo = new GameObject("HeatAmbientFx");
        fxGo.transform.SetParent(transform, false);
        fxGo.AddComponent<HeatAmbientFx>().Bind(combat);

        var directorGo = new GameObject("Level2Director");
        directorGo.transform.SetParent(transform, false);
        directorGo.AddComponent<Level2Director>().Bind(
            combat, smallFire, midFire, bossFire, door, bossDoor, civilian, classBPickup, firstDresser);
    }

    void GetPlayBoundXs(out float left, out float right)
    {
        const float truckScale = 2.2f;
        const float bossScale = 2.15f;
        float truckLeft = TruckPos.x - FireTruckPixelArt.WorldSize.x * truckScale * 0.5f;
        left = truckLeft - 1.6f;
        float fireRight = BossFireX + 1.2f * bossScale * 0.5f + 1.0f;
        right = fireRight + 12.0f;
    }

    void GetArtSpan(out float cx, out float width, out float minX, out float maxX)
    {
        GetPlayBoundXs(out float boundL, out float boundR);
        minX = boundL - ArtPadBeyondBound;
        maxX = boundR + ArtPadBeyondBound;
        width = maxX - minX;
        cx = (minX + maxX) * 0.5f;
    }

    /// <returns>Interior wall renderers (for fire-lit tint).</returns>
    SpriteRenderer[] BuildBackdrop()
    {
        GetArtSpan(out float artCx, out float artW, out _, out float artMax);

        // Blue sky across the whole level — past PlayBounds + camera fringe.
        float skyW = artW + 8f;
        float skyH = 16f;
        var skyBand = EnvironmentArt.SkyBand;
        var sky = CreateSprite("Sky", new Vector3(artCx, 4.5f, 2f), Vector3.one, skyBand, Color.white);
        var skySr = sky.GetComponent<SpriteRenderer>();
        skySr.sortingOrder = -25;
        var nb = skyBand.bounds.size;
        sky.transform.localScale = new Vector3(skyW / Mathf.Max(0.01f, nb.x), skyH / Mathf.Max(0.01f, nb.y), 1f);

        // Outdoor: no wall panels before the door — open sky approach.
        // Interior house walls start at the gated door and run past the right bound.
        float interiorStart = DoorX - 0.4f;
        float interiorEnd = artMax;
        int panels = Mathf.CeilToInt((interiorEnd - interiorStart) / 1.6f) + 1;
        var walls = new SpriteRenderer[panels];
        // Start reddish-white (indoor fires begin lit).
        var litStart = new Color(1f, 0.78f, 0.72f, 1f);
        for (int i = 0; i < panels; i++)
        {
            float x = interiorStart + i * 1.6f;
            var panel = CreateSprite($"Wall_{i}", new Vector3(x, 3.2f, 1f), Vector3.one,
                TutorialSpriteFactory.WallPanel, litStart);
            var sr = panel.GetComponent<SpriteRenderer>();
            sr.sortingOrder = -5;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(1.6f, 7.2f);
            walls[i] = sr;
        }

        // Soft house facade strip at the door so outdoor→indoor reads clearly.
        var facade = CreateSprite("HouseFacade", new Vector3(DoorX + 0.2f, 3.4f, 1.2f), Vector3.one,
            GreyboxSpriteUtil.White, new Color(0.55f, 0.42f, 0.32f, 0.85f));
        var facadeSr = facade.GetComponent<SpriteRenderer>();
        facadeSr.drawMode = SpriteDrawMode.Tiled;
        facadeSr.size = new Vector2(1.2f, 6.8f);
        facadeSr.sortingOrder = -4;

        return walls;
    }

    void BuildGround()
    {
        GetArtSpan(out float artCx, out float artW, out _, out _);
        GetPlayBoundXs(out float boundL, out float boundR);

        // Stone floor across outdoor + interior, past PlayBounds.
        var ground = CreateSprite("Ground", new Vector3(artCx, GroundCenterY, 0f), Vector3.one,
            EnvironmentArt.StoneFloor, EnvironmentArt.GroundTint);
        var col = ground.AddComponent<BoxCollider2D>();
        col.size = new Vector2(artW, GroundHeight);
        var sr = ground.GetComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(artW, GroundHeight);
        sr.sortingOrder = 0;
        if (sr.sprite != null && sr.sprite.texture != null)
        {
            sr.sprite.texture.filterMode = FilterMode.Point;
            sr.sprite.texture.wrapMode = TextureWrapMode.Repeat;
        }

        var apron = CreateSprite("GroundApron", new Vector3(artCx, GroundCenterY - 2.2f, 0.2f),
            Vector3.one, EnvironmentArt.StoneFloor, new Color(0.55f, 0.56f, 0.58f, 1f));
        var apronSr = apron.GetComponent<SpriteRenderer>();
        apronSr.drawMode = SpriteDrawMode.Tiled;
        apronSr.size = new Vector2(artW + 8f, 4.5f);
        apronSr.sortingOrder = -1;

        CreateInvisiblePlayBound("PlayBound_L", boundL, 14f);
        CreateInvisiblePlayBound("PlayBound_R", boundR, 14f);
    }

    void CreateInvisiblePlayBound(string name, float worldX, float height)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(worldX, height * 0.45f, 0f);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.4f, height);
    }

    void CreateObstacle(string name, Vector3 pos, Vector2 size, Color color, int axeHits = 2)
    {
        var go = CreateSprite(name, pos, Vector3.one, GreyboxSpriteUtil.White, color);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = size;
        var sr = go.GetComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = size;
        sr.sortingOrder = 6;
        go.AddComponent<DestructibleObstacle>().Configure(axeHits);
    }

    /// <summary>Physical short dresser — solid blocker + axe destroyable.</summary>
    GameObject CreateShortDresserObstacle(string name, float x, int axeHits = 2, bool spacePrompt = false)
    {
        var dresser = BuildShortDresserVisual(name, x, solidBlocker: true);
        // Space label + break toast only on the first (teach) dresser.
        dresser.AddComponent<DestructibleObstacle>().Configure(
            axeHits, spacePromptInLabel: spacePrompt, announceBreak: spacePrompt);
        return dresser;
    }

    /// <param name="solidBlocker">
    /// True only for standalone obstacle dressers. Fire-prop dressers stay non-blocking / non-axe.
    /// </param>
    GameObject BuildShortDresserVisual(string name, float x, bool solidBlocker)
    {
        // Short wide dresser (~0.7u tall) so fires/obstacles sit low.
        var size = new Vector2(1.9f, 0.7f);
        var go = CreateSprite(name, new Vector3(x, size.y * 0.5f, 0f), Vector3.one,
            GreyboxSpriteUtil.White, new Color(0.48f, 0.32f, 0.18f));
        if (solidBlocker)
        {
            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }
        var sr = go.GetComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = size;
        sr.sortingOrder = 6;

        // Drawer / knob as children so axe destroy removes the whole prop.
        var line = CreateSprite(name + "_Drawer", new Vector3(0f, size.y * 0.05f, -0.01f), Vector3.one,
            GreyboxSpriteUtil.White, new Color(0.32f, 0.2f, 0.1f, 0.85f));
        line.transform.SetParent(go.transform, false);
        var lineSr = line.GetComponent<SpriteRenderer>();
        lineSr.drawMode = SpriteDrawMode.Tiled;
        lineSr.size = new Vector2(1.5f, 0.06f);
        lineSr.sortingOrder = 7;
        var knob = CreateSprite(name + "_Knob", new Vector3(0.55f, size.y * 0.05f, -0.02f),
            new Vector3(0.12f, 0.12f, 1f), GreyboxSpriteUtil.White, new Color(0.75f, 0.65f, 0.35f));
        knob.transform.SetParent(go.transform, false);
        knob.GetComponent<SpriteRenderer>().sortingOrder = 8;
        return go;
    }

    HydrantInteractable CreateHydrant(Vector3 seatPos, TruckWaterSystem water)
    {
        var go = CreateSprite("Hydrant", seatPos, new Vector3(1.15f, 1.15f, 1f),
            TutorialSpriteFactory.Hydrant, Color.white);
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sortingOrder = 7;
        // Seat bottom on ground.
        float bottom = sr.bounds.min.y;
        go.transform.position = new Vector3(seatPos.x, seatPos.y + (seatPos.y - bottom), 0f);
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(2.4f, 2.8f);
        col.offset = new Vector2(0f, 1.1f);
        var hydrant = go.AddComponent<HydrantInteractable>();
        hydrant.BindTruck(water);
        hydrant.SpanishLabels = true;
        hydrant.AllowInteract = true;
        return hydrant;
    }

    /// <summary>
    /// Small/mid fire on a short dresser prop — visual only under the flame (not a player blocker,
    /// not axe-destructible). Separate physical dressers handle blocking/axe.
    /// </summary>
    FireSource CreateDresserFire(string name, float x, float hp, float scale, string label)
    {
        BuildShortDresserVisual(name + "_Dresser", x, solidBlocker: false);

        // Fire root sits on dresser top (low) — cone/hit prefer aiming down.
        var firePos = new Vector3(x, DresserTopY, 0f);
        var fireGo = new GameObject(name);
        fireGo.transform.SetParent(transform, false);
        fireGo.transform.position = firePos;

        // Compact flame only (no tall barrel) so the silhouette stays low.
        var flame = CreateSprite("Flame", new Vector3(0.02f, 0.35f * scale, 0f),
            new Vector3(0.95f * scale, 0.9f * scale, 1f), TutorialSpriteFactory.Fire, Color.white);
        flame.transform.SetParent(fireGo.transform, false);
        var flameSr = flame.GetComponent<SpriteRenderer>();
        flameSr.sortingOrder = 9;
        flameSr.color = new Color(1f, 0.5f, 0.12f);

        var ember = CreateSprite("Ember", new Vector3(0f, 0.05f, 0f),
            new Vector3(0.7f * scale, 0.25f * scale, 1f), GreyboxSpriteUtil.White,
            new Color(0.35f, 0.12f, 0.05f, 0.9f));
        ember.transform.SetParent(fireGo.transform, false);
        ember.GetComponent<SpriteRenderer>().sortingOrder = 8;

        var fCol = fireGo.AddComponent<BoxCollider2D>();
        fCol.isTrigger = true;
        fCol.size = new Vector2(1.1f * scale, 1.1f * scale);
        fCol.offset = new Vector2(0f, 0.35f * scale);

        var fire = fireGo.AddComponent<FireSource>();
        fire.BindFlameVisual(flame.transform, flameSr);
        fire.Configure(FireClass.A, hp, label, new Color(1f, 0.5f, 0.12f));
        fire.SetIntensity(hp);
        fire.ConfigureHazard(2.8f * scale, 2.2f * scale, 18f);
        fire.ConfigureRegen(8f, 0.85f);
        return fire;
    }

    FireSource CreateFire(string name, Vector3 pos, float hp, float scale, string label)
    {
        var fireGo = new GameObject(name);
        fireGo.transform.SetParent(transform, false);
        fireGo.transform.position = pos;

        var barrel = CreateSprite("Barrel", Vector3.zero, new Vector3(1.2f * scale, 1.3f * scale, 1f),
            TutorialSpriteFactory.FireBarrel, Color.white);
        barrel.transform.SetParent(fireGo.transform, false);
        barrel.GetComponent<SpriteRenderer>().sortingOrder = 7;

        var flame = CreateSprite("Flame", new Vector3(0.05f, 0.95f * scale, 0f),
            new Vector3(1.2f * scale, 1.4f * scale, 1f), TutorialSpriteFactory.Fire, Color.white);
        flame.transform.SetParent(fireGo.transform, false);
        var flameSr = flame.GetComponent<SpriteRenderer>();
        flameSr.sortingOrder = 9;
        flameSr.color = new Color(1f, 0.5f, 0.12f);

        var fCol = fireGo.AddComponent<BoxCollider2D>();
        fCol.isTrigger = true;
        fCol.size = new Vector2(1.2f * scale, 2.2f * scale);
        fCol.offset = new Vector2(0f, 0.6f * scale);

        var fire = fireGo.AddComponent<FireSource>();
        fire.BindFlameVisual(flame.transform, flameSr);
        fire.Configure(FireClass.A, hp, label, new Color(1f, 0.5f, 0.12f));
        fire.SetIntensity(hp);
        fire.ConfigureHazard(3.6f * scale, 2.8f * scale, 24f);
        fire.ConfigureRegen(10f, 0.8f);
        return fire;
    }

    /// <summary>Oversized Class B boss with a procedural evil face (concept-inspired, no JPG).</summary>
    FireSource CreateBossFire(string name, Vector3 pos, float hp, float scale, string label)
    {
        var fire = CreateFire(name, pos, hp, scale, label);
        fire.Configure(FireClass.B, hp, label, new Color(1f, 0.32f, 0.08f));
        fire.SetIntensity(hp);

        var flame = fire.transform.Find("Flame");
        if (flame != null)
        {
            var sr = flame.GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = new Color(1f, 0.28f, 0.05f);

            // 2 rounded black triangle eyes + rounded black mouth.
            var voidBlack = new Color(0.02f, 0.01f, 0.01f, 1f);
            var tri = BuildRoundedTriangleSprite(48);
            var mouth = BuildRoundedMouthSprite(64, 28);

            void FaceSprite(string n, Vector3 local, Vector3 sz, Sprite sp, int order)
            {
                var go = CreateSprite(n, flame.position + local, sz, sp, voidBlack);
                go.transform.SetParent(flame, true);
                go.GetComponent<SpriteRenderer>().sortingOrder = order;
            }

            FaceSprite("EyeL", new Vector3(-0.32f * scale, 0.32f * scale, 0f),
                new Vector3(0.42f * scale, 0.42f * scale, 1f), tri, 12);
            FaceSprite("EyeR", new Vector3(0.32f * scale, 0.32f * scale, 0f),
                new Vector3(0.42f * scale, 0.42f * scale, 1f), tri, 12);
            FaceSprite("Mouth", new Vector3(0f, -0.12f * scale, 0f),
                new Vector3(0.85f * scale, 0.38f * scale, 1f), mouth, 12);
        }
        return fire;
    }

    /// <summary>Point-up triangle with soft rounded corners (boss eye).</summary>
    static Sprite BuildRoundedTriangleSprite(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            name = "BossRoundedTriEye"
        };
        var clear = new Color(0, 0, 0, 0);
        var black = new Color(0f, 0f, 0f, 1f);
        // Vertices: bottom-left, bottom-right, top-center (tip UP). Soft corners, solid fill.
        Vector2 a = new Vector2(0.12f * size, 0.12f * size);
        Vector2 b = new Vector2(0.88f * size, 0.12f * size);
        Vector2 c = new Vector2(0.5f * size, 0.90f * size);
        float round = size * 0.11f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            float d = SignedDistTriangle(p, a, b, c);
            // Inside (incl. rounded corners) = solid opaque black; outside = clear.
            bool inside = d <= round * 0.35f;
            tex.SetPixel(x, y, inside ? black : clear);
        }
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    /// <summary>Rounded capsule / oval mouth.</summary>
    static Sprite BuildRoundedMouthSprite(int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            name = "BossRoundedMouth"
        };
        var clear = new Color(0, 0, 0, 0);
        var black = new Color(0.02f, 0.01f, 0.01f, 1f);
        float cx = (w - 1) * 0.5f;
        float cy = (h - 1) * 0.5f;
        float rx = w * 0.46f;
        float ry = h * 0.40f;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float nx = (x - cx) / rx;
            float ny = (y - cy) / ry;
            float d = nx * nx + ny * ny;
            float aA = Mathf.Clamp01((1.05f - d) / 0.18f);
            tex.SetPixel(x, y, aA > 0.02f ? new Color(black.r, black.g, black.b, aA) : clear);
        }
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Mathf.Max(w, h));
    }

    static float SignedDistTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        // Positive outside, negative inside.
        float d0 = EdgeDist(p, a, b);
        float d1 = EdgeDist(p, b, c);
        float d2 = EdgeDist(p, c, a);
        bool inside = Cross(b - a, p - a) <= 0f && Cross(c - b, p - b) <= 0f && Cross(a - c, p - c) <= 0f;
        float dist = Mathf.Min(d0, Mathf.Min(d1, d2));
        return inside ? -dist : dist;
    }

    static float EdgeDist(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a;
        Vector2 ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
        return (pa - ba * h).magnitude;
    }

    static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;

    GameObject CreateClassBPickup(Vector3 pos)
    {
        var go = CreateSprite("ExtClaseB_Pickup", pos, new Vector3(1.35f, 1.35f, 1f),
            TutorialSpriteFactory.ExtAIcon, new Color(0.95f, 0.55f, 0.2f));
        go.GetComponent<SpriteRenderer>().sortingOrder = 10;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.2f, 1.6f);
        col.offset = new Vector2(0f, 0.55f);
        var pickup = go.AddComponent<ExtinguisherPickup>();
        pickup.Configure(ToolKind.ExtC, 500f, "EXTINTOR CLASE B");
        return go;
    }

    FireGateDoor CreateDoor(Vector3 pos, FireSource required)
    {
        var go = CreateSprite("Door", pos, Vector3.one, GreyboxSpriteUtil.White, new Color(0.45f, 0.28f, 0.14f));
        var sr = go.GetComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(0.85f, 3.2f);
        sr.sortingOrder = 8;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.85f, 3.2f);
        var door = go.AddComponent<FireGateDoor>();
        if (required != null) door.Bind(required);
        return door;
    }

    CivilianRescue CreateCivilian(Vector3 pos)
    {
        // ~Firefighter world height (BodyCollider ~2.85 × 1.22 ≈ 3.5u).
        var root = new GameObject("Civilian");
        root.transform.SetParent(transform, false);
        root.transform.position = pos;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = Vector3.zero;
        // Scale modular body so head tops near firefighter helmet height.
        float s = FirefighterPixelArt.RecommendedVisualScale * 1.05f;
        visual.transform.localScale = new Vector3(s, s, 1f);

        Transform Part(string name, Vector3 local, Vector3 scale, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(visual.transform, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GreyboxSpriteUtil.White;
            sr.color = color;
            sr.sortingOrder = order;
            return go.transform;
        }

        // sortingOrder above firefighter visual (10) so civs don't z-fight through the player.
        var shoeL = Part("ShoeL", new Vector3(-0.18f, 0.1f, 0f), new Vector3(0.34f, 0.16f, 1f), new Color(0.12f, 0.1f, 0.1f), 20);
        var shoeR = Part("ShoeR", new Vector3(0.18f, 0.1f, 0f), new Vector3(0.34f, 0.16f, 1f), new Color(0.12f, 0.1f, 0.1f), 20);
        var legL = Part("LegL", new Vector3(-0.15f, 0.55f, 0f), new Vector3(0.26f, 0.85f, 1f), new Color(0.18f, 0.22f, 0.38f), 21);
        var legR = Part("LegR", new Vector3(0.15f, 0.55f, 0f), new Vector3(0.26f, 0.85f, 1f), new Color(0.16f, 0.2f, 0.34f), 21);
        Part("Torso", new Vector3(0f, 1.45f, 0f), new Vector3(0.78f, 1.05f, 1f), new Color(0.28f, 0.52f, 0.82f), 22);
        Part("ShirtHi", new Vector3(-0.12f, 1.55f, 0f), new Vector3(0.22f, 0.7f, 1f), new Color(0.42f, 0.68f, 0.95f), 23);
        Part("ArmL", new Vector3(-0.52f, 1.4f, 0f), new Vector3(0.2f, 0.75f, 1f), new Color(0.92f, 0.74f, 0.58f), 21);
        Part("ArmR", new Vector3(0.52f, 1.4f, 0f), new Vector3(0.2f, 0.75f, 1f), new Color(0.9f, 0.72f, 0.56f), 24);
        Part("SleeveL", new Vector3(-0.48f, 1.6f, 0f), new Vector3(0.24f, 0.28f, 1f), new Color(0.28f, 0.52f, 0.82f), 22);
        Part("SleeveR", new Vector3(0.48f, 1.6f, 0f), new Vector3(0.24f, 0.28f, 1f), new Color(0.28f, 0.52f, 0.82f), 25);
        Part("Head", new Vector3(0f, 2.25f, 0f), new Vector3(0.55f, 0.55f, 1f), new Color(0.94f, 0.78f, 0.62f), 26);
        Part("Hair", new Vector3(0f, 2.52f, 0f), new Vector3(0.6f, 0.28f, 1f), new Color(0.22f, 0.14f, 0.1f), 27);
        Part("EyeL", new Vector3(-0.12f, 2.28f, 0f), new Vector3(0.09f, 0.09f, 1f), new Color(0.1f, 0.1f, 0.12f), 28);
        Part("EyeR", new Vector3(0.12f, 2.28f, 0f), new Vector3(0.09f, 0.09f, 1f), new Color(0.1f, 0.1f, 0.12f), 28);

        var rootSr = root.AddComponent<SpriteRenderer>();
        rootSr.sprite = GreyboxSpriteUtil.White;
        rootSr.color = new Color(1f, 1f, 1f, 0f);
        rootSr.sortingOrder = 19;

        var civ = root.AddComponent<CivilianRescue>();
        civ.BindWalkLegs(legL, legR, shoeL, shoeR);
        return civ;
    }

    GameObject CreateFirefighter(Vector3 position)
    {
        var root = new GameObject("Firefighter");
        root.transform.SetParent(transform, false);
        root.transform.position = position;

        var rb = root.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.gravityScale = 3.2f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        float visScale = FirefighterPixelArt.RecommendedVisualScale;
        var bodySize = FirefighterPixelArt.BodyColliderSize;
        root.AddComponent<CapsuleCollider2D>().direction = CapsuleDirection2D.Vertical;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = new Vector3(visScale, visScale, 1f);
        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = FirefighterPixelArt.HoseForward;
        sr.sortingOrder = 10;

        var movement = root.AddComponent<FirefighterController>();
        movement.SetVisual(visual.transform);
        movement.JumpEnabled = false;
        float bodyH = bodySize.y * visScale * 0.90f;
        float bodyW = bodySize.x * visScale * 0.85f;
        movement.ConfigureBodyCollider(bodyW, bodyH, bodyH * 0.5f);

        var equipment = root.AddComponent<EquipmentSystem>();
        equipment.AllowUse = true;
        equipment.AllowHotkeys = true;
        equipment.AllowedSelectMask = -1;
        equipment.SetUseSpaceToFire(true);
        equipment.ApplySpanishDisplayNames();
        for (int i = 0; i < equipment.Tools.Length; i++)
        {
            if (equipment.Tools[i].kind == ToolKind.ExtB)
            {
                // Hacha: never depletes.
                equipment.Tools[i].infiniteWhileSupplied = true;
                equipment.Tools[i].maxCharge = 100f;
                equipment.Tools[i].charge = 100f;
            }
            else if (equipment.Tools[i].kind == ToolKind.ExtA)
            {
                equipment.Tools[i].maxCharge = 200f;
                equipment.Tools[i].charge = 100f;
            }
            else if (equipment.Tools[i].kind == ToolKind.ExtC)
            {
                // Clase B foam — empty until world pickup (cap 500).
                equipment.Tools[i].maxCharge = 500f;
                equipment.Tools[i].charge = 0f;
            }
        }
        equipment.Select(ToolKind.Hose);
        var nozzle = root.AddComponent<NozzleSystem>();
        nozzle.SpanishLabels = true;
        root.AddComponent<OxygenSystem>();
        root.AddComponent<HeatSystem>();
        var combat = root.AddComponent<FirefighterCombatController>();
        combat.SetSpanishFeedback(true);
        combat.SetHoseAimEnabled(true);

        visual.AddComponent<FirefighterVisualController>().Bind(movement, combat);
        root.AddComponent<FallRespawn2D>().Configure(position, voidY: -6f);
        return root;
    }

    GameObject CreateSprite(string name, Vector3 position, Vector3 scale, Sprite sprite, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite != null ? sprite : GreyboxSpriteUtil.White;
        sr.color = color;
        return go;
    }
}
