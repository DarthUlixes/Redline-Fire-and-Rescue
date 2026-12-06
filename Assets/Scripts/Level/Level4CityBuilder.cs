using UnityEngine;

/// <summary>
/// RFR-57 secret city — La balada de Beatriz.
/// Urban purple/orange runway: bridge mezzanines, 10 A/B fires, 2 bosses, 3 O2,
/// hydrants start+mid, no Traje regen, timed civilians. Play as Beatriz.
/// </summary>
public class Level4CityBuilder : MonoBehaviour
{
    public const string DisplayName = "La balada de Beatriz";

    const float GroundCenterY = -0.5f;
    const float GroundHeight = 1f;
    const float GroundTopY = 0f;
    const float ArtPadBeyondBound = 14f;
    const float BridgeY = 5.0f;
    const float BridgeA0 = 38f;
    const float BridgeA1 = 58f;
    const float BridgeB0 = 88f;
    const float BridgeB1 = 108f;
    const float StairsA = 40f;
    const float StairsB = 90f;
    const float BossAX = 128f;
    const float BossBX = 148f;
    const float DresserTopY = 0.72f;

    static readonly Vector3 PlayerSpawn = new Vector3(3.2f, 0.02f, 0f);
    static readonly Vector3 TruckPos = new Vector3(0.8f, GroundTopY, 0f);
    static readonly Vector3 HydrantStart = new Vector3(11.5f, GroundTopY, 0f);
    static readonly Vector3 HydrantMid = new Vector3(72f, GroundTopY, 0f);

    static readonly Color SkyPurple = new Color(0.22f, 0.12f, 0.32f, 1f);
    static readonly Color BuildingPurple = new Color(0.32f, 0.18f, 0.42f, 1f);
    static readonly Color AccentOrange = new Color(0.95f, 0.45f, 0.18f, 1f);
    static readonly Color FlameA = new Color(1f, 0.48f, 0.14f);
    static readonly Color FlameB = new Color(0.85f, 0.28f, 0.95f);

    const float EarlyCivSeconds = 75f;
    const float LateCivSeconds = 130f;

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

        EnsureClimbableTag();
        BuildBackdrop();
        BuildGround();
        BuildPedestrianBridges();

        // --- 10 Class A/B fires along the urban route ---
        var f0 = CreateStreetFire("Fire_A1", 18f, FireClass.A, 55f, "CLASE A");
        var f1 = CreateStreetFire("Fire_B1", 24f, FireClass.B, 58f, "CLASE B");
        var f2 = CreateStreetFire("Fire_A2", 32f, FireClass.A, 60f, "CLASE A");
        var f3 = CreateStreetFire("Fire_B2", 48f, FireClass.B, 62f, "CLASE B");
        var f4 = CreateStreetFire("Fire_A3", 64f, FireClass.A, 65f, "CLASE A");
        var f5 = CreateStreetFire("Fire_B3", 78f, FireClass.B, 68f, "CLASE B");
        var f6 = CreateStreetFire("Fire_A4", 96f, FireClass.A, 70f, "CLASE A");
        var f7 = CreateStreetFire("Fire_B4", 112f, FireClass.B, 72f, "CLASE B");
        // Bridge-deck fires (mezzanine as pedestrian bridge)
        var f8 = CreateStreetFireAt("Fire_BridgeA", 50f, BridgeY + DresserTopY, FireClass.A, 60f, "CLASE A · PUENTE");
        var f9 = CreateStreetFireAt("Fire_BridgeB", 100f, BridgeY + DresserTopY, FireClass.B, 64f, "CLASE B · PUENTE");

        var bossA = CreateBossFire("Fire_BossA", new Vector3(BossAX, 1.55f, 0f), FireClass.A, 210f, 2.15f,
            "CLASE A · JEFE", FlameA);
        bossA.ConfigureHazard(7.2f, 5.5f, 48f);
        bossA.ConfigureRegen(9f, 0.55f);
        var sparkA = new GameObject("SparkEmitter_A");
        sparkA.transform.SetParent(bossA.transform, false);
        sparkA.transform.localPosition = new Vector3(0f, 1.7f, 0f);
        sparkA.AddComponent<SparkEmitter>().Bind(bossA);

