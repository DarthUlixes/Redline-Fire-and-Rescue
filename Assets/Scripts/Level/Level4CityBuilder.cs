using UnityEngine;

/// <summary>
/// RFR-57 secret city — La Balada de Beatriz.
/// Wide runway spacing; menu traffic cars; mid bus + Virgilio’s cafeteria end boss;
/// Beatriz open face matching Level 1 repair NPC.
/// </summary>
public class Level4CityBuilder : MonoBehaviour
{
    public const string DisplayName = "La Balada de Beatriz";

    // Match Level3FactoryBuilder proportions.
    const float GroundCenterY = -0.5f;
    const float GroundHeight = 1f;
    const float GroundTopY = 0f;
    const float ArtPadBeyondBound = 16f;
    const float BridgeLow = 5.2f;   // same as L3 MidFloorY
    const float BridgeHigh = 7.0f;  // second mezzanine (kept within L3 cam framing)
    const float BossMidX = 175f;
    const float BossEndX = 310f;
    const float PropTopY = 0.72f;   // same as L3 DresserTopY
    const float TruckScale = 2.2f;
    /// <summary>Same uniform scale as MainMenuStationBackdrop traffic cars.</summary>
    const float TrafficCarScale = 3.45f;
    /// <summary>Playable Beatriz slightly smaller than Dante (1.22).</summary>
    const float BeatrizVisualScale = 1.05f;
    const float BusScale = 3f; // 3× prior bus footprint

    static readonly Vector3 PlayerSpawn = new Vector3(2.2f, 0.02f, 0f);
    static readonly Vector3 TruckPos = new Vector3(0.6f, GroundTopY, 0f);
    static readonly Vector3 HydrantStart = new Vector3(13.2f, GroundTopY, 0f);
    static readonly Vector3 HydrantMid = new Vector3(190f, GroundTopY, 0f);

    static readonly Color SkyPurple = new Color(0.18f, 0.08f, 0.28f, 1f);
    static readonly Color FarBuilding = new Color(0.28f, 0.14f, 0.38f, 0.85f);
    static readonly Color SteelMesh = new Color(0.42f, 0.38f, 0.48f, 1f);
    static readonly Color PalmGreen = new Color(0.22f, 0.48f, 0.28f, 1f);
    static readonly Color PalmTrunk = new Color(0.42f, 0.28f, 0.16f, 1f);
    static readonly Color AccentOrange = new Color(0.95f, 0.45f, 0.18f, 1f);
    static readonly Color FlameA = new Color(1f, 0.48f, 0.14f);
    static readonly Color FlameB = new Color(0.85f, 0.28f, 0.95f);
    static readonly Color BusBody = new Color(0.55f, 0.22f, 0.55f, 1f);
    static readonly Color DinerChrome = new Color(0.72f, 0.74f, 0.78f, 1f);
    static readonly Color DinerRed = new Color(0.82f, 0.14f, 0.16f, 1f);
    static readonly Color DinerNeon = new Color(1f, 0.35f, 0.55f, 1f);
    static readonly Color[] TrafficTints =
    {
        new Color(0.85f, 0.18f, 0.16f),
        new Color(0.20f, 0.42f, 0.82f),
        new Color(0.95f, 0.78f, 0.18f),
        new Color(0.22f, 0.62f, 0.32f),
        new Color(0.92f, 0.92f, 0.94f),
        new Color(0.95f, 0.48f, 0.12f),
        new Color(0.45f, 0.22f, 0.62f),
        new Color(0.35f, 0.38f, 0.42f),
    };

    const float EarlyCivSeconds = 140f;
    const float LateCivSeconds = 240f;

    [SerializeField] bool buildOnAwake = true;

    void Awake()
    {
        if (buildOnAwake) Build();
    }

