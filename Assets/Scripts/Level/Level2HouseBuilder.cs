using UnityEngine;

/// <summary>
/// Level 2 — casa habitación: obstacles, small fire → door gate → mid fire + civilian → boss spark fire.
/// </summary>
public class Level2HouseBuilder : MonoBehaviour
{
    const float GroundCenterX = 18f;
    const float GroundCenterY = -0.5f;
    const float GroundWidth = 56f; // wide so camera follow never shows empty edges
    const float GroundHeight = 1f;
    const float GroundTopY = 0f;
    static readonly Vector3 PlayerSpawn = new Vector3(2.2f, 0.02f, 0f);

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

        BuildBackdrop();
        BuildGround();

        // Obstacles (furniture / debris) — axe [3]+Space destroys hitboxes.
        CreateObstacle("Sofa", new Vector3(7.5f, 0.7f, 0f), new Vector2(2.4f, 1.1f), new Color(0.35f, 0.22f, 0.18f), axeHits: 1);
        CreateObstacle("Table", new Vector3(11.2f, 0.55f, 0f), new Vector2(1.6f, 0.8f), new Color(0.42f, 0.28f, 0.16f), axeHits: 2);
        CreateObstacle("Shelf", new Vector3(15.5f, 1.1f, 0f), new Vector2(1.1f, 2.0f), new Color(0.38f, 0.3f, 0.22f), axeHits: 3);
        CreateObstacle("DebrisA", new Vector3(19.2f, 0.45f, 0f), new Vector2(1.3f, 0.7f), new Color(0.3f, 0.28f, 0.26f), axeHits: 2);
        CreateObstacle("DebrisB", new Vector3(26.5f, 0.5f, 0f), new Vector2(1.8f, 0.75f), new Color(0.32f, 0.25f, 0.2f), axeHits: 2);

        // Small fire first (easy Class A)
        var smallFire = CreateFire("Fire_Small", new Vector3(9.8f, 0.95f, 0f), 45f, 0.85f, "CLASE A · PEQUEÑO");

        // Door blocked until small fire out
        var door = CreateDoor(new Vector3(13.6f, 1.5f, 0f), smallFire);

        // Mid fire (L1-sized)
        var midFire = CreateFire("Fire_Mid", new Vector3(18.5f, 1.05f, 0f), 100f, 1.0f, "CLASE A");

        // Civilian near mid fire
        var civilian = CreateCivilian(new Vector3(20.8f, 0.05f, 0f));

        // Boss spark fire beyond
        var bossFire = CreateFire("Fire_Boss", new Vector3(30.5f, 1.35f, 0f), 160f, 1.45f, "CLASE A · GRANDE");
        bossFire.ConfigureHazard(5.5f, 4.2f, 36f);
        bossFire.ConfigureRegen(8f, 0.7f);
        var sparkGo = new GameObject("SparkEmitter");
        sparkGo.transform.SetParent(bossFire.transform, false);
        sparkGo.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        var sparks = sparkGo.AddComponent<SparkEmitter>();
        sparks.Bind(bossFire);

        var player = CreateFirefighter(PlayerSpawn);
        var oxygen = player.GetComponent<OxygenSystem>();
        oxygen.ConfigureRates(0.2f, 2.4f, 1.3f, 28f);
        oxygen.ResetOxygen(100f);
        var heat = player.GetComponent<HeatSystem>();
        heat.ConfigureDistanceAmbient(20f, 30f, center: 30.5f, risePerSec: 100f, fallPerSec: 55f, permanentLose: true);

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
        follow.SetBounds(new Vector2(2.8f, 2.0f), new Vector2(34f, 4.5f));

        var fillGo = new GameObject("ViewportFill");
        fillGo.AddComponent<CameraViewportFill>().Bind(cam, EnvironmentArt.SkyFill);

