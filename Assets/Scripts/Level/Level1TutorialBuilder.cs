using UnityEngine;

/// <summary>
/// Builds Level 1 Class-A-only fire-combat tutorial with basic sprites and soft heat/O2.
/// Reuses EquipmentSystem, NozzleSystem, OxygenSystem, HeatSystem, TruckWaterSystem.
/// Never spawns the 3-class greybox combat layout.
/// </summary>
public class Level1TutorialBuilder : MonoBehaviour
{
    const float GroundCenterX = 8f;
    const float GroundCenterY = -0.5f;
    const float GroundWidth = 24f;
    const float GroundHeight = 1f;
    /// <summary>Top surface of the ground collider (world Y).</summary>
    const float GroundTopY = GroundCenterY + GroundHeight * 0.5f; // 0
    /// <summary>Standing capsule half-height from FirefighterController (1.6 / 2).</summary>
    const float PlayerSpawnY = 0.85f;
    static readonly Vector3 PlayerSpawn = new Vector3(5.5f, PlayerSpawnY, 0f);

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

        // Optional truck + hydrant (logistics visible but not required for tutorial)
        var truckGo = CreateSprite("Truck", new Vector3(1.0f, 0.85f, 0f), new Vector3(3.6f, 2.1f, 1f),
            TutorialSpriteFactory.Truck, Color.white);
        truckGo.GetComponent<SpriteRenderer>().sortingOrder = 4;
        var truckCol = truckGo.AddComponent<BoxCollider2D>();
        truckCol.isTrigger = true;
        var water = truckGo.AddComponent<TruckWaterSystem>();
        water.Configure(500f, 420f); // nearly full — tutorial shouldn't punish tank empty

        var hydrantGo = CreateSprite("Hydrant", new Vector3(3.4f, 0.7f, 0f), new Vector3(1.1f, 1.5f, 1f),
            TutorialSpriteFactory.Hydrant, Color.white);
        hydrantGo.GetComponent<SpriteRenderer>().sortingOrder = 5;
        var hCol = hydrantGo.AddComponent<BoxCollider2D>();
        hCol.isTrigger = true;
        hCol.size = new Vector2(2.2f, 1.4f);
        var hydrant = hydrantGo.AddComponent<HydrantInteractable>();
        hydrant.BindTruck(water);

        // Single Class A fire: trash/drum object + flame (storyboard burnable)
        var fireGo = new GameObject("Fire_ClassA");
        fireGo.transform.SetParent(transform, false);
        fireGo.transform.position = new Vector3(11.5f, 1.05f, 0f);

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
        // RequireComponent adds a root SpriteRenderer — hide it; flame is bound separately.
        var rootSr = fireGo.GetComponent<SpriteRenderer>();
        if (rootSr != null)
            rootSr.enabled = false;
        fire.BindFlameVisual(flame.transform, flameSr);
        fire.Configure(FireClass.A, 70f, "CLASE A\nsólidos → manguera / Ext A", new Color(1f, 0.55f, 0.15f));
        fire.SetIntensity(70f);
        fire.ConfigureHazard(2.8f, 2.2f, 14f); // soft heat/smoke for tutorial

        // Floating tool hint icons near spawn
        CreateSprite("Hint_Hose", new Vector3(5.2f, 3.4f, 0f), new Vector3(1.1f, 1.1f, 1f),
            TutorialSpriteFactory.HoseIcon, Color.white).GetComponent<SpriteRenderer>().sortingOrder = 15;
        CreateSprite("Hint_ExtA", new Vector3(6.5f, 3.4f, 0f), new Vector3(1.1f, 1.1f, 1f),
            TutorialSpriteFactory.ExtAIcon, Color.white).GetComponent<SpriteRenderer>().sortingOrder = 15;
        CreateWorldLabel(transform, "[1] Manguera   [2] Ext A   · Espacio = usar", new Vector3(5.85f, 4.15f, 0f),
            new Color(1f, 0.92f, 0.7f));