    [ContextMenu("Build Level 4 Secret City")]
    public void Build()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }

        seatJobs.Clear();
        EnsureClimbableTag();
        BuildBackdrop();
        BuildGround();
        BuildPedestrianBridges();

        // Extra-wide gaps (~28–36u). Class A = trees, Class B = menu traffic cars.
        // Bridge props/civs MUST sit on an actual deck span (no mid-air gaps).
        var f0 = CreateTreeFire("Fire_Tree1", 28f, 55f);
        var f1 = CreateCarFire("Fire_Car1", 58f, 58f);
        var f2 = CreateTreeFire("Fire_Tree2", 90f, 60f);
        var f3 = CreateCarFire("Fire_Car2", 122f, 62f);
        var f4 = CreateTreeFire("Fire_Tree3", 154f, 64f);
        var f5 = CreateCarFire("Fire_Car3", 210f, 66f);
        var f6 = CreateTreeFireAt("Fire_TreeBridge", 105f, BridgeLow, 62f);       // Bridge_L1 75–120
        var f7 = CreateCarFireAt("Fire_CarBridge", 250f, BridgeLow, 68f);        // Bridge_L3 235–280
        var f8 = CreateTreeFire("Fire_Tree4", 260f, 70f);
        var f9 = CreateCarFire("Fire_Car4", 285f, 72f);

        // Mid boss = 3× Class A bus on Bridge_L2; end boss = Virgilio’s cafeteria (ground)
        var bossA = CreateBusBoss("Fire_BossBusA", BossMidX, BridgeLow,
            FireClass.A, 240f, "CLASE A · AUTOBÚS", FlameA);
        bossA.ConfigureHazard(10f, 7.5f, 50f);
        bossA.ConfigureRegen(9f, 0.55f);
        var sparkA = new GameObject("SparkEmitter_A");
        sparkA.transform.SetParent(bossA.transform, false);
        sparkA.transform.localPosition = new Vector3(0f, 1.4f * BusScale, 0f);
        sparkA.AddComponent<SparkEmitter>().Bind(bossA);

        var bossB = CreateVirgilioCafeteriaBoss("Fire_BossVirgilio", BossEndX, GroundTopY,
            FireClass.B, 250f, "CLASE B · VIRGILIO'S", FlameB);
        bossB.ConfigureHazard(8.0f, 6.2f, 52f);
        bossB.ConfigureRegen(9f, 0.55f);
        var sparkB = new GameObject("SparkEmitter_B");
        sparkB.transform.SetParent(bossB.transform, false);
        sparkB.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        sparkB.AddComponent<SparkEmitter>().Bind(bossB);

        FireSource[] allFires =
        {
            f0, f1, f2, f3, f4, f5, f6, f7, f8, f9, bossA, bossB
        };

        // 8 civilians — feet on deck/ground (bridge Xs only where decks exist)
        SpawnCiv("Civ_E1", 50f, GroundTopY, f1, EarlyCivSeconds);
        SpawnCiv("Civ_E2", 100f, GroundTopY, f3, EarlyCivSeconds);
        SpawnCiv("Civ_E3", 110f, BridgeLow, f6, EarlyCivSeconds);   // Bridge_L1
        SpawnCiv("Civ_E4", 165f, GroundTopY, f5, EarlyCivSeconds);
        SpawnCiv("Civ_L1", 245f, BridgeLow, f7, LateCivSeconds);    // Bridge_L3 (was 220 gap → air)
        SpawnCiv("Civ_L2", 250f, GroundTopY, f8, LateCivSeconds);
        SpawnCiv("Civ_L3", 275f, BridgeHigh, f9, LateCivSeconds);   // Bridge_H1 255–295
        SpawnCiv("Civ_L4", 295f, GroundTopY, bossB, LateCivSeconds);

        // Final pass: seat every civ + every fire prop bottom onto its deck.
        GroundSeatEverything();
        if (Application.isPlaying)
            StartCoroutine(GroundSeatEverythingNextFrames());

        CreateOxygenTank(new Vector3(40f, GroundTopY + 0.35f, 0f), 50f);
        CreateOxygenTank(new Vector3(160f, GroundTopY + 0.35f, 0f), 50f);
        CreateOxygenTank(new Vector3(270f, GroundTopY + 0.35f, 0f), 50f);

        var player = CreateBeatrizFirefighter(PlayerSpawn);
        var oxygen = player.GetComponent<OxygenSystem>();
        oxygen.ConfigureRates(0.22f, 2.6f, 1.35f, 28f);
        oxygen.ResetOxygen(100f);
        var heat = player.GetComponent<HeatSystem>();
        heat.ConfigureDistanceAmbient(20f, 30f, center: BossMidX, risePerSec: 105f, fallPerSec: 55f, permanentLose: true);
        heat.SetSuitRegenEnabled(false); // No Traje regen

        var dante = CreateDanteFlee(new Vector3(PlayerSpawn.x + 1.4f, PlayerSpawn.y, 0f));

        var cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            cam = camGo.AddComponent<Camera>();
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 5.6f; // L1–L3 parity
        cam.backgroundColor = SkyPurple;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(PlayerSpawn.x + 2f, 2.5f, -10f);
        var follow = cam.GetComponent<CameraFollow2D>() ?? cam.gameObject.AddComponent<CameraFollow2D>();
        follow.enabled = true;
        follow.SetOffset(new Vector3(1.2f, 1.5f, -10f));
        follow.SetTarget(player.transform);
        follow.SetBounds(new Vector2(2.8f, 2.0f), new Vector2(BossEndX + 24f, BridgeHigh + 4.5f));

        var fillGo = new GameObject("ViewportFill");
        fillGo.transform.SetParent(transform, false);
        fillGo.AddComponent<CameraViewportFill>().Bind(cam, SkyPurple);

        var combat = player.GetComponent<FirefighterCombatController>();
        var truckGo = CreateSprite("SupplyTruck", TruckPos, new Vector3(TruckScale, TruckScale, 1f),
            FireTruckPixelArt.Side, Color.white);
        truckGo.GetComponent<SpriteRenderer>().sortingOrder = 3;
        FireTruckPixelArt.SeatOnGround(truckGo.transform, GroundTopY);
        AttachTruckLightsOn(truckGo);
        var truckCol = truckGo.AddComponent<BoxCollider2D>();
        truckCol.isTrigger = true;
        truckCol.size = new Vector2(2.0f, 1.6f);
        truckCol.offset = new Vector2(0f, 0.9f);
        var water = truckGo.AddComponent<TruckWaterSystem>();
        water.Configure(500f, 150f); // match L3 tank

        var hydrant0 = CreateHydrant(HydrantStart, water);
        CreateHydrant(HydrantMid, water);
        combat.Bind(water, hydrant0);
        player.AddComponent<NearestHydrantBinder>().Bind(combat, water);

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

        Level4BaladaBgm.Ensure(transform);

        var directorGo = new GameObject("Level4CityDirector");
        directorGo.transform.SetParent(transform, false);
        directorGo.AddComponent<Level4CityDirector>().Bind(combat, allFires, dante);
    }

    void BuildPedestrianBridges()
    {
        // Low mezzanines — short decks with long gaps between sections
        CreateOneWayBridge("Bridge_L1", 75f, 120f, BridgeLow);
        CreateOneWayBridge("Bridge_L2", 155f, 200f, BridgeLow);
        CreateOneWayBridge("Bridge_L3", 235f, 280f, BridgeLow);
        // High mezzanine over late route
        CreateOneWayBridge("Bridge_H1", 255f, 295f, BridgeHigh);

        BuildTreadStaircase("Stairs_L1_Up", 77f, true, BridgeLow);
        BuildTreadStaircase("Stairs_L1_Down", 118f, false, BridgeLow);
        BuildTreadStaircase("Stairs_L2_Up", 157f, true, BridgeLow);
        BuildTreadStaircase("Stairs_L2_Down", 198f, false, BridgeLow);
        BuildTreadStaircase("Stairs_L3_Up", 237f, true, BridgeLow);
        BuildTreadStaircase("Stairs_L3_Down", 278f, false, BridgeLow);
        BuildTreadStaircaseBetween("Stairs_H_Up", 258f, true, BridgeLow, BridgeHigh);
        BuildTreadStaircase("Stairs_H_Down", 293f, false, BridgeHigh);
    }

    void CreateOneWayBridge(string name, float x0, float x1, float deckY)
    {
        float w = x1 - x0;
        float cx = (x0 + x1) * 0.5f;
        var mid = CreateSprite(name, new Vector3(cx, deckY - 0.25f, 0f), Vector3.one,
            EnvironmentArt.StoneFloor, new Color(0.45f, 0.28f, 0.55f, 1f));
        var midCol = mid.AddComponent<BoxCollider2D>();
        midCol.size = new Vector2(w, 0.5f);
        midCol.usedByEffector = true;
        var effector = mid.AddComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.useOneWayGrouping = true;
        effector.surfaceArc = 170f;
        var midSr = mid.GetComponent<SpriteRenderer>();
        midSr.drawMode = SpriteDrawMode.Tiled;
        midSr.size = new Vector2(w, 0.5f);
        midSr.sortingOrder = 1;

        var rail = CreateSprite(name + "_Rail", new Vector3(cx, deckY + 0.55f, 0.02f), Vector3.one,
            GreyboxSpriteUtil.White, AccentOrange);
        var railSr = rail.GetComponent<SpriteRenderer>();
        railSr.drawMode = SpriteDrawMode.Tiled;
        railSr.size = new Vector2(w, 0.08f);
        railSr.sortingOrder = 5;
    }

    void BuildTreadStaircase(string prefix, float anchorX, bool riseRight, float deckY)
    {
        BuildTreadStaircaseBetween(prefix, anchorX, riseRight, GroundTopY, deckY);
    }

    void BuildTreadStaircaseBetween(string prefix, float anchorX, bool riseRight, float fromY, float toY)
    {
        const int steps = 9;
        float rise = Mathf.Max(0.5f, toY - fromY);
        float stepH = rise / steps;
        float treadW = 0.95f;
        float dir = riseRight ? 1f : -1f;
        float x = anchorX;
        float y = fromY;
        var treadCols = new System.Collections.Generic.List<Collider2D>();
        float xMin = x, xMax = x;
        for (int i = 0; i < steps; i++)
        {
            float cx = x + dir * treadW * 0.5f;
            float cy = y + stepH * 0.5f;
            var tread = CreateSprite($"{prefix}_Tread{i}", new Vector3(cx, cy, 0f), Vector3.one,
                GreyboxSpriteUtil.White, new Color(0.55f, 0.32f, 0.22f));
            var col = tread.AddComponent<BoxCollider2D>();
            col.size = new Vector2(treadW, stepH * 0.85f);
            col.usedByEffector = true;
            var eff = tread.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
            tread.GetComponent<SpriteRenderer>().sortingOrder = 4;
            treadCols.Add(col);
            xMin = Mathf.Min(xMin, cx - treadW);
            xMax = Mathf.Max(xMax, cx + treadW);
            x += dir * treadW * 0.85f;
            y += stepH;
        }
        const float topLandingExtend = 1.5f;
        if (riseRight) xMax += topLandingExtend;
        else xMin -= topLandingExtend;

        float climbW = Mathf.Max(2.8f, (xMax - xMin) + 0.8f);
        float climbH = toY + 2.6f;
        float climbCx = (xMin + xMax) * 0.5f;
        float climbCy = climbH * 0.5f - 0.05f;
        var climbGo = CreateClimbable($"{prefix}_Climb", new Vector3(climbCx, climbCy, 0f),
            new Vector2(climbW, climbH), new Color(0.78f, 0.55f, 0.2f, 0.12f));
        var stairPath = climbGo.AddComponent<StairRunClimb>();
        stairPath.Configure(anchorX, riseRight, steps, toY, treadW, fromY);
        for (int i = 0; i < treadCols.Count; i++)
            stairPath.RegisterSolid(treadCols[i]);
    }

    void GetPlayBoundXs(out float left, out float right)
    {
        float truckLeft = TruckPos.x - FireTruckPixelArt.WorldSize.x * TruckScale * 0.5f;
        left = truckLeft - 1.6f;
        right = BossEndX + 20f;
    }

    void GetArtSpan(out float cx, out float width, out float minX, out float maxX)
    {
        GetPlayBoundXs(out float boundL, out float boundR);
        minX = boundL - ArtPadBeyondBound;
        maxX = boundR + ArtPadBeyondBound;
        width = maxX - minX;
        cx = (minX + maxX) * 0.5f;
    }

    void BuildBackdrop()
    {
        GetArtSpan(out float artCx, out float artW, out float artMin, out float artMax);

        var sky = CreateSprite("Sky", new Vector3(artCx, 5.5f, 2f), new Vector3(artW + 10f, 18f, 1f),
            GreyboxSpriteUtil.White, SkyPurple);
        sky.GetComponent<SpriteRenderer>().sortingOrder = -30;

        // Distant skyline — soft purple silhouettes
        float farX = artMin + 2f;
        int farI = 0;
        while (farX < artMax - 2f)
        {
            float bw = Random.Range(2.4f, 4.2f);
            float bh = Random.Range(7.5f, 13f);
            var block = CreateSprite($"FarBuilding_{farI}", new Vector3(farX + bw * 0.5f, bh * 0.42f, 1.6f),
                Vector3.one, GreyboxSpriteUtil.White, FarBuilding);
            var sr = block.GetComponent<SpriteRenderer>();
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(bw, bh);
            sr.sortingOrder = -18;
            // Sparse orange window glow
            if (farI % 2 == 0)
            {
                var win = CreateSprite($"FarWin_{farI}", new Vector3(0f, bh * 0.15f, -0.01f), Vector3.one,
                    GreyboxSpriteUtil.White, AccentOrange);
                win.transform.SetParent(block.transform, false);
                var wsr = win.GetComponent<SpriteRenderer>();
                wsr.drawMode = SpriteDrawMode.Tiled;
                wsr.size = new Vector2(bw * 0.4f, 0.22f);
                wsr.sortingOrder = -17;
                wsr.color = new Color(AccentOrange.r, AccentOrange.g, AccentOrange.b, 0.35f);
            }
            farX += bw + 2.4f;
            farI++;
        }

        // Nearer BG: palms first (behind), then steel mesh fence in front.
        int palmI = 0;
        for (float px = artMin + 6f; px < artMax - 4f; px += Random.Range(7f, 11f))
        {
            CreatePalm($"Palm_{palmI}", px, GroundTopY);
            palmI++;
        }

        float meshY = 2.1f;
        var mesh = CreateSprite("SteelMesh", new Vector3(artCx, meshY, 1.05f), Vector3.one,
            GreyboxSpriteUtil.White, SteelMesh);
        var meshSr = mesh.GetComponent<SpriteRenderer>();
        meshSr.drawMode = SpriteDrawMode.Tiled;
        meshSr.size = new Vector2(artW + 4f, 0.12f);
        meshSr.sortingOrder = -6;
        // Vertical posts
        for (float px = artMin + 3f; px < artMax; px += 5.5f)
        {
            var post = CreateSprite("MeshPost", new Vector3(px, 1.15f, 1.04f), Vector3.one,
                GreyboxSpriteUtil.White, new Color(0.35f, 0.32f, 0.4f, 1f));
            var psr = post.GetComponent<SpriteRenderer>();
            psr.drawMode = SpriteDrawMode.Tiled;
            psr.size = new Vector2(0.12f, 2.2f);
            psr.sortingOrder = -5;
        }
        // Cross wires
        for (int w = 0; w < 3; w++)
        {
            float wy = 0.55f + w * 0.7f;
            var wire = CreateSprite($"MeshWire_{w}", new Vector3(artCx, wy, 1.03f), Vector3.one,
                GreyboxSpriteUtil.White, new Color(0.48f, 0.44f, 0.52f, 0.75f));
            var wsr = wire.GetComponent<SpriteRenderer>();
            wsr.drawMode = SpriteDrawMode.Tiled;
            wsr.size = new Vector2(artW + 4f, 0.04f);
            wsr.sortingOrder = -5;
        }
    }

    void CreatePalm(string name, float x, float groundY)
    {
        // Behind steel mesh: lower sortingOrder + further +Z than fence (mesh ≈ -6/-5 @ z≈1.05).
        float trunkH = Random.Range(2.6f, 3.6f);
        var trunk = CreateSprite(name + "_Trunk", new Vector3(x, groundY + trunkH * 0.5f, 1.22f),
            Vector3.one, GreyboxSpriteUtil.White, PalmTrunk);
        var tsr = trunk.GetComponent<SpriteRenderer>();
        tsr.drawMode = SpriteDrawMode.Tiled;
        tsr.size = new Vector2(0.28f, trunkH);
        tsr.sortingOrder = -12;

        float crownY = groundY + trunkH + 0.15f;
        for (int i = 0; i < 5; i++)
        {
            float ang = -50f + i * 25f;
            var frond = CreateSprite($"{name}_Frond{i}", new Vector3(x, crownY, 1.20f),
                Vector3.one, GreyboxSpriteUtil.White, PalmGreen);
            frond.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
            var fsr = frond.GetComponent<SpriteRenderer>();
            fsr.drawMode = SpriteDrawMode.Tiled;
            fsr.size = new Vector2(1.55f, 0.22f);
            fsr.sortingOrder = -11;
        }
    }

    void BuildGround()
    {
        GetArtSpan(out float artCx, out float artW, out _, out _);
        GetPlayBoundXs(out float boundL, out float boundR);

        var ground = CreateSprite("Ground", new Vector3(artCx, GroundCenterY, 0f), Vector3.one,
            EnvironmentArt.StoneFloor, new Color(0.28f, 0.24f, 0.32f, 1f));
        ground.AddComponent<BoxCollider2D>().size = new Vector2(artW, GroundHeight);
        var sr = ground.GetComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(artW, GroundHeight);
        sr.sortingOrder = 0;

        var apron = CreateSprite("Asphalt", new Vector3(artCx, GroundCenterY - 2.0f, 0.2f), Vector3.one,
            EnvironmentArt.StoneFloor, new Color(0.18f, 0.16f, 0.22f, 1f));
        var apronSr = apron.GetComponent<SpriteRenderer>();
        apronSr.drawMode = SpriteDrawMode.Tiled;
        apronSr.size = new Vector2(artW + 8f, 4.2f);
        apronSr.sortingOrder = -1;

        CreateInvisiblePlayBound("PlayBound_L", boundL, BridgeHigh + 10f);
        CreateInvisiblePlayBound("PlayBound_R", boundR, BridgeHigh + 10f);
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
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(Mathf.Max(2.2f, size.x), size.y);
        var sr = go.GetComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(0.05f, 0.05f);
        sr.sortingOrder = 1;
        sr.color = new Color(color.r, color.g, color.b, 0f);
        return go;
    }

    GameObject CreateOxygenTank(Vector3 pos, float amount)
    {
        var go = CreateSprite("O2_Tank", pos, new Vector3(0.85f, 1.15f, 1f),
            GreyboxSpriteUtil.White, new Color(0.25f, 0.55f, 0.85f, 1f));
        go.GetComponent<SpriteRenderer>().sortingOrder = 10;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.4f, 1.8f);
        col.offset = new Vector2(0f, 0.45f);
        go.AddComponent<OxygenPickup>().Configure(amount, $"TANQUE O2 +{amount:0}");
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

    FireSource CreateTreeFire(string name, float x, float hp) =>
        CreateTreeFireAt(name, x, GroundTopY, hp);

    FireSource CreateTreeFireAt(string name, float x, float deckY, float hp)
    {
        // Class A prop = tree; trunk soles on deck, flame on canopy.
        var trunk = CreateSprite(name + "_Trunk", new Vector3(x, deckY + 0.6f, 0f), Vector3.one,
            GreyboxSpriteUtil.White, PalmTrunk);
        var tsr = trunk.GetComponent<SpriteRenderer>();
        tsr.drawMode = SpriteDrawMode.Tiled;
        tsr.size = new Vector2(0.28f, 1.2f);
        tsr.sortingOrder = 6;
        SeatOpaqueBottom(trunk.transform, deckY, skipFlames: false);
        RememberSeat(trunk.transform, deckY, skipFlames: false);

        float trunkTop = tsr.bounds.max.y;
        var canopy = CreateSprite(name + "_Canopy", new Vector3(x, trunkTop + 0.35f, -0.02f), Vector3.one,
            GreyboxSpriteUtil.White, new Color(0.18f, 0.42f, 0.22f, 1f));
        var csr = canopy.GetComponent<SpriteRenderer>();
        csr.drawMode = SpriteDrawMode.Tiled;
        csr.size = new Vector2(1.4f, 0.9f);
        csr.sortingOrder = 6;

        float fireY = Mathf.Max(deckY + PropTopY, csr.bounds.min.y + 0.2f);
        return AttachPropFire(name, x, fireY, FireClass.A, hp, "CLASE A · ÁRBOL", FlameA, 0.82f);
    }

    FireSource CreateCarFire(string name, float x, float hp) =>
        CreateCarFireAt(name, x, GroundTopY, hp);

    FireSource CreateCarFireAt(string name, float x, float deckY, float hp)
    {
        // Same sprites + scale + wheel locals as menu traffic; wheels seated on deck.
        Color tint = TrafficTints[Mathf.Abs(name.GetHashCode()) % TrafficTints.Length];

        float bodyY = deckY + TrafficCarScale / 32f;
        var body = CreateSprite(name + "_Car", new Vector3(x, bodyY, 0f),
            new Vector3(TrafficCarScale, TrafficCarScale, 1f),
            FireStationMenuArt.TrafficCarBody, tint);
        body.GetComponent<SpriteRenderer>().sortingOrder = 6;

        var wL = CreateSprite(name + "_WL", Vector3.zero, Vector3.one,
            FireStationMenuArt.TrafficWheel, Color.white);
        wL.transform.SetParent(body.transform, false);
        wL.transform.localPosition = new Vector3(-12f / 32f, 4f / 32f, 0f);
        wL.GetComponent<SpriteRenderer>().sortingOrder = 7;

        var wR = CreateSprite(name + "_WR", Vector3.zero, Vector3.one,
            FireStationMenuArt.TrafficWheel, Color.white);
        wR.transform.SetParent(body.transform, false);
        wR.transform.localPosition = new Vector3(12f / 32f, 4f / 32f, 0f);
        wR.GetComponent<SpriteRenderer>().sortingOrder = 7;

        SeatOpaqueBottom(body.transform, deckY, skipFlames: false);
        RememberSeat(body.transform, deckY, skipFlames: false);

        float fireY = deckY + (22f / 32f) * TrafficCarScale * 0.55f;
        return AttachPropFire(name, x, fireY, FireClass.B, hp, "CLASE B · AUTO", FlameB, 1.0f);
    }

    /// <summary>Snap lowest opaque renderer bottom to deckY. Optionally ignore Flame* sprites.</summary>
    static void SeatOpaqueBottom(Transform root, float deckY, bool skipFlames)
    {
        if (root == null) return;
        float minY = float.MaxValue;
        var srs = root.GetComponentsInChildren<SpriteRenderer>();
        for (int i = 0; i < srs.Length; i++)
        {
            var sr = srs[i];
            if (sr == null || sr.color.a < 0.05f) continue;
            if (skipFlames && sr.gameObject.name.StartsWith("Flame")) continue;
            minY = Mathf.Min(minY, sr.bounds.min.y);
        }
        if (minY < float.MaxValue - 1f)
            root.position += new Vector3(0f, deckY - minY, 0f);
    }

    FireSource AttachPropFire(string name, float x, float fireY, FireClass cls, float hp,
        string label, Color flameColor, float scale)
    {
        var fireGo = new GameObject(name);
        fireGo.transform.SetParent(transform, false);
        // Root pivot at deck of the flame base (fireY is mid-flame); keep flame soles near prop.
        fireGo.transform.position = new Vector3(x, fireY, 0f);

        var flame = CreateSprite("Flame", new Vector3(0.02f, 0.35f * scale, 0f),
            new Vector3(0.95f * scale, 0.9f * scale, 1f), TutorialSpriteFactory.Fire, Color.white);
        flame.transform.SetParent(fireGo.transform, false);
        var flameSr = flame.GetComponent<SpriteRenderer>();
        flameSr.sortingOrder = 9;
        flameSr.color = flameColor;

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

    FireSource CreateBusBoss(string name, float x, float deckY, FireClass cls, float hp, string label, Color color)
    {
        var fireGo = new GameObject(name);
        fireGo.transform.SetParent(transform, false);
        fireGo.transform.position = new Vector3(x, deckY, 0f);
        float s = BusScale; // 3× prior footprint; Class A

        var bus = CreateSprite("BusBody", new Vector3(0f, 0.1f * s, 0f), Vector3.one,
            GreyboxSpriteUtil.White, BusBody);
        bus.transform.SetParent(fireGo.transform, false);
        var busSr = bus.GetComponent<SpriteRenderer>();
        busSr.drawMode = SpriteDrawMode.Tiled;
        busSr.size = new Vector2(3.2f * s, 1.7f * s);
        busSr.sortingOrder = 7;

        var roof = CreateSprite("BusRoof", new Vector3(0f, 1.05f * s, -0.01f), Vector3.one,
            GreyboxSpriteUtil.White, new Color(BusBody.r * 0.85f, BusBody.g * 0.85f, BusBody.b * 0.9f, 1f));
        roof.transform.SetParent(fireGo.transform, false);
        var roofSr = roof.GetComponent<SpriteRenderer>();
        roofSr.drawMode = SpriteDrawMode.Tiled;
        roofSr.size = new Vector2(3.0f * s, 0.28f * s);
        roofSr.sortingOrder = 7;

        for (int i = 0; i < 3; i++)
        {
            float wx = (-1.0f + i * 1.0f) * s;
            var win = CreateSprite($"BusWin_{i}", new Vector3(wx, 0.45f * s, -0.02f), Vector3.one,
                GreyboxSpriteUtil.White, AccentOrange);
            win.transform.SetParent(fireGo.transform, false);
            var wsr = win.GetComponent<SpriteRenderer>();
            wsr.drawMode = SpriteDrawMode.Tiled;
            wsr.size = new Vector2(0.65f * s, 0.45f * s);
            wsr.sortingOrder = 8;
            wsr.color = new Color(AccentOrange.r, AccentOrange.g, AccentOrange.b, 0.55f);
        }

        for (int i = 0; i < 2; i++)
        {
            float wx = (-0.95f + i * 1.9f) * s;
            var wheel = CreateSprite($"BusWheel_{i}", new Vector3(wx, -0.65f * s, -0.02f), Vector3.one,
                GreyboxSpriteUtil.White, new Color(0.1f, 0.1f, 0.12f, 1f));
            wheel.transform.SetParent(fireGo.transform, false);
            var wsr = wheel.GetComponent<SpriteRenderer>();
            wsr.drawMode = SpriteDrawMode.Tiled;
            wsr.size = new Vector2(0.42f * s, 0.42f * s);
            wsr.sortingOrder = 8;
        }

        float flameScale = 1.25f * s;
        var flame = CreateSprite("Flame", new Vector3(0.08f * s, 1.15f * s, 0f),
            new Vector3(1.2f * flameScale, 1.35f * flameScale, 1f), TutorialSpriteFactory.Fire, Color.white);
        flame.transform.SetParent(fireGo.transform, false);
        var flameSr = flame.GetComponent<SpriteRenderer>();
        flameSr.sortingOrder = 10;
        flameSr.color = color;

        var fCol = fireGo.AddComponent<BoxCollider2D>();
        fCol.isTrigger = true;
        fCol.size = new Vector2(3.0f * s, 2.4f * s);
        fCol.offset = new Vector2(0f, 0.35f * s);

        // Wheels on deck — ignore Flame sprites when seating.
        SeatOpaqueBottom(fireGo.transform, deckY, skipFlames: true);
        RememberSeat(fireGo.transform, deckY, skipFlames: true);

        var fire = fireGo.AddComponent<FireSource>();
        fire.BindFlameVisual(flame.transform, flameSr);
        fire.Configure(cls, hp, label, color); // Class A for bus
        fire.SetIntensity(hp);
        return fire;
    }

    /// <summary>
    /// End boss: Virgilio’s chrome diner (credits look) engulfed in Class B fire.
    /// </summary>
    FireSource CreateVirgilioCafeteriaBoss(string name, float x, float deckY, FireClass cls, float hp, string label, Color color)
    {
        var fireGo = new GameObject(name);
        fireGo.transform.SetParent(transform, false);
        fireGo.transform.position = new Vector3(x, deckY, 0f);

        // Chrome diner body
        var body = CreateSprite("DinerBody", new Vector3(0f, 0.15f, 0f), Vector3.one,
            GreyboxSpriteUtil.White, DinerChrome);
        body.transform.SetParent(fireGo.transform, false);
        var bodySr = body.GetComponent<SpriteRenderer>();
        bodySr.drawMode = SpriteDrawMode.Tiled;
        bodySr.size = new Vector2(5.4f, 2.4f);
        bodySr.sortingOrder = 6;

        // Red roof band
        var roof = CreateSprite("DinerRoof", new Vector3(0f, 1.55f, -0.01f), Vector3.one,
            GreyboxSpriteUtil.White, DinerRed);
        roof.transform.SetParent(fireGo.transform, false);
        var roofSr = roof.GetComponent<SpriteRenderer>();
        roofSr.drawMode = SpriteDrawMode.Tiled;
        roofSr.size = new Vector2(5.6f, 0.45f);
        roofSr.sortingOrder = 7;

        // Red/white awning stripes
        for (int i = 0; i < 8; i++)
        {
            float sx = -2.4f + i * 0.68f;
            Color stripe = (i % 2 == 0) ? DinerRed : Color.white;
            var aw = CreateSprite($"Awning_{i}", new Vector3(sx, 1.15f, -0.02f), Vector3.one,
                GreyboxSpriteUtil.White, stripe);
            aw.transform.SetParent(fireGo.transform, false);
            var asr = aw.GetComponent<SpriteRenderer>();
            asr.drawMode = SpriteDrawMode.Tiled;
            asr.size = new Vector2(0.62f, 0.28f);
            asr.sortingOrder = 8;
        }

        // Lit windows
        for (int i = 0; i < 3; i++)
        {
            float wx = -1.6f + i * 1.6f;
            var win = CreateSprite($"Win_{i}", new Vector3(wx, 0.35f, -0.02f), Vector3.one,
                GreyboxSpriteUtil.White, new Color(1f, 0.78f, 0.35f, 0.9f));
            win.transform.SetParent(fireGo.transform, false);
            var wsr = win.GetComponent<SpriteRenderer>();
            wsr.drawMode = SpriteDrawMode.Tiled;
            wsr.size = new Vector2(1.2f, 1.0f);
            wsr.sortingOrder = 8;
        }

        // Neon VIRGILIO'S sign bar + letter plates
        var neonBar = CreateSprite("NeonBar", new Vector3(0.2f, 2.15f, -0.03f), Vector3.one,
            GreyboxSpriteUtil.White, DinerNeon);
        neonBar.transform.SetParent(fireGo.transform, false);
        var nsr = neonBar.GetComponent<SpriteRenderer>();
        nsr.drawMode = SpriteDrawMode.Tiled;
        nsr.size = new Vector2(3.6f, 0.55f);
        nsr.sortingOrder = 9;

        var signGo = new GameObject("NeonText");
        signGo.transform.SetParent(fireGo.transform, false);
        signGo.transform.localPosition = new Vector3(0.2f, 2.15f, -0.04f);
        var tm = signGo.AddComponent<TextMesh>();
        tm.text = "VIRGILIO'S";
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.characterSize = 0.085f;
        tm.fontSize = 48;
        tm.fontStyle = FontStyle.Bold;
        tm.color = Color.white;
        var mr = signGo.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 10;

        // Bushes at base
        for (int i = 0; i < 3; i++)
        {
            float bx = -2.0f + i * 2.0f;
            var bush = CreateSprite($"Bush_{i}", new Vector3(bx, -0.85f, -0.01f), Vector3.one,
                GreyboxSpriteUtil.White, PalmGreen);
            bush.transform.SetParent(fireGo.transform, false);
            var bsr = bush.GetComponent<SpriteRenderer>();
            bsr.drawMode = SpriteDrawMode.Tiled;
            bsr.size = new Vector2(0.7f, 0.45f);
            bsr.sortingOrder = 7;
        }

        float scale = 1.45f;
        var flame = CreateSprite("Flame", new Vector3(0.1f, 1.35f, 0f),
            new Vector3(1.5f * scale, 1.6f * scale, 1f), TutorialSpriteFactory.Fire, Color.white);
        flame.transform.SetParent(fireGo.transform, false);
        var flameSr = flame.GetComponent<SpriteRenderer>();
        flameSr.sortingOrder = 11;
        flameSr.color = color;

        // Extra roof flames
        var flame2 = CreateSprite("Flame2", new Vector3(-1.4f, 1.7f, 0.01f),
            new Vector3(0.9f * scale, 1.0f * scale, 1f), TutorialSpriteFactory.Fire, Color.white);
        flame2.transform.SetParent(fireGo.transform, false);
        var flame2Sr = flame2.GetComponent<SpriteRenderer>();
        flame2Sr.sortingOrder = 11;
        flame2Sr.color = new Color(color.r, color.g * 0.85f, color.b * 0.7f, 0.9f);

        var fCol = fireGo.AddComponent<BoxCollider2D>();
        fCol.isTrigger = true;
        fCol.size = new Vector2(5.2f, 3.2f);
        fCol.offset = new Vector2(0f, 0.5f);

        // Diner / bush bottoms on ground — ignore Flame sprites.
        SeatOpaqueBottom(fireGo.transform, deckY, skipFlames: true);
        RememberSeat(fireGo.transform, deckY, skipFlames: true);

        var fire = fireGo.AddComponent<FireSource>();
        fire.BindFlameVisual(flame.transform, flameSr);
        fire.Configure(cls, hp, label, color);
        fire.SetIntensity(hp);
        return fire;
    }

    readonly System.Collections.Generic.List<SeatJob> seatJobs =
        new System.Collections.Generic.List<SeatJob>(24);

    struct SeatJob
    {
        public Transform root;
        public float deckY;
        public bool skipFlames;
        public bool isCivilian;
    }

    void RememberSeat(Transform root, float deckY, bool skipFlames)
    {
        if (root == null) return;
        seatJobs.Add(new SeatJob { root = root, deckY = deckY, skipFlames = skipFlames, isCivilian = false });
    }

    void RememberCivSeat(Transform root, float deckY)
    {
        if (root == null) return;
        seatJobs.Add(new SeatJob { root = root, deckY = deckY, skipFlames = false, isCivilian = true });
    }

    void GroundSeatEverything()
    {
        for (int i = 0; i < seatJobs.Count; i++)
        {
            var job = seatJobs[i];
            if (job.root == null) continue;
            if (job.isCivilian) SeatCivilianOnDeck(job.root, job.deckY);
            else SeatOpaqueBottom(job.root, job.deckY, job.skipFlames);
        }
    }

    System.Collections.IEnumerator GroundSeatEverythingNextFrames()
    {
        yield return null;
        GroundSeatEverything();
        yield return null;
        GroundSeatEverything();
    }

    void SpawnCiv(string name, float x, float deckY, FireSource threat, float seconds)
    {
        var civ = CreateCivilian(new Vector3(x, deckY, 0f), name);
        SeatCivilianOnDeck(civ.transform, deckY);
        RememberCivSeat(civ.transform, deckY);
        civ.BindTruckTarget(new Vector3(TruckPos.x + 1.6f, GroundTopY, 0f));
        civ.ConfigureThreatTimer(threat, seconds);
    }

    /// <summary>Feet on deck using Visual body parts only (ignore help-bubble sprites).</summary>
    static void SeatCivilianOnDeck(Transform root, float deckY)
    {
        if (root == null) return;
        var visual = root.Find("Visual");
        float minY = float.MaxValue;
        if (visual != null)
        {
            var srs = visual.GetComponentsInChildren<SpriteRenderer>();
            for (int i = 0; i < srs.Length; i++)
            {
                if (srs[i] == null || srs[i].color.a < 0.05f) continue;
                minY = Mathf.Min(minY, srs[i].bounds.min.y);
            }
        }
        if (minY > float.MaxValue - 1f)
        {
            // Fallback: Visual local Y=0 is feet.
            root.position = new Vector3(root.position.x, deckY, root.position.z);
            return;
        }
        root.position += new Vector3(0f, deckY - minY, 0f);
    }

    void AttachTruckLightsOn(GameObject truck)
    {
        // Headlights + emergency flashers stay lit at start
        Vector3[] localSpots =
        {
            new Vector3(-0.85f, 0.55f, -0.05f),
            new Vector3(-0.55f, 0.55f, -0.05f),
            new Vector3(0.15f, 1.15f, -0.05f),
            new Vector3(0.45f, 1.15f, -0.05f),
        };
        Color[] colors =
        {
            new Color(1f, 0.95f, 0.7f, 0.95f),
            new Color(1f, 0.95f, 0.7f, 0.95f),
            new Color(1f, 0.2f, 0.15f, 0.9f),
            new Color(0.2f, 0.45f, 1f, 0.9f),
        };
        for (int i = 0; i < localSpots.Length; i++)
        {
            var light = CreateSprite($"TruckLight_{i}", truck.transform.position,
                Vector3.one, GreyboxSpriteUtil.White, colors[i]);
            light.transform.SetParent(truck.transform, false);
            light.transform.localPosition = localSpots[i];
            var lsr = light.GetComponent<SpriteRenderer>();
            lsr.drawMode = SpriteDrawMode.Tiled;
            lsr.size = new Vector2(0.22f, 0.14f);
            lsr.sortingOrder = 8;
        }
    }

    CivilianRescue CreateCivilian(Vector3 pos, string name)
    {
        var root = new GameObject(name);
        root.transform.SetParent(transform, false);
        root.transform.position = pos;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        // Match Beatriz readability; local Y=0 = soles on deck.
        float s = BeatrizVisualScale;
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

        // Shoe height 0.16 → center at 0.08 so soles sit on Visual local Y=0.
        const float shoeH = 0.16f;
        var shoeL = Part("ShoeL", new Vector3(-0.18f, shoeH * 0.5f, 0f), new Vector3(0.34f, shoeH, 1f), new Color(0.12f, 0.1f, 0.1f), 20);
        var shoeR = Part("ShoeR", new Vector3(0.18f, shoeH * 0.5f, 0f), new Vector3(0.34f, shoeH, 1f), new Color(0.12f, 0.1f, 0.1f), 20);
        var legL = Part("LegL", new Vector3(-0.15f, 0.55f, 0f), new Vector3(0.26f, 0.85f, 1f), new Color(0.2f, 0.22f, 0.28f), 21);
        var legR = Part("LegR", new Vector3(0.15f, 0.55f, 0f), new Vector3(0.26f, 0.85f, 1f), new Color(0.18f, 0.2f, 0.26f), 21);
        Part("Torso", new Vector3(0f, 1.45f, 0f), new Vector3(0.78f, 1.05f, 1f), new Color(0.55f, 0.22f, 0.18f), 22);
        Part("ArmL", new Vector3(-0.52f, 1.4f, 0f), new Vector3(0.2f, 0.75f, 1f), new Color(0.92f, 0.74f, 0.58f), 21);
        Part("ArmR", new Vector3(0.52f, 1.4f, 0f), new Vector3(0.2f, 0.75f, 1f), new Color(0.9f, 0.72f, 0.56f), 24);
        Part("Head", new Vector3(0f, 2.25f, 0f), new Vector3(0.55f, 0.55f, 1f), new Color(0.94f, 0.78f, 0.62f), 26);
        Part("Hair", new Vector3(0f, 2.52f, 0f), new Vector3(0.6f, 0.28f, 1f), new Color(0.18f, 0.12f, 0.08f), 27);

        // No root sprite — avoids empty 1×1 bounds confusing seating.
        var civ = root.AddComponent<CivilianRescue>();
        civ.BindWalkLegs(legL, legR, shoeL, shoeR);
        return civ;
    }

    DanteFleeRunner CreateDanteFlee(Vector3 pos)
    {
        var root = new GameObject("DanteFlee");
        root.transform.SetParent(transform, false);
        root.transform.position = pos;
        float visScale = FirefighterPixelArt.RecommendedVisualScale;
        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = new Vector3(visScale, visScale, 1f);
        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = FirefighterPixelArt.Walk(0);
        sr.sortingOrder = 12;
        var flee = root.AddComponent<DanteFleeRunner>();
        return flee;
    }

    GameObject CreateBeatrizFirefighter(Vector3 position)
    {
        var root = new GameObject("Beatriz");
        root.transform.SetParent(transform, false);
        root.transform.position = position;

        var rb = root.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.gravityScale = 3.2f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        float visScale = BeatrizVisualScale; // slightly smaller than Dante
        var bodySize = FirefighterPixelArt.BodyColliderSize;
        root.AddComponent<CapsuleCollider2D>().direction = CapsuleDirection2D.Vertical;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = new Vector3(visScale, visScale, 1f);
        var sr = visual.AddComponent<SpriteRenderer>();
        // Combat Beatriz: open face + helmet, no mask; slightly smaller than Dante.
        sr.sprite = FirefighterPixelArt.HoseForwardOpen;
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
                equipment.Tools[i].infiniteWhileSupplied = true;
                equipment.Tools[i].maxCharge = 100f;
                equipment.Tools[i].charge = 100f;
            }
            else if (equipment.Tools[i].kind == ToolKind.ExtA)
            {
                equipment.Tools[i].maxCharge = 200f;
                equipment.Tools[i].charge = 160f;
            }
            else if (equipment.Tools[i].kind == ToolKind.ExtC)
            {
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

        var vis = visual.AddComponent<FirefighterVisualController>();
        vis.Bind(movement, combat);
        vis.SetBeatrizNoMask(true);
        vis.SetVisualScale(BeatrizVisualScale);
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
            Debug.LogError("[Redline] Tag 'Climbable' missing — bridge stairs will not climb.");
        }
    }
}
