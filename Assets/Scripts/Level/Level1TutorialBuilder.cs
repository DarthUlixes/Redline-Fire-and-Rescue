using UnityEngine;

/// <summary>
/// Builds Level 1 Class-A-only fire-combat tutorial with basic sprites and soft heat/O2.
/// Reuses EquipmentSystem, NozzleSystem, OxygenSystem, HeatSystem, TruckWaterSystem.
/// Never spawns the 3-class greybox combat layout.
/// </summary>
public class Level1TutorialBuilder : MonoBehaviour
{
    // Longer runway: spawn left, Class A barrel far right (do not shrink).
    // Fallback center; runtime art span is sized past PlayBounds (see GetArtSpan).
    const float GroundCenterX = 18f;
    const float GroundCenterY = -0.5f;
    const float GroundHeight = 1f;
    /// <summary>Extra world units of wall/floor/sky past each PlayBound for camera fringe.</summary>
    const float ArtPadBeyondBound = 16f;
    /// <summary>Top surface of the ground collider (world Y).</summary>
    const float GroundTopY = GroundCenterY + GroundHeight * 0.5f; // 0
    // Feet on GroundTopY (capsule offset centers body above transform).
    const float PlayerSpawnY = 0.02f;
    static readonly Vector3 PlayerSpawn = new Vector3(2.5f, PlayerSpawnY, 0f);
    static readonly Vector3 FireWorldPos = new Vector3(36f, 1.05f, 0f);

    // CameraFollow2D clamp (world). Longer travel: min X near spawn → max past Class A
    // (room to walk fully around the fire; PlayBound_R sits further right).
    static readonly Vector2 CamBoundsMin = new Vector2(2.8f, 2.0f);
    static readonly Vector2 CamBoundsMax = new Vector2(44f, 4.5f);

    // --- Hydrant (code-spawned): edit these if placing by hand in Play/Inspector ---
    // GameObject name: "Hydrant". Bottom of sprite seats on HydrantY (not X for height tweaks).
    // BoxCollider2D Size ≈ (6.5, 5.5), Offset ≈ (0, 2.4) in local units at hydrantScale.
    public const float HydrantX = 9.25f;
    /// <summary>World Y for hydrant feet / floor edge. Lower (negative) to sink onto the sidewalk.</summary>
    public const float HydrantY = -1f; // Jorge: lower onto floor edge
    public const float HydrantScale = 0.3375f; // Jorge: restore pre-0.70 size
    public const int HydrantSortingOrder = 13; // above player Visual (10) / held tool (11)
    public const int PlayerSortingOrder = 10;

    // Beatriz (no helmet) repairing motor — Level 1 scenic NPC only (not L2/L3, not dialogue portrait).
    // Cab of procedural truck faces +X; stand her at the front/engine end by the in-level Truck.
    public const float BeatrizRepairX = 6.15f;
    public const float BeatrizRepairScale = 0.32f;
    public const int BeatrizRepairSortingOrder = 5; // above Truck (4), below player (10)

    [SerializeField] bool buildOnAwake = true;
    [SerializeField] bool clearChildrenFirst = true;

    void Awake()
    {
        if (buildOnAwake)
            Build();
    }