        var bossB = CreateBossFire("Fire_BossB", new Vector3(BossBX, 1.55f, 0f), FireClass.B, 230f, 2.25f,
            "CLASE B · JEFE", FlameB);
        bossB.ConfigureHazard(7.5f, 5.8f, 50f);
        bossB.ConfigureRegen(9f, 0.55f);
        var sparkB = new GameObject("SparkEmitter_B");
        sparkB.transform.SetParent(bossB.transform, false);
        sparkB.transform.localPosition = new Vector3(0f, 1.7f, 0f);
        sparkB.AddComponent<SparkEmitter>().Bind(bossB);

        FireSource[] allFires =
        {
            f0, f1, f2, f3, f4, f5, f6, f7, f8, f9, bossA, bossB
        };

        // Early civs (shorter timer) + late civs (longer)
        var civEarly1 = CreateCivilian(new Vector3(28f, 0.05f, 0f), "Civ_Early1");
        civEarly1.BindTruckTarget(new Vector3(TruckPos.x + 1.2f, 0.05f, 0f));
        civEarly1.ConfigureThreatTimer(f1, EarlyCivSeconds);

        var civEarly2 = CreateCivilian(new Vector3(52f, BridgeY + 0.05f, 0f), "Civ_Early2");
        civEarly2.BindTruckTarget(new Vector3(TruckPos.x + 1.8f, 0.05f, 0f));
        civEarly2.ConfigureThreatTimer(f8, EarlyCivSeconds);

        var civLate1 = CreateCivilian(new Vector3(82f, 0.05f, 0f), "Civ_Late1");
        civLate1.BindTruckTarget(new Vector3(TruckPos.x + 2.4f, 0.05f, 0f));
        civLate1.ConfigureThreatTimer(f5, LateCivSeconds);

        var civLate2 = CreateCivilian(new Vector3(102f, BridgeY + 0.05f, 0f), "Civ_Late2");
        civLate2.BindTruckTarget(new Vector3(TruckPos.x + 3.0f, 0.05f, 0f));
        civLate2.ConfigureThreatTimer(f9, LateCivSeconds);

        CreateOxygenTank(new Vector3(22f, GroundTopY + 0.35f, 0f), 50f);
        CreateOxygenTank(new Vector3(68f, GroundTopY + 0.35f, 0f), 50f);
        CreateOxygenTank(new Vector3(118f, GroundTopY + 0.35f, 0f), 50f);

        var player = CreateBeatrizFirefighter(PlayerSpawn);
        var oxygen = player.GetComponent<OxygenSystem>();
        oxygen.ConfigureRates(0.22f, 2.6f, 1.35f, 28f);
        oxygen.ResetOxygen(100f);
        var heat = player.GetComponent<HeatSystem>();
        heat.ConfigureDistanceAmbient(20f, 30f, center: 24f, risePerSec: 110f, fallPerSec: 55f, permanentLose: true);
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
        cam.orthographicSize = 5.6f;
        cam.backgroundColor = SkyPurple;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(PlayerSpawn.x + 2f, 2.5f, -10f);
        var follow = cam.GetComponent<CameraFollow2D>() ?? cam.gameObject.AddComponent<CameraFollow2D>();
        follow.enabled = true;
        follow.SetOffset(new Vector3(1.2f, 1.5f, -10f));
        follow.SetTarget(player.transform);
        follow.SetBounds(new Vector2(2.8f, 2.0f), new Vector2(BossBX + 22f, BridgeY + 4.5f));

        var fillGo = new GameObject("ViewportFill");
        fillGo.AddComponent<CameraViewportFill>().Bind(cam, SkyPurple);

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
        water.Configure(500f, 220f);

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