        var combat = player.GetComponent<FirefighterCombatController>();
        // Dummy truck water so hose works (no hydrant teach — start with water).
        var truckGo = CreateSprite("SupplyTruck", new Vector3(0.6f, GroundTopY, 0f), new Vector3(2.2f, 2.2f, 1f),
            FireTruckPixelArt.Side, Color.white);
        truckGo.GetComponent<SpriteRenderer>().sortingOrder = 3;
        var water = truckGo.AddComponent<TruckWaterSystem>();
        water.Configure(500f, 480f);
        combat.Bind(water, null);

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
        directorGo.AddComponent<Level2Director>().Bind(combat, smallFire, midFire, bossFire, door, civilian);
    }

    void BuildBackdrop()
    {
        float skyW = GroundWidth + 24f;
        float skyH = 16f;
        var skyBand = EnvironmentArt.SkyBand;
        var sky = CreateSprite("Sky", new Vector3(GroundCenterX, 4.5f, 2f), Vector3.one, skyBand, Color.white);
        var skySr = sky.GetComponent<SpriteRenderer>();
        skySr.sortingOrder = -25;
        var nb = skyBand.bounds.size;
        sky.transform.localScale = new Vector3(skyW / Mathf.Max(0.01f, nb.x), skyH / Mathf.Max(0.01f, nb.y), 1f);

        for (int i = 0; i < 42; i++)
        {
            float x = -14f + i * 1.6f;
            var panel = CreateSprite($"Wall_{i}", new Vector3(x, 3.2f, 1f), Vector3.one,
                TutorialSpriteFactory.WallPanel, new Color(0.86f, 0.78f, 0.68f));
            var sr = panel.GetComponent<SpriteRenderer>();
            sr.sortingOrder = -5;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(1.6f, 7.2f);
        }
    }

    void BuildGround()
    {
        var ground = CreateSprite("Ground", new Vector3(GroundCenterX, GroundCenterY, 0f), Vector3.one,
            EnvironmentArt.StoneFloor, EnvironmentArt.GroundTint);
        var col = ground.AddComponent<BoxCollider2D>();
        col.size = new Vector2(GroundWidth, GroundHeight);
        var sr = ground.GetComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(GroundWidth, GroundHeight);
        sr.sortingOrder = 0;
        if (sr.sprite != null && sr.sprite.texture != null)
        {
            sr.sprite.texture.filterMode = FilterMode.Point;
            sr.sprite.texture.wrapMode = TextureWrapMode.Repeat;
        }

        var apron = CreateSprite("GroundApron", new Vector3(GroundCenterX, GroundCenterY - 2.2f, 0.2f),
            Vector3.one, EnvironmentArt.StoneFloor, new Color(0.55f, 0.56f, 0.58f, 1f));
        var apronSr = apron.GetComponent<SpriteRenderer>();
        apronSr.drawMode = SpriteDrawMode.Tiled;
        apronSr.size = new Vector2(GroundWidth + 8f, 4.5f);
        apronSr.sortingOrder = -1;

        float halfW = GroundWidth * 0.5f;
        CreateSolidWall("Wall_L", new Vector3(GroundCenterX - halfW - 0.5f, 2f, 0f), new Vector2(1f, 6f));
        CreateSolidWall("Wall_R", new Vector3(GroundCenterX + halfW + 0.5f, 2f, 0f), new Vector2(1f, 6f));
    }

    void CreateSolidWall(string name, Vector3 position, Vector2 size)
    {
        var go = CreateSprite(name, position, Vector3.one, GreyboxSpriteUtil.White, new Color(0.3f, 0.28f, 0.25f));
        var col = go.AddComponent<BoxCollider2D>();
        col.size = size;
        var sr = go.GetComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = size;
        sr.sortingOrder = 2;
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

    FireGateDoor CreateDoor(Vector3 pos, FireSource required)
    {
        var go = CreateSprite("Door", pos, Vector3.one, GreyboxSpriteUtil.White, new Color(0.45f, 0.28f, 0.14f));
        var sr = go.GetComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(0.7f, 3.2f);
        sr.sortingOrder = 8;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.7f, 3.2f);
        var door = go.AddComponent<FireGateDoor>();
        door.Bind(required);
        return door;
    }

    CivilianRescue CreateCivilian(Vector3 pos)
    {
        var go = CreateSprite("Civilian", pos, new Vector3(0.9f, 1.6f, 1f), GreyboxSpriteUtil.White,
            new Color(0.55f, 0.65f, 0.85f));
        go.GetComponent<SpriteRenderer>().sortingOrder = 8;
        return go.AddComponent<CivilianRescue>();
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
        // ExtB slot = Hacha: melee (no charge drain). Keep a full bar for HUD readability.
        for (int i = 0; i < equipment.Tools.Length; i++)
        {
            if (equipment.Tools[i].kind != ToolKind.ExtB) continue;
            equipment.Tools[i].maxCharge = 100f;
            equipment.Tools[i].charge = 100f;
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
