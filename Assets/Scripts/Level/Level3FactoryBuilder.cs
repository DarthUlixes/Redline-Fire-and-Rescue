using UnityEngine;

/// <summary>
/// Level 3 — fábrica: Class B charged at start, alternating A/B fires, denser obstacles,
/// 2 ground civilians + Class A boss, optional mid-level stairs with loseable civilian.
/// </summary>
public class Level3FactoryBuilder : MonoBehaviour
{
    const float DoorX = 42f;
    const float BossDoorX = 108f;
    // Fallback center; runtime art span is sized past PlayBounds (see GetArtSpan).
    const float GroundCenterX = 70f;
    const float GroundCenterY = -0.5f;
    const float GroundHeight = 1f;
    const float GroundTopY = 0f;
    /// <summary>Extra world units of wall/floor/sky past each PlayBound for camera fringe.</summary>
    const float ArtPadBeyondBound = 16f;
    const float MidFloorY = 5.2f;
    const float StairsUpX = 58f;
    const float StairsDownX = 78f;
    const float BossFireX = 128f;
    const float DresserTopY = 0.72f;

    static readonly Vector3 PlayerSpawn = new Vector3(2.2f, 0.02f, 0f);
    static readonly Vector3 TruckPos = new Vector3(0.6f, GroundTopY, 0f);
    static readonly Vector3 HydrantPos = new Vector3(13.2f, GroundTopY, 0f);

    [SerializeField] bool buildOnAwake = true;

    void Awake()
    {
        if (buildOnAwake) Build();
    }