        var player = CreateFirefighter(PlayerSpawn, water, hydrant);

        // Soft O2 / heat on the modular systems
        var oxygen = player.GetComponent<OxygenSystem>();
        oxygen.ConfigureRates(0.15f, 1.8f, 1.1f, 20f);
        oxygen.ResetOxygen(100f);
        var heat = player.GetComponent<HeatSystem>();
        heat.ConfigureRates(8f, 1.0f);
        heat.ResetHeat();

        // Camera — frame the room (not the void below ground)
        var cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            cam = camGo.AddComponent<Camera>();
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
        }

        cam.orthographic = true;
        cam.orthographicSize = 5.2f;
        // Light interior/exterior wash (storyboard notebook vibe, not full menu rebuild)
        cam.backgroundColor = new Color(0.55f, 0.58f, 0.62f, 1f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(PlayerSpawn.x, 2.3f, -10f);

        var follow = cam.GetComponent<CameraFollow2D>();
        if (follow == null)
            follow = cam.gameObject.AddComponent<CameraFollow2D>();
        follow.SetTarget(player.transform);
        // Keep Y clamped above the floor so a fall never shows empty void as the default view.
        follow.SetBounds(new Vector2(4f, 2.2f), new Vector2(14f, 4f));

        // HUD (Spanish labels on Level 1)
        var hudGo = new GameObject("CombatHUD");
        hudGo.transform.SetParent(transform, false);
        var hud = hudGo.AddComponent<CombatHUD>();
        var combat = player.GetComponent<FirefighterCombatController>();
        hud.Bind(combat, useSpanish: true);

        // Tutorial director
        var directorGo = new GameObject("TutorialDirector");
        directorGo.transform.SetParent(transform, false);
        var director = directorGo.AddComponent<TutorialDirector>();
        director.Bind(combat, fire);

        CreateWorldLabel(transform, "NIVEL 1 TUTORIAL", new Vector3(9f, 5.35f, 0f),
            new Color(1f, 0.95f, 0.55f), 0.28f, 72);
        CreateWorldLabel(transform, "Clase A · tutorial guiado", new Vector3(9f, 4.55f, 0f),
            new Color(0.95f, 0.9f, 0.75f));

        // Huge screen-space banner so Play is unmistakable vs greybox combat.
        var bannerGo = new GameObject("Nivel1Banner");
        bannerGo.transform.SetParent(transform, false);
        bannerGo.AddComponent<Level1TutorialBanner>();
    }

    void BuildSolidGroundAndWalls()
    {
        // Continuous solid floor under spawn (x≈5.5) and Class A barrel (x≈11.5).
        // IMPORTANT: BoxCollider2D.size must match the tiled visual. Do NOT leave size at
        // Vector2.one after resetting localScale to one — that was a 1×1 island (void fall).
        var ground = CreateSprite("Ground", new Vector3(GroundCenterX, GroundCenterY, 0f), Vector3.one,
            TutorialSpriteFactory.FloorTile, Color.white);
        var groundCol = ground.AddComponent<BoxCollider2D>();
        groundCol.size = new Vector2(GroundWidth, GroundHeight);
        var groundSr = ground.GetComponent<SpriteRenderer>();
        groundSr.drawMode = SpriteDrawMode.Tiled;
        groundSr.size = new Vector2(GroundWidth, GroundHeight);
        groundSr.sortingOrder = 0;

        // End walls so the player cannot walk off the platform easily.
        float halfW = GroundWidth * 0.5f;
        CreateSolidWall("Wall_L", new Vector3(GroundCenterX - halfW - 0.5f, 2f, 0f), new Vector2(1f, 6f));
        CreateSolidWall("Wall_R", new Vector3(GroundCenterX + halfW + 0.5f, 2f, 0f), new Vector2(1f, 6f));
    }

    void CreateSolidWall(string name, Vector3 position, Vector2 size)
    {
        var go = CreateSprite(name, position, Vector3.one, GreyboxSpriteUtil.White,
            new Color(0.32f, 0.3f, 0.28f, 0.85f));
        var col = go.AddComponent<BoxCollider2D>();
        col.size = size;
        var sr = go.GetComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = size;
        sr.sortingOrder = 2;
    }

    void BuildRoomBackground()
    {
        // Back wall panels (room silhouette)
        for (int i = 0; i < 12; i++)
        {
            float x = -1f + i * 1.6f;
            var panel = CreateSprite($"Wall_{i}", new Vector3(x, 3.2f, 1f), new Vector3(1.6f, 6.5f, 1f),
                TutorialSpriteFactory.WallPanel, new Color(0.92f, 0.88f, 0.8f));
            var sr = panel.GetComponent<SpriteRenderer>();
            sr.sortingOrder = -5;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(1.6f, 6.5f);
            panel.transform.localScale = Vector3.one;
        }

        // Windows
        for (int i = 0; i < 4; i++)
        {
            var win = CreateSprite($"Window_{i}", new Vector3(2f + i * 4f, 3.6f, 0.5f), new Vector3(1.4f, 1.4f, 1f),
                TutorialSpriteFactory.Window, Color.white);
            win.GetComponent<SpriteRenderer>().sortingOrder = -3;
        }

        // Floor shadow strip
        var shadow = CreateSprite("FloorShadow", new Vector3(GroundCenterX, GroundTopY + 0.15f, 0.5f),
            new Vector3(GroundWidth, 0.35f, 1f),
            GreyboxSpriteUtil.White, new Color(0.08f, 0.07f, 0.06f, 0.45f));
        shadow.GetComponent<SpriteRenderer>().sortingOrder = 1;

        // Ceiling beam
        CreateSprite("Ceiling", new Vector3(GroundCenterX, 6.2f, 1f), new Vector3(GroundWidth, 0.4f, 1f),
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

        var col = root.AddComponent<CapsuleCollider2D>();
        col.direction = CapsuleDirection2D.Vertical;
        col.size = new Vector2(0.65f, 1.6f);

        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = new Vector3(1.45f, 1.55f, 1f);
        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = TutorialSpriteFactory.Firefighter;
        sr.color = Color.white;
        sr.sortingOrder = 10;

        var movement = root.AddComponent<FirefighterController>();
        movement.SetVisual(visual.transform);
        // Space is spray on Level 1 — do not also jump.
        movement.JumpEnabled = false;
        // Side-view turnout silhouette (storyboard combat pose); not greybox quad.
        visual.transform.localScale = new Vector3(1.45f, 1.55f, 1f);

        var equipment = root.AddComponent<EquipmentSystem>();
        equipment.AllowUse = false; // TutorialDirector unlocks on Attack step
        equipment.SetUseSpaceToFire(true);
        equipment.ApplySpanishDisplayNames();
        var nozzle = root.AddComponent<NozzleSystem>();
        nozzle.SpanishLabels = true;
        root.AddComponent<OxygenSystem>();
        root.AddComponent<HeatSystem>();
        var combat = root.AddComponent<FirefighterCombatController>();
        combat.Bind(water, hydrant);
        combat.SetSpanishFeedback(true);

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

/// <summary>Huge on-screen banner so Jorge can tell Level 1 apart from greybox combat.</summary>
public class Level1TutorialBanner : MonoBehaviour
{
    void OnGUI()
    {
        float w = Mathf.Min(920f, Screen.width - 24f);
        float h = 72f;
        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, 8f, w, h);
        var style = new GUIStyle(GUI.skin.box)
        {
            fontSize = 42,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(1f, 0.95f, 0.35f) }
        };
        Color prev = GUI.color;
        GUI.color = new Color(0.05f, 0.07f, 0.1f, 0.88f);
        GUI.Box(rect, "NIVEL 1 TUTORIAL", style);
        GUI.color = prev;
    }
}