        var directorGo = new GameObject("Level4CityDirector");
        directorGo.transform.SetParent(transform, false);
        directorGo.AddComponent<Level4CityDirector>().Bind(combat, allFires, dante);
    }

    void BuildPedestrianBridges()
    {
        CreateOneWayBridge("Bridge_A", BridgeA0, BridgeA1);
        CreateOneWayBridge("Bridge_B", BridgeB0, BridgeB1);
        BuildTreadStaircase("Stairs_A", StairsA, riseRight: true);
        BuildTreadStaircase("Stairs_B", StairsB, riseRight: true);
        // Down ramps on far ends
        BuildTreadStaircase("Stairs_A_Down", BridgeA1 - 2f, riseRight: false);
        BuildTreadStaircase("Stairs_B_Down", BridgeB1 - 2f, riseRight: false);
    }

    void CreateOneWayBridge(string name, float x0, float x1)
    {
        float w = x1 - x0;
        float cx = (x0 + x1) * 0.5f;
        var mid = CreateSprite(name, new Vector3(cx, BridgeY - 0.25f, 0f), Vector3.one,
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

        // Orange rail accent
        var rail = CreateSprite(name + "_Rail", new Vector3(cx, BridgeY + 0.55f, 0.02f), Vector3.one,
            GreyboxSpriteUtil.White, AccentOrange);
        var railSr = rail.GetComponent<SpriteRenderer>();
        railSr.drawMode = SpriteDrawMode.Tiled;
        railSr.size = new Vector2(w, 0.08f);
        railSr.sortingOrder = 5;
    }

    void BuildTreadStaircase(string prefix, float anchorX, bool riseRight)
    {
        const int steps = 9;
        float stepH = BridgeY / steps;
        float treadW = 0.95f;
        float dir = riseRight ? 1f : -1f;
        float x = anchorX;
        float y = GroundTopY;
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
        float climbH = BridgeY + 2.6f;
        float climbCx = (xMin + xMax) * 0.5f;
        float climbCy = climbH * 0.5f - 0.05f;
        var climbGo = CreateClimbable($"{prefix}_Climb", new Vector3(climbCx, climbCy, 0f),
            new Vector2(climbW, climbH), new Color(0.78f, 0.55f, 0.2f, 0.12f));
        var stairPath = climbGo.AddComponent<StairRunClimb>();
        stairPath.Configure(anchorX, riseRight, steps, BridgeY, treadW, GroundTopY);
        for (int i = 0; i < treadCols.Count; i++)
            stairPath.RegisterSolid(treadCols[i]);
    }

    void GetPlayBoundXs(out float left, out float right)
    {
        float truckLeft = TruckPos.x - FireTruckPixelArt.WorldSize.x * 2.2f * 0.5f;
        left = truckLeft - 1.6f;
        right = BossBX + 20f;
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

        // Purple city blocks with orange window accents
        float x = artMin + 4f;
        int i = 0;
        while (x < artMax - 4f)
        {
            float bw = Random.Range(3.2f, 5.5f);
            float bh = Random.Range(6f, 11f);
            var block = CreateSprite($"Building_{i}", new Vector3(x + bw * 0.5f, bh * 0.45f, 1.2f), Vector3.one,
                GreyboxSpriteUtil.White, BuildingPurple);
            var sr = block.GetComponent<SpriteRenderer>();
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(bw, bh);
            sr.sortingOrder = -8;

            for (int wy = 0; wy < 4; wy++)
            {
                float wyPos = 1.4f + wy * 1.8f;
                if (wyPos > bh - 1f) break;
                var win = CreateSprite($"Win_{i}_{wy}", new Vector3(0f, wyPos - bh * 0.45f, -0.01f), Vector3.one,
                    GreyboxSpriteUtil.White, AccentOrange);
                win.transform.SetParent(block.transform, false);
                var wsr = win.GetComponent<SpriteRenderer>();
                wsr.drawMode = SpriteDrawMode.Tiled;
                wsr.size = new Vector2(bw * 0.55f, 0.35f);
                wsr.sortingOrder = -7;
                wsr.color = new Color(AccentOrange.r, AccentOrange.g, AccentOrange.b, 0.55f + (wy % 2) * 0.2f);
            }

            x += bw + 1.2f;
            i++;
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

        CreateInvisiblePlayBound("PlayBound_L", boundL, BridgeY + 10f);
        CreateInvisiblePlayBound("PlayBound_R", boundR, BridgeY + 10f);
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

    FireSource CreateStreetFire(string name, float x, FireClass cls, float hp, string label)
    {
        return CreateStreetFireAt(name, x, DresserTopY, cls, hp, label);
    }

    FireSource CreateStreetFireAt(string name, float x, float fireY, FireClass cls, float hp, string label)
    {
        float floorY = fireY - DresserTopY;
        // Car/crate prop
        var prop = CreateSprite(name + "_Prop", new Vector3(x, floorY + 0.35f, 0f), Vector3.one,
            GreyboxSpriteUtil.White, new Color(0.35f, 0.22f, 0.4f));
        var propSr = prop.GetComponent<SpriteRenderer>();
        propSr.drawMode = SpriteDrawMode.Tiled;
        propSr.size = new Vector2(1.8f, 0.7f);
        propSr.sortingOrder = 6;

        var fireGo = new GameObject(name);
        fireGo.transform.SetParent(transform, false);
        fireGo.transform.position = new Vector3(x, fireY, 0f);

        Color flameColor = cls == FireClass.B ? FlameB : FlameA;
        float scale = 0.78f;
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

    FireSource CreateBossFire(string name, Vector3 pos, FireClass cls, float hp, float scale, string label, Color color)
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
        return fire;
    }

    CivilianRescue CreateCivilian(Vector3 pos, string name)
    {
        var root = new GameObject(name);
        root.transform.SetParent(transform, false);
        root.transform.position = pos;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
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

        var shoeL = Part("ShoeL", new Vector3(-0.18f, 0.1f, 0f), new Vector3(0.34f, 0.16f, 1f), new Color(0.12f, 0.1f, 0.1f), 20);
        var shoeR = Part("ShoeR", new Vector3(0.18f, 0.1f, 0f), new Vector3(0.34f, 0.16f, 1f), new Color(0.12f, 0.1f, 0.1f), 20);
        var legL = Part("LegL", new Vector3(-0.15f, 0.55f, 0f), new Vector3(0.26f, 0.85f, 1f), new Color(0.2f, 0.22f, 0.28f), 21);
        var legR = Part("LegR", new Vector3(0.15f, 0.55f, 0f), new Vector3(0.26f, 0.85f, 1f), new Color(0.18f, 0.2f, 0.26f), 21);
        Part("Torso", new Vector3(0f, 1.45f, 0f), new Vector3(0.78f, 1.05f, 1f), new Color(0.55f, 0.22f, 0.18f), 22);
        Part("ArmL", new Vector3(-0.52f, 1.4f, 0f), new Vector3(0.2f, 0.75f, 1f), new Color(0.92f, 0.74f, 0.58f), 21);
        Part("ArmR", new Vector3(0.52f, 1.4f, 0f), new Vector3(0.2f, 0.75f, 1f), new Color(0.9f, 0.72f, 0.56f), 24);
        Part("Head", new Vector3(0f, 2.25f, 0f), new Vector3(0.55f, 0.55f, 1f), new Color(0.94f, 0.78f, 0.62f), 26);
        Part("Hair", new Vector3(0f, 2.52f, 0f), new Vector3(0.6f, 0.28f, 1f), new Color(0.18f, 0.12f, 0.08f), 27);

        var rootSr = root.AddComponent<SpriteRenderer>();
        rootSr.sprite = GreyboxSpriteUtil.White;
        rootSr.color = new Color(1f, 1f, 1f, 0f);
        rootSr.sortingOrder = 19;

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

        float visScale = FirefighterPixelArt.RecommendedVisualScale;
        var bodySize = FirefighterPixelArt.BodyColliderSize;
        root.AddComponent<CapsuleCollider2D>().direction = CapsuleDirection2D.Vertical;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = new Vector3(visScale, visScale, 1f);
        var sr = visual.AddComponent<SpriteRenderer>();
        // Combat Beatriz uses turnout kit (same palette as Dante); narrative identity is Beatriz.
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
            Debug.LogError("[Redline] Tag 'Climbable' missing — bridge stairs will not climb.");
        }
    }
}