    [ContextMenu("Build Level 3 Factory")]
    public void Build()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }

        EnsureClimbableTag();
        var interiorWalls = BuildBackdrop();
        BuildGround();
        BuildMidLevel();

        // Yard: more obstacles + alternating A/B fires. Class B starts charged.
        CreateShortDresserObstacle("Crate_YardA", 17.0f, axeHits: 2);
        CreateShortDresserObstacle("Crate_YardB", 21.5f, axeHits: 2);
        var fireA1 = CreateDresserFire("Fire_A1", 26.0f, FireClass.A, 48f, 0.72f, "CLASE A");
        CreateShortDresserObstacle("Crate_YardC", 31.0f, axeHits: 2);
        var fireB1 = CreateDresserFire("Fire_B1", 36.0f, FireClass.B, 55f, 0.74f, "CLASE B");
        CreateShortDresserObstacle("Crate_Porch", 40.0f, axeHits: 3);

        var door = CreateDoor(new Vector3(DoorX, 1.5f, 0f), fireA1, fireB1);
        door.SetLockedHint("PUERTA BLOQUEADA\nApaga los focos de la entrada");

        // Interior ground: denser crates + A/B + 2 required civilians.
        CreateShortDresserObstacle("Crate_HallA", 48.0f, axeHits: 2);
        CreateShortDresserObstacle("Crate_HallB", 52.5f, axeHits: 3);
        var fireA2 = CreateDresserFire("Fire_A2", 62.0f, FireClass.A, 70f, 0.78f, "CLASE A");
        CreateShortDresserObstacle("Crate_RoomA", 68.0f, axeHits: 2);

        // Distinct shirt colors per civilian (no repeats in Level 3).
        var shirtGround1 = new Color(0.78f, 0.22f, 0.20f); // rojo
        var shirtGround2 = new Color(0.22f, 0.48f, 0.82f); // azul
        var shirtUpstairs = new Color(0.22f, 0.62f, 0.38f); // verde

        var civ1 = CreateCivilian(new Vector3(72.5f, 0.05f, 0f), "Civilian_Ground1", shirtGround1);
        civ1.BindTruckTarget(new Vector3(TruckPos.x + 1.1f, 0.05f, 0f));

        CreateShortDresserObstacle("Crate_RoomB", 78.5f, axeHits: 3);
        var fireB2 = CreateDresserFire("Fire_B2", 84.0f, FireClass.B, 80f, 0.8f, "CLASE B");
        CreateShortDresserObstacle("Crate_BackA", 90.0f, axeHits: 2);
        CreateShortDresserObstacle("Crate_BackB", 94.5f, axeHits: 3);

        var civ2 = CreateCivilian(new Vector3(99.0f, 0.05f, 0f), "Civilian_Ground2", shirtGround2);
        civ2.BindTruckTarget(new Vector3(TruckPos.x + 2.0f, 0.05f, 0f));

        CreateShortDresserObstacle("Crate_PreBoss", 104.0f, axeHits: 3);

        // O2 tank +50 just before the up stairs.
        CreateOxygenTank(new Vector3(StairsUpX - 3.2f, GroundTopY + 0.35f, 0f), 50f);

        // Mid mezzanine: optional fire + obstacle + loseable civilian.
        // No dresser at the up-stair landing — it blocked the climb exit.
        var upstairsFire = CreateDresserFireAt("Fire_Upstairs", StairsUpX + 9.0f, MidFloorY + DresserTopY,
            FireClass.B, 60f, 0.75f, "CLASE B · MEZANINE");
        CreateShortDresserObstacleAt("Crate_MidB", StairsUpX + 13.5f, MidFloorY, axeHits: 3);

        var civUp = CreateCivilian(new Vector3(StairsUpX + 17.0f, MidFloorY + 0.05f, 0f), "Civilian_Upstairs", shirtUpstairs);
        civUp.BindTruckTarget(new Vector3(TruckPos.x + 2.8f, 0.05f, 0f));
        // ~95s to clear upstairs fire or the optional civ perishes.
        civUp.ConfigureOptionalThreat(upstairsFire, 95f);

        // Boss door — ground fires must be out (upstairs optional).
        var bossDoor = CreateDoor(new Vector3(BossDoorX, 1.5f, 0f), null);
        bossDoor.BindAll(fireA1, fireB1, fireA2, fireB2);
        bossDoor.SetLockedHint("PUERTA DEL JEFE\nApaga los focos del piso primero");

        // Class A boss (structural) — hose / Ext A. Sparks still threaten.
        var bossFire = CreateBossFireA("Fire_Boss", new Vector3(BossFireX, 1.55f, 0f), 220f, 2.2f, "CLASE A · JEFE");
        bossFire.ConfigureHazard(7.5f, 5.8f, 52f);
        bossFire.ConfigureRegen(10f, 0.6f);
        var sparkGo = new GameObject("SparkEmitter");
        sparkGo.transform.SetParent(bossFire.transform, false);
        sparkGo.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        sparkGo.AddComponent<SparkEmitter>().Bind(bossFire);

        var tintGo = new GameObject("InteriorWallFireTint");
        tintGo.transform.SetParent(transform, false);
        tintGo.AddComponent<InteriorWallFireTint>().Bind(interiorWalls, fireA2, fireB2, bossFire);

        var player = CreateFirefighter(PlayerSpawn);
        var oxygen = player.GetComponent<OxygenSystem>();
        oxygen.ConfigureRates(0.22f, 2.6f, 1.35f, 28f);
        oxygen.ResetOxygen(100f);
        var heat = player.GetComponent<HeatSystem>();
        heat.ConfigureDistanceAmbient(20f, 30f, center: BossFireX, risePerSec: 105f, fallPerSec: 55f, permanentLose: true);

        var cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            cam = camGo.AddComponent<Camera>();
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 5.6f;
        cam.backgroundColor = EnvironmentArt.SkyFill;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(PlayerSpawn.x + 2f, 2.5f, -10f);
        var follow = cam.GetComponent<CameraFollow2D>() ?? cam.gameObject.AddComponent<CameraFollow2D>();
        follow.enabled = true;
        follow.SetOffset(new Vector3(1.2f, 1.5f, -10f));
        follow.SetTarget(player.transform);
        // Camera max past boss fire so walk-around stays on-screen.
        follow.SetBounds(new Vector2(2.8f, 2.0f), new Vector2(BossFireX + 24f, MidFloorY + 4.5f));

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
        water.Configure(500f, 150f);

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

        var directorGo = new GameObject("Level3Director");
        directorGo.transform.SetParent(transform, false);
        directorGo.AddComponent<Level3Director>().Bind(
            combat, fireA1, fireB1, fireA2, fireB2, upstairsFire, bossFire,
            door, bossDoor, civ1, civ2, civUp);
    }

    void BuildMidLevel()
    {
        // Continuous one-way mezzanine (no vertical shaft poles).
        float midLeft = StairsUpX - 8f;
        float midRight = StairsDownX + 16f;
        float stairsDownX = StairsDownX + 4f;
        CreateOneWayMidFloor("MidFloor", midLeft, midRight);

        // Tread staircases only (old vertical Climbable poles removed).
        // Solid one-way treads + Climbable volume over the run → W/S up and down.
        BuildTreadStaircase("StairRun_Up", StairsUpX, riseRight: true);
        BuildTreadStaircase("StairRun_Down", stairsDownX, riseRight: false);
    }

    /// <summary>
    /// Side-view tread stairs: solid one-way steps + Climbable volume for W/S up &amp; down.
    /// </summary>
    void BuildTreadStaircase(string prefix, float anchorX, bool riseRight)
    {
        const int steps = 9;
        float stepH = MidFloorY / steps;
        float treadW = 0.95f;
        float dir = riseRight ? 1f : -1f;
        var treadColor = new Color(0.55f, 0.45f, 0.32f, 1f);
        var riserColor = new Color(0.38f, 0.3f, 0.22f, 1f);
        var railColor = new Color(0.62f, 0.62f, 0.66f, 1f);

        float xMin = float.MaxValue;
        float xMax = float.MinValue;
        var treadCols = new System.Collections.Generic.List<Collider2D>(steps);

        for (int i = 0; i < steps; i++)
        {
            float treadTop = (i + 1) * stepH;
            float treadCx = anchorX + dir * ((i + 0.5f) * treadW * 0.72f - 0.15f);
            float treadThick = Mathf.Max(0.16f, stepH * 0.32f);

            // Tread — one-way solid so you can land / pass from below while climbing.
            var tread = CreateSprite($"{prefix}_Tread_{i}",
                new Vector3(treadCx, treadTop - treadThick * 0.5f, 0.05f),
                Vector3.one, GreyboxSpriteUtil.White, treadColor);
            var treadSr = tread.GetComponent<SpriteRenderer>();
            treadSr.drawMode = SpriteDrawMode.Tiled;
            treadSr.size = new Vector2(treadW, treadThick);
            treadSr.sortingOrder = 4;
            var treadCol = tread.AddComponent<BoxCollider2D>();
            treadCol.size = new Vector2(treadW, treadThick);
            treadCol.usedByEffector = true;
            var treadFx = tread.AddComponent<PlatformEffector2D>();
            treadFx.useOneWay = true;
            treadFx.useOneWayGrouping = true;
            treadFx.surfaceArc = 170f;
            treadCols.Add(treadCol);

            xMin = Mathf.Min(xMin, treadCx - treadW * 0.5f);
            xMax = Mathf.Max(xMax, treadCx + treadW * 0.5f);

            // Riser (visual only).
            var riser = CreateSprite($"{prefix}_Riser_{i}",
                new Vector3(treadCx - dir * treadW * 0.38f, treadTop - stepH * 0.55f, 0.06f),
                Vector3.one, GreyboxSpriteUtil.White, riserColor);
            var riserSr = riser.GetComponent<SpriteRenderer>();
            riserSr.drawMode = SpriteDrawMode.Tiled;
            riserSr.size = new Vector2(0.12f, stepH * 0.85f);
            riserSr.sortingOrder = 3;
        }

        // Handrail along the run.
        float railX0 = anchorX - dir * 0.2f;
        float railX1 = anchorX + dir * ((steps - 0.2f) * treadW * 0.72f);
        float railCx = (railX0 + railX1) * 0.5f;
        float railW = Mathf.Abs(railX1 - railX0);
        var rail = CreateSprite($"{prefix}_Rail",
            new Vector3(railCx, MidFloorY * 0.55f + 0.9f, 0.04f),
            Vector3.one, GreyboxSpriteUtil.White, railColor);
        var railSr = rail.GetComponent<SpriteRenderer>();
        railSr.drawMode = SpriteDrawMode.Tiled;
        railSr.size = new Vector2(railW, 0.08f);
        rail.transform.rotation = Quaternion.Euler(0f, 0f, dir * Mathf.Rad2Deg * Mathf.Atan2(MidFloorY, railW));
        railSr.sortingOrder = 5;

        CreateSprite($"{prefix}_PostBot", new Vector3(railX0, 1.15f, 0.04f),
            new Vector3(0.12f, 2.2f, 1f), GreyboxSpriteUtil.White, railColor)
            .GetComponent<SpriteRenderer>().sortingOrder = 5;
        CreateSprite($"{prefix}_PostTop", new Vector3(railX1, MidFloorY + 0.85f, 0.04f),
            new Vector3(0.12f, 1.6f, 1f), GreyboxSpriteUtil.White, railColor)
            .GetComponent<SpriteRenderer>().sortingOrder = 5;

        // Extend past the top landing onto the mezzanine so S↓ grabs from the deck.
        const float topLandingExtend = 1.5f;
        if (riseRight) xMax += topLandingExtend;
        else xMin -= topLandingExtend;

        // Climbable volume covering the full stair run + top deck (W up / S down).
        // Tall enough that a standing capsule on MidFloor still overlaps.
        float climbW = Mathf.Max(2.8f, (xMax - xMin) + 0.8f);
        float climbH = MidFloorY + 2.6f;
        float climbCx = (xMin + xMax) * 0.5f;
        float climbCy = climbH * 0.5f - 0.05f;
        var climbGo = CreateClimbable($"{prefix}_Climb", new Vector3(climbCx, climbCy, 0f),
            new Vector2(climbW, climbH), new Color(0.78f, 0.55f, 0.2f, 0.12f));
        var stairPath = climbGo.AddComponent<StairRunClimb>();
        stairPath.Configure(anchorX, riseRight, steps, MidFloorY, treadW, GroundTopY);
        for (int i = 0; i < treadCols.Count; i++)
            stairPath.RegisterSolid(treadCols[i]);
    }

    void CreateOneWayMidFloor(string name, float x0, float x1)
    {
        float w = x1 - x0;
        if (w < 0.4f) return;
        float cx = (x0 + x1) * 0.5f;
        var mid = CreateSprite(name, new Vector3(cx, MidFloorY - 0.25f, 0f), Vector3.one,
            EnvironmentArt.StoneFloor, new Color(0.72f, 0.7f, 0.68f, 1f));
        var midCol = mid.AddComponent<BoxCollider2D>();
        midCol.size = new Vector2(w, 0.5f);
        midCol.usedByEffector = true;
        var effector = mid.AddComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.useOneWayGrouping = true;
        effector.surfaceArc = 170f;
        effector.useSideFriction = false;
        effector.useSideBounce = false;
        var midSr = mid.GetComponent<SpriteRenderer>();
        midSr.drawMode = SpriteDrawMode.Tiled;
        midSr.size = new Vector2(w, 0.5f);
        midSr.sortingOrder = 1;
    }

    void GetPlayBoundXs(out float left, out float right)
    {
        const float truckScale = 2.2f;
        const float bossScale = 2.2f;
        float truckLeft = TruckPos.x - FireTruckPixelArt.WorldSize.x * truckScale * 0.5f;
        left = truckLeft - 1.6f;
        float fireRight = BossFireX + 1.2f * bossScale * 0.5f + 1.0f;
        right = fireRight + 18.0f;
    }

    void GetArtSpan(out float cx, out float width, out float minX, out float maxX)
    {
        GetPlayBoundXs(out float boundL, out float boundR);
        minX = boundL - ArtPadBeyondBound;
        maxX = boundR + ArtPadBeyondBound;
        width = maxX - minX;
        cx = (minX + maxX) * 0.5f;
    }

    SpriteRenderer[] BuildBackdrop()
    {
        GetArtSpan(out float artCx, out float artW, out _, out float artMax);

        float skyW = artW + 8f;
        float skyH = 20f;
        var skyBand = EnvironmentArt.SkyBand;
        var sky = CreateSprite("Sky", new Vector3(artCx, 5.5f, 2f), Vector3.one, skyBand, Color.white);
        var skySr = sky.GetComponent<SpriteRenderer>();
        skySr.sortingOrder = -25;
        var nb = skyBand.bounds.size;
        sky.transform.localScale = new Vector3(skyW / Mathf.Max(0.01f, nb.x), skyH / Mathf.Max(0.01f, nb.y), 1f);

        float interiorStart = DoorX - 0.4f;
        float interiorEnd = artMax;
        int panels = Mathf.CeilToInt((interiorEnd - interiorStart) / 1.6f) + 1;
        var walls = new SpriteRenderer[panels];
        // Industrial factory tint (cooler / greyer than house).
        var litStart = new Color(0.92f, 0.78f, 0.7f, 1f);
        for (int i = 0; i < panels; i++)
        {
            float x = interiorStart + i * 1.6f;
            var panel = CreateSprite($"Wall_{i}", new Vector3(x, 3.6f, 1f), Vector3.one,
                TutorialSpriteFactory.WallPanel, litStart);
            var sr = panel.GetComponent<SpriteRenderer>();
            sr.sortingOrder = -5;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(1.6f, 9.5f);
            walls[i] = sr;
        }

        var facade = CreateSprite("FactoryFacade", new Vector3(DoorX + 0.2f, 3.8f, 1.2f), Vector3.one,
            GreyboxSpriteUtil.White, new Color(0.38f, 0.4f, 0.42f, 0.9f));
        var facadeSr = facade.GetComponent<SpriteRenderer>();
        facadeSr.drawMode = SpriteDrawMode.Tiled;
        facadeSr.size = new Vector2(1.4f, 8.5f);
        facadeSr.sortingOrder = -4;
        return walls;
    }

    void BuildGround()
    {
        GetArtSpan(out float artCx, out float artW, out _, out _);
        GetPlayBoundXs(out float boundL, out float boundR);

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
            Vector3.one, EnvironmentArt.StoneFloor, new Color(0.5f, 0.5f, 0.52f, 1f));
        var apronSr = apron.GetComponent<SpriteRenderer>();
        apronSr.drawMode = SpriteDrawMode.Tiled;
        apronSr.size = new Vector2(artW + 8f, 4.5f);
        apronSr.sortingOrder = -1;

        CreateInvisiblePlayBound("PlayBound_L", boundL, MidFloorY + 10f);
        CreateInvisiblePlayBound("PlayBound_R", boundR, MidFloorY + 10f);
    }

    void CreateInvisiblePlayBound(string name, float worldX, float height)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(worldX, height * 0.45f, 0f);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.4f, height);
    }

    GameObject CreateClimbable(string name, Vector3 position, Vector2 size, Color color)
    {
        var go = CreateSprite(name, position, Vector3.one, GreyboxSpriteUtil.White, color);
        go.tag = "Climbable";
        // Wider than the visual so grab is forgiving (matches greybox ladder feel).
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(Mathf.Max(2.2f, size.x), size.y);
        var sr = go.GetComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Tiled;
        // Invisible climb volume — tread mesh is the visual.
        sr.size = new Vector2(0.05f, 0.05f);
        sr.sortingOrder = 1;
        sr.color = new Color(color.r, color.g, color.b, 0f);

        var tip = new GameObject("ClimbTip");
        tip.transform.SetParent(go.transform, false);
        tip.transform.localPosition = new Vector3(0f, -size.y * 0.42f + 1.15f, 0f);
        var tm = tip.AddComponent<TextMesh>();
        tm.anchor = TextAnchor.LowerCenter;
        tm.alignment = TextAlignment.Center;
        tm.characterSize = 0.08f;
        tm.fontSize = 28;
        tm.color = new Color(0.95f, 0.85f, 0.35f);
        tm.text = "ESCALERAS\n[W]↑ [S]↓";
        var mr = tip.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 18;
        tip.AddComponent<ClimbPromptWorldTip>().Bind(tm);
        return go;
    }

    GameObject CreateOxygenTank(Vector3 pos, float amount)
    {
        var go = CreateSprite("O2_Tank", pos, new Vector3(0.85f, 1.15f, 1f),
            GreyboxSpriteUtil.White, new Color(0.25f, 0.55f, 0.85f, 1f));
        go.GetComponent<SpriteRenderer>().sortingOrder = 10;

        var cap = CreateSprite("O2_Cap", new Vector3(0f, 0.62f, -0.01f), new Vector3(0.35f, 0.22f, 1f),
            GreyboxSpriteUtil.White, new Color(0.75f, 0.78f, 0.82f, 1f));
        cap.transform.SetParent(go.transform, false);
        cap.GetComponent<SpriteRenderer>().sortingOrder = 11;

        var stripe = CreateSprite("O2_Stripe", new Vector3(0f, 0.05f, -0.01f), new Vector3(0.95f, 0.12f, 1f),
            GreyboxSpriteUtil.White, new Color(0.95f, 0.95f, 1f, 0.9f));
        stripe.transform.SetParent(go.transform, false);
        stripe.GetComponent<SpriteRenderer>().sortingOrder = 11;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.4f, 1.8f);
        col.offset = new Vector2(0f, 0.45f);
        go.AddComponent<OxygenPickup>().Configure(amount, $"TANQUE O2 +{amount:0}");
        return go;
    }

    GameObject CreateShortDresserObstacle(string name, float x, int axeHits = 2)
    {
        return CreateShortDresserObstacleAt(name, x, GroundTopY, axeHits);
    }

    GameObject CreateShortDresserObstacleAt(string name, float x, float floorY, int axeHits = 2)
    {
        var dresser = BuildShortDresserVisual(name, x, floorY, solidBlocker: true);
        dresser.AddComponent<DestructibleObstacle>().Configure(axeHits, spacePromptInLabel: false, announceBreak: false);
        return dresser;
    }

    GameObject BuildShortDresserVisual(string name, float x, float floorY, bool solidBlocker)
    {
        var size = new Vector2(1.9f, 0.7f);
        var go = CreateSprite(name, new Vector3(x, floorY + size.y * 0.5f, 0f), Vector3.one,
            GreyboxSpriteUtil.White, new Color(0.42f, 0.36f, 0.28f));
        if (solidBlocker)
        {
            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }
        var sr = go.GetComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = size;
        sr.sortingOrder = 6;

        var line = CreateSprite(name + "_Band", new Vector3(0f, size.y * 0.05f, -0.01f), Vector3.one,
            GreyboxSpriteUtil.White, new Color(0.25f, 0.22f, 0.18f, 0.9f));
        line.transform.SetParent(go.transform, false);
        var lineSr = line.GetComponent<SpriteRenderer>();
        lineSr.drawMode = SpriteDrawMode.Tiled;
        lineSr.size = new Vector2(1.5f, 0.06f);
        lineSr.sortingOrder = 7;
        return go;
    }

    HydrantInteractable CreateHydrant(Vector3 seatPos, TruckWaterSystem water)
    {
        var go = CreateSprite("Hydrant", seatPos, new Vector3(1.15f, 1.15f, 1f),
            TutorialSpriteFactory.Hydrant, Color.white);
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sortingOrder = 7;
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

    FireSource CreateDresserFire(string name, float x, FireClass cls, float hp, float scale, string label)
    {
        return CreateDresserFireAt(name, x, DresserTopY, cls, hp, scale, label);
    }

    FireSource CreateDresserFireAt(string name, float x, float fireY, FireClass cls, float hp, float scale, string label)
    {
        float floorY = fireY - DresserTopY;
        BuildShortDresserVisual(name + "_Prop", x, floorY, solidBlocker: false);

        var fireGo = new GameObject(name);
        fireGo.transform.SetParent(transform, false);
        fireGo.transform.position = new Vector3(x, fireY, 0f);

        Color flameColor = cls == FireClass.B
            ? new Color(1f, 0.35f, 0.08f)
            : new Color(1f, 0.5f, 0.12f);

        var flame = CreateSprite("Flame", new Vector3(0.02f, 0.35f * scale, 0f),
            new Vector3(0.95f * scale, 0.9f * scale, 1f), TutorialSpriteFactory.Fire, Color.white);
        flame.transform.SetParent(fireGo.transform, false);
        var flameSr = flame.GetComponent<SpriteRenderer>();
        flameSr.sortingOrder = 9;
        flameSr.color = flameColor;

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
        fire.Configure(cls, hp, label, flameColor);
        fire.SetIntensity(hp);
        fire.ConfigureHazard(2.8f * scale, 2.2f * scale, cls == FireClass.B ? 22f : 18f);
        fire.ConfigureRegen(8f, 0.85f);
        return fire;
    }

    FireSource CreateFire(string name, Vector3 pos, float hp, float scale, string label, FireClass cls, Color color)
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
        flameSr.color = color;

        var fCol = fireGo.AddComponent<BoxCollider2D>();
        fCol.isTrigger = true;
        fCol.size = new Vector2(1.2f * scale, 2.2f * scale);
        fCol.offset = new Vector2(0f, 0.6f * scale);

        var fire = fireGo.AddComponent<FireSource>();
        fire.BindFlameVisual(flame.transform, flameSr);
        fire.Configure(cls, hp, label, color);
        fire.SetIntensity(hp);
        fire.ConfigureHazard(3.6f * scale, 2.8f * scale, 24f);
        fire.ConfigureRegen(10f, 0.8f);
        return fire;
    }

    FireSource CreateBossFireA(string name, Vector3 pos, float hp, float scale, string label)
    {
        var fire = CreateFire(name, pos, hp, scale, label, FireClass.A, new Color(1f, 0.42f, 0.1f));
        var flame = fire.transform.Find("Flame");
        if (flame != null)
        {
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
        Vector2 a = new Vector2(0.12f * size, 0.12f * size);
        Vector2 b = new Vector2(0.88f * size, 0.12f * size);
        Vector2 c = new Vector2(0.5f * size, 0.90f * size);
        float round = size * 0.11f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            float d = SignedDistTriangle(p, a, b, c);
            tex.SetPixel(x, y, d <= round * 0.35f ? black : clear);
        }
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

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

    FireGateDoor CreateDoor(Vector3 pos, params FireSource[] required)
    {
        var go = CreateSprite("Door", pos, Vector3.one, GreyboxSpriteUtil.White, new Color(0.35f, 0.32f, 0.28f));
        var sr = go.GetComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(0.85f, 3.2f);
        sr.sortingOrder = 8;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.85f, 3.2f);
        var door = go.AddComponent<FireGateDoor>();
        if (required != null && required.Length == 1 && required[0] != null)
            door.Bind(required[0]);
        else if (required != null && required.Length > 1)
            door.BindAll(required);
        return door;
    }

    CivilianRescue CreateCivilian(Vector3 pos, string name, Color shirtColor)
    {
        var root = new GameObject(name);
        root.transform.SetParent(transform, false);
        root.transform.position = pos;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = Vector3.zero;
        float s = FirefighterPixelArt.RecommendedVisualScale * 1.05f;
        visual.transform.localScale = new Vector3(s, s, 1f);

        Transform Part(string partName, Vector3 local, Vector3 scale, Color color, int order)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(visual.transform, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GreyboxSpriteUtil.White;
            sr.color = color;
            sr.sortingOrder = order;
            return go.transform;
        }

        // Shirt highlight = slightly brighter variant of the unique shirt color.
        var shirtHi = Color.Lerp(shirtColor, Color.white, 0.22f);

        // sortingOrder above firefighter visual (10) so civs don't z-fight through the player.
        var shoeL = Part("ShoeL", new Vector3(-0.18f, 0.1f, 0f), new Vector3(0.34f, 0.16f, 1f), new Color(0.12f, 0.1f, 0.1f), 20);
        var shoeR = Part("ShoeR", new Vector3(0.18f, 0.1f, 0f), new Vector3(0.34f, 0.16f, 1f), new Color(0.12f, 0.1f, 0.1f), 20);
        var legL = Part("LegL", new Vector3(-0.15f, 0.55f, 0f), new Vector3(0.26f, 0.85f, 1f), new Color(0.2f, 0.22f, 0.28f), 21);
        var legR = Part("LegR", new Vector3(0.15f, 0.55f, 0f), new Vector3(0.26f, 0.85f, 1f), new Color(0.18f, 0.2f, 0.26f), 21);
        Part("Torso", new Vector3(0f, 1.45f, 0f), new Vector3(0.78f, 1.05f, 1f), shirtColor, 22);
        Part("ShirtHi", new Vector3(-0.12f, 1.55f, 0f), new Vector3(0.22f, 0.7f, 1f), shirtHi, 23);
        Part("ArmL", new Vector3(-0.52f, 1.4f, 0f), new Vector3(0.2f, 0.75f, 1f), new Color(0.92f, 0.74f, 0.58f), 21);
        Part("ArmR", new Vector3(0.52f, 1.4f, 0f), new Vector3(0.2f, 0.75f, 1f), new Color(0.9f, 0.72f, 0.56f), 24);
        Part("Head", new Vector3(0f, 2.25f, 0f), new Vector3(0.55f, 0.55f, 1f), new Color(0.94f, 0.78f, 0.62f), 26);
        Part("Hair", new Vector3(0f, 2.52f, 0f), new Vector3(0.6f, 0.28f, 1f), new Color(0.18f, 0.12f, 0.08f), 27);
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
        // Space = tool; tread stairs climb with W (up) / S (down).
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
                equipment.Tools[i].infiniteWhileSupplied = true;
                equipment.Tools[i].maxCharge = 100f;
                equipment.Tools[i].charge = 100f;
            }
            else if (equipment.Tools[i].kind == ToolKind.ExtA)
            {
                equipment.Tools[i].maxCharge = 200f;
                equipment.Tools[i].charge = 140f;
            }
            else if (equipment.Tools[i].kind == ToolKind.ExtC)
            {
                // Level 3 starts with Class B charged (no boss-room pickup gate).
                equipment.Tools[i].maxCharge = 500f;
                equipment.Tools[i].charge = 500f;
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

    static void EnsureClimbableTag()
    {
        try { GameObject.FindGameObjectsWithTag("Climbable"); }
        catch (UnityException)
        {
            Debug.LogError("[Redline] Tag 'Climbable' missing — mid-level stairs will not climb.");
        }
    }
}