    [ContextMenu("Build Level 1 Tutorial")]
    public void Build()
    {
        if (clearChildrenFirst)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }
        }

        BuildRoomBackground();
        BuildSolidGroundAndWalls();

        // Maroon/white pixel fire truck near spawn — ~3× on-screen size. Pivot at wheels → GroundTopY.
        const float truckScale = 3f;
        var truckSize = FireTruckPixelArt.WorldSize;
        var truckGo = CreateSprite("Truck", new Vector3(1.0f, GroundTopY, 0f),
            new Vector3(truckScale, truckScale, 1f), FireTruckPixelArt.Side, Color.white);
        var truckSr = truckGo.GetComponent<SpriteRenderer>();
        truckSr.sortingOrder = 4;
        FireTruckPixelArt.SeatOnGround(truckGo.transform, GroundTopY);
        var truckCol = truckGo.AddComponent<BoxCollider2D>();
        truckCol.isTrigger = true; // scenic + supply volume; does not block walk
        // Local collider size (world ≈ × truckScale); keep feet-aligned offset.
        truckCol.size = new Vector2(truckSize.x * 0.92f, truckSize.y * 0.75f);
        truckCol.offset = new Vector2(0f, truckSize.y * 0.42f);
        var water = truckGo.AddComponent<TruckWaterSystem>();
        water.Configure(500f, 420f);

        // Beatriz repairing the truck motor (concept art) — Level 1 playable world only.
        SpawnBeatrizTruckRepair();

        // Hydrant on sidewalk (X fixed; Y = HydrantY). Never throw — blank Game view was Build abort here.
        HydrantInteractable hydrant = null;
        try
        {
            var hydrantSprite = LoadHydrantSpriteBottomPivot();
            // Clamp seat Y so hydrant stays near floor edge; does not drive the camera.
            float seatY = Mathf.Clamp(HydrantY, GroundTopY - 1.25f, GroundTopY + 0.25f);
            var hydrantGo = CreateSprite("Hydrant", new Vector3(HydrantX, seatY, 0f),
                new Vector3(HydrantScale, HydrantScale, 1f),
                hydrantSprite != null ? hydrantSprite : TutorialSpriteFactory.Hydrant, Color.white);
            var hydrantSr = hydrantGo.GetComponent<SpriteRenderer>();
            hydrantSr.sortingOrder = HydrantSortingOrder;
            if (hydrantSr.sprite != null && hydrantSr.sprite.texture != null)
                hydrantSr.sprite.texture.filterMode = FilterMode.Point;
            float bottom = hydrantSr.bounds.min.y;
            hydrantGo.transform.position = new Vector3(HydrantX, seatY + (seatY - bottom), 0f);
            var hCol = hydrantGo.AddComponent<BoxCollider2D>();
            hCol.isTrigger = true;
            // Local size — world interact radius scales with HydrantScale.
            hCol.size = new Vector2(6.5f, 5.5f);
            hCol.offset = new Vector2(0f, 2.4f);
            hydrant = hydrantGo.AddComponent<HydrantInteractable>();
            hydrant.BindTruck(water);
            hydrant.SpanishLabels = true;
            hydrant.AllowInteract = false;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Hydrant spawn failed (continuing Build): " + e.Message);
        }

        // Class A fire far down the runway — walk time before engagement.
        var fireGo = new GameObject("Fire_ClassA");
        fireGo.transform.SetParent(transform, false);
        fireGo.transform.position = FireWorldPos;

        var barrel = CreateSprite("Barrel", Vector3.zero, new Vector3(1.55f, 1.7f, 1f),
            TutorialSpriteFactory.FireBarrel, Color.white);
        barrel.transform.SetParent(fireGo.transform, false);
        barrel.transform.localPosition = new Vector3(0f, 0f, 0f);
        barrel.GetComponent<SpriteRenderer>().sortingOrder = 7;

        var flame = CreateSprite("Flame", Vector3.zero, new Vector3(1.5f, 1.85f, 1f),
            TutorialSpriteFactory.Fire, Color.white);
        flame.transform.SetParent(fireGo.transform, false);
        flame.transform.localPosition = new Vector3(0.05f, 1.15f, 0f);
        var flameSr = flame.GetComponent<SpriteRenderer>();
        flameSr.sortingOrder = 9;
        flameSr.color = new Color(1f, 0.55f, 0.15f);

        var fCol = fireGo.AddComponent<BoxCollider2D>();
        fCol.isTrigger = true;
        fCol.size = new Vector2(1.4f, 2.4f);
        fCol.offset = new Vector2(0f, 0.7f);

        var fire = fireGo.AddComponent<FireSource>();
        var rootSr = fireGo.GetComponent<SpriteRenderer>();
        if (rootSr != null)
            rootSr.enabled = false;
        fire.BindFlameVisual(flame.transform, flameSr);
        fire.Configure(FireClass.A, 100f, "CLASE A", new Color(1f, 0.55f, 0.15f));
        fire.SetIntensity(100f);
        fire.ConfigureHazard(4.2f, 3.4f, 28f);
        fire.ConfigureRegen(12f, 0.85f);

        // Tutorial copy lives in TutorialDirector dialogue boxes — no floating world clutter.

        var player = CreateFirefighter(PlayerSpawn, water, hydrant);

        if (hydrant != null)
        {
            var hoseGo = new GameObject("HydrantSupplyHose");
            hoseGo.transform.SetParent(transform, false);
            hoseGo.AddComponent<HydrantHoseFollow>().Bind(hydrant.transform, player.transform, maxLen: 9.5f);
        }

        // O2: ~50% slower than prior Level1 baseline (0.35 / 4.5 / 1.25 → half drains).
        var oxygen = player.GetComponent<OxygenSystem>();
        oxygen.ConfigureRates(0.175f, 2.25f, 1.25f, 28f);
        oxygen.ResetOxygen(100f);

        // Distance ambient °C: corridor 20–30 with drift; Peligro >260°C (see HeatSystem).
        var heat = player.GetComponent<HeatSystem>();
        heat.ConfigureDistanceAmbient(20f, 30f, center: FireWorldPos.x, risePerSec: 95f, fallPerSec: 60f, permanentLose: true);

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
        cam.transform.position = new Vector3(PlayerSpawn.x + 1.5f, 2.3f, -10f);

        var follow = cam.GetComponent<CameraFollow2D>();
        if (follow == null)
            follow = cam.gameObject.AddComponent<CameraFollow2D>();
        follow.enabled = true;
        follow.SetOffset(new Vector3(1.2f, 1.35f, -10f));
        follow.SetTarget(player.transform);
        // Longer follow runway: spawn fringe → past Class A barrel.
        follow.SetBounds(CamBoundsMin, CamBoundsMax);

        // Fill is a camera child so it rides along with follow (does not overwrite cam position).
        var fillGo = new GameObject("ViewportFill");
        var fill = fillGo.AddComponent<CameraViewportFill>();
        fill.Bind(cam, EnvironmentArt.SkyFill);

        var hudGo = new GameObject("CombatHUD");
        hudGo.transform.SetParent(transform, false);
        var hud = hudGo.AddComponent<CombatHUD>();
        if (GetComponentInChildren<GamePauseMenu>(true) == null)
        {
            var pauseGo = new GameObject("PauseMenu");
            pauseGo.transform.SetParent(transform, false);
            pauseGo.AddComponent<GamePauseMenu>();
        }
        var combat = player.GetComponent<FirefighterCombatController>();
        combat.SetHoseAimEnabled(true);
        hud.Bind(combat, useSpanish: true);

        GameplaySfx.Ensure().Bind(combat);

        var fxGo = new GameObject("HeatAmbientFx");
        fxGo.transform.SetParent(transform, false);
        var fx = fxGo.AddComponent<HeatAmbientFx>();
        fx.Bind(combat);

        var directorGo = new GameObject("TutorialDirector");
        directorGo.transform.SetParent(transform, false);
        var director = directorGo.AddComponent<TutorialDirector>();
        director.Bind(combat, fire, hydrant);
    }

    void SpawnBeatrizTruckRepair()
    {
        var sprite = LoadBeatrizTruckRepairSprite();
        if (sprite == null)
        {
            Debug.LogWarning("[Redline] Beatriz truck-repair prop missing at Resources/Props/BeatrizTruckRepair");
            return;
        }

        var go = CreateSprite("BeatrizTruckRepair", new Vector3(BeatrizRepairX, GroundTopY, 0f),
            new Vector3(BeatrizRepairScale, BeatrizRepairScale, 1f), sprite, Color.white);
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sortingOrder = BeatrizRepairSortingOrder;
        if (sr.sprite != null && sr.sprite.texture != null)
            sr.sprite.texture.filterMode = FilterMode.Point;
        // Seat feet on ground (bottom pivot).
        float bottom = sr.bounds.min.y;
        var p = go.transform.position;
        go.transform.position = new Vector3(p.x, p.y + (GroundTopY - bottom), p.z);
    }

    static Sprite LoadBeatrizTruckRepairSprite()
    {
        var tex = Resources.Load<Texture2D>("Props/BeatrizTruckRepair");
        if (tex == null)
            return Resources.Load<Sprite>("Props/BeatrizTruckRepair");
        tex.filterMode = FilterMode.Point;
        // Bottom-center pivot so she stands on the Level 1 sidewalk by the truck.
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), 100f);
    }

    static Sprite LoadHydrantSpriteBottomPivot()
    {
        var tex = Resources.Load<Texture2D>("Props/Hidrante");
        if (tex == null)
        {
            var sp = Resources.Load<Sprite>("Props/Hidrante");
            return sp;
        }
        tex.filterMode = FilterMode.Point;
        // Bottom-center pivot. Crop pad only when readable — GetPixels32 on non-readable aborts Build.
        var rect = new Rect(0, 0, tex.width, tex.height);
        if (tex.isReadable)
        {
            try
            {
                int x0 = 0, y0 = 0, x1 = tex.width - 1, y1 = tex.height - 1;
                var px = tex.GetPixels32();
                int w = tex.width, h = tex.height;
                bool RowEmpty(int y)
                {
                    int row = y * w;
                    for (int x = 0; x < w; x++)
                        if (px[row + x].a > 8) return false;
                    return true;
                }
                bool ColEmpty(int x)
                {
                    for (int y = 0; y < h; y++)
                        if (px[y * w + x].a > 8) return false;
                    return true;
                }
                while (y0 < y1 && RowEmpty(y0)) y0++;
                while (y1 > y0 && RowEmpty(y1)) y1--;
                while (x0 < x1 && ColEmpty(x0)) x0++;
                while (x1 > x0 && ColEmpty(x1)) x1--;
                rect = new Rect(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
            }
            catch
            {
                rect = new Rect(0, 0, tex.width, tex.height);
            }
        }
        return Sprite.Create(tex, rect, new Vector2(0.5f, 0f), 64f);
    }

    void GetPlayBoundXs(out float left, out float right)
    {
        const float truckScale = 3f;
        float truckLeft = 1.0f - FireTruckPixelArt.WorldSize.x * truckScale * 0.5f;
        left = truckLeft - 1.6f;
        float fireRight = FireWorldPos.x + 2.6f;
        right = fireRight + 6.0f;
    }

    void GetArtSpan(out float cx, out float width, out float minX, out float maxX)
    {
        GetPlayBoundXs(out float boundL, out float boundR);
        minX = boundL - ArtPadBeyondBound;
        maxX = boundR + ArtPadBeyondBound;
        width = maxX - minX;
        cx = (minX + maxX) * 0.5f;
    }

    void BuildSolidGroundAndWalls()
    {
        GetArtSpan(out float artCx, out float artW, out _, out _);
        GetPlayBoundXs(out float boundL, out float boundR);

        // Continuous solid floor — tiled stone past PlayBounds for camera fringe.
        var ground = CreateSprite("Ground", new Vector3(artCx, GroundCenterY, 0f), Vector3.one,
            EnvironmentArt.StoneFloor, EnvironmentArt.GroundTint);
        var groundCol = ground.AddComponent<BoxCollider2D>();
        groundCol.size = new Vector2(artW, GroundHeight);
        var groundSr = ground.GetComponent<SpriteRenderer>();
        groundSr.drawMode = SpriteDrawMode.Tiled;
        groundSr.size = new Vector2(artW, GroundHeight);
        groundSr.sortingOrder = 0;
        if (groundSr.sprite != null && groundSr.sprite.texture != null)
        {
            groundSr.sprite.texture.filterMode = FilterMode.Point;
            groundSr.sprite.texture.wrapMode = TextureWrapMode.Repeat;
        }

        // Below-ground apron so looking down / wide aspect never shows blank white.
        var apron = CreateSprite("GroundApron", new Vector3(artCx, GroundCenterY - 2.2f, 0.2f),
            Vector3.one, EnvironmentArt.StoneFloor, new Color(0.55f, 0.56f, 0.58f, 1f));
        var apronSr = apron.GetComponent<SpriteRenderer>();
        apronSr.drawMode = SpriteDrawMode.Tiled;
        apronSr.size = new Vector2(artW + 8f, 4.5f);
        apronSr.sortingOrder = -1;

        // Invisible colliders at start/end of visible play.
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

    void BuildRoomBackground()
    {
        GetArtSpan(out float artCx, out float artW, out float artMin, out float artMax);

        // Far sky plane — covers past PlayBounds + camera fringe.
        float skyW = artW + 8f;
        float skyH = 16f;
        var skyBand = EnvironmentArt.SkyBand;
        var sky = CreateSprite("Sky", new Vector3(artCx, 4.5f, 2f), Vector3.one, skyBand, Color.white);
        var skySr = sky.GetComponent<SpriteRenderer>();
        skySr.sortingOrder = -25;
        var nb = skyBand.bounds.size;
        sky.transform.localScale = new Vector3(skyW / Mathf.Max(0.01f, nb.x), skyH / Mathf.Max(0.01f, nb.y), 1f);

        // Wall panels from left art fringe through past the right PlayBound.
        int panels = Mathf.CeilToInt((artMax - artMin) / 1.6f) + 1;
        for (int i = 0; i < panels; i++)
        {
            float x = artMin + i * 1.6f;
            var panel = CreateSprite($"Wall_{i}", new Vector3(x, 3.2f, 1f), new Vector3(1.6f, 7.2f, 1f),
                TutorialSpriteFactory.WallPanel, new Color(0.86f, 0.80f, 0.70f));
            var sr = panel.GetComponent<SpriteRenderer>();
            sr.sortingOrder = -5;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(1.6f, 7.2f);
            panel.transform.localScale = Vector3.one;
        }

        int windows = Mathf.Max(4, Mathf.CeilToInt((artMax - artMin) / 4.5f));
        for (int i = 0; i < windows; i++)
        {
            float x = artMin + 2f + i * 4.5f;
            if (x > artMax - 1f) break;
            var win = CreateSprite($"Window_{i}", new Vector3(x, 3.6f, 0.5f), new Vector3(1.4f, 1.4f, 1f),
                TutorialSpriteFactory.Window, Color.white);
            win.GetComponent<SpriteRenderer>().sortingOrder = -3;
        }

        // Floor shadow strip
        var shadow = CreateSprite("FloorShadow", new Vector3(artCx, GroundTopY + 0.15f, 0.5f),
            new Vector3(artW, 0.35f, 1f),
            GreyboxSpriteUtil.White, new Color(0.08f, 0.07f, 0.06f, 0.45f));
        shadow.GetComponent<SpriteRenderer>().sortingOrder = 1;

        // Ceiling beam
        CreateSprite("Ceiling", new Vector3(artCx, 6.2f, 1f), new Vector3(artW, 0.4f, 1f),
            GreyboxSpriteUtil.White, new Color(0.28f, 0.26f, 0.22f)).GetComponent<SpriteRenderer>().sortingOrder = -2;
    }

    GameObject CreateFirefighter(Vector3 position, TruckWaterSystem water, HydrantInteractable hydrant)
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

        // Elaborate olive procedural (polish/enlarge era 128×144 @ 46ppu). Body ≈ 1.15×2.85.
        float visScale = FirefighterPixelArt.RecommendedVisualScale;
        var bodySize = FirefighterPixelArt.BodyColliderSize;
        var col = root.AddComponent<CapsuleCollider2D>();
        col.direction = CapsuleDirection2D.Vertical;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = new Vector3(visScale, visScale, 1f);
        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = FirefighterPixelArt.HoseForward;
        sr.color = Color.white;
        sr.sortingOrder = PlayerSortingOrder; // behind hydrant (HydrantSortingOrder) when overlapping

        var movement = root.AddComponent<FirefighterController>();
        movement.SetVisual(visual.transform);
        movement.JumpEnabled = false;
        float bodyH = bodySize.y * visScale * 0.90f;
        float bodyW = bodySize.x * visScale * 0.85f;
        movement.ConfigureBodyCollider(bodyW, bodyH, bodyH * 0.5f);

        var equipment = root.AddComponent<EquipmentSystem>();
        equipment.AllowUse = false;
        equipment.AllowHotkeys = false;
        equipment.AllowedSelectMask = 0;
        equipment.SetUseSpaceToFire(true);
        equipment.ApplySpanishDisplayNames();
        var nozzle = root.AddComponent<NozzleSystem>();
        nozzle.SpanishLabels = true;
        nozzle.AllowModeToggle = false;
        root.AddComponent<OxygenSystem>();
        root.AddComponent<HeatSystem>();
        var combat = root.AddComponent<FirefighterCombatController>();
        combat.Bind(water, hydrant);
        combat.SetSpanishFeedback(true);
        combat.SetHoseAimEnabled(true);

        var visCtrl = visual.AddComponent<FirefighterVisualController>();
        visCtrl.Bind(movement, combat);

        var fall = root.AddComponent<FallRespawn2D>();
        fall.Configure(position, voidY: -6f);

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

    static TextMesh CreateWorldLabel(Transform parent, string text, Vector3 localPos, Color color,
        float characterSize = 0.13f, int fontSize = 48)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.characterSize = characterSize;
        tm.fontSize = fontSize;
        tm.color = color;
        return tm;
    }
}

