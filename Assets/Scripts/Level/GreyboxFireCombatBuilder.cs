using UnityEngine;

/// <summary>
/// Builds the Hito 2 fire-combat greybox: flat vignette, A/B/C fires, truck + hydrant, HUD.
/// Platforming is de-emphasized (single ground plane).
/// </summary>
public class GreyboxFireCombatBuilder : MonoBehaviour
{
    [SerializeField] bool buildOnAwake = true;
    [SerializeField] bool clearChildrenFirst = true;

    void Awake()
    {
        if (buildOnAwake)
            Build();
    }

    [ContextMenu("Build Fire Combat Greybox")]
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

        // Ground + backdrop
        CreateSolid("Ground", new Vector3(10f, -0.5f, 0f), new Vector3(28f, 1f, 1f), new Color(0.32f, 0.33f, 0.36f));
        CreateSolid("BackWall", new Vector3(10f, 3.5f, 1f), new Vector3(28f, 8f, 1f), new Color(0.16f, 0.17f, 0.2f));
        CreateSolid("Wall_L", new Vector3(-3.5f, 2f, 0f), new Vector3(1f, 6f, 1f), new Color(0.25f, 0.25f, 0.28f));
        CreateSolid("Wall_R", new Vector3(23.5f, 2f, 0f), new Vector3(1f, 6f, 1f), new Color(0.25f, 0.25f, 0.28f));

        // Truck + water system
        var truckGo = CreateSolid("Truck", new Vector3(1.2f, 0.7f, 0f), new Vector3(3.2f, 1.6f, 1f), new Color(0.85f, 0.15f, 0.12f));
        truckGo.GetComponent<BoxCollider2D>().isTrigger = true; // don't block player
        var water = truckGo.AddComponent<TruckWaterSystem>();
        water.Configure(500f, 220f); // start partially filled so refill is meaningful

        var truckLabel = CreateWorldLabel(truckGo.transform, "ENGINE\nWATER TANK", new Vector3(0f, 1.05f, 0f), new Color(1f, 0.85f, 0.7f));

        // Hydrant
        var hydrantGo = CreateSolid("Hydrant", new Vector3(3.6f, 0.55f, 0f), new Vector3(0.7f, 1.1f, 1f), new Color(0.15f, 0.45f, 0.85f));
        var hCol = hydrantGo.GetComponent<BoxCollider2D>();
        hCol.isTrigger = true;
        hCol.size = new Vector2(2.4f, 1.4f);
        var hydrant = hydrantGo.AddComponent<HydrantInteractable>();
        hydrant.BindTruck(water);

        // Three labeled fire sources
        CreateFire("Fire_ClassA", FireClass.A, new Vector3(8.5f, 1.1f, 0f), new Vector3(1.6f, 1.8f, 1f),
            new Color(1f, 0.45f, 0.1f), "CLASS A\nsolids → hose / Ext A", 100f);
        // Start B below max so wrong-agent water visibly worsens / grows it
        CreateFire("Fire_ClassB", FireClass.B, new Vector3(13.5f, 1.1f, 0f), new Vector3(1.8f, 1.9f, 1f),
            new Color(0.95f, 0.2f, 0.55f), "CLASS B\nliquids → Ext B only", 70f);
        CreateFire("Fire_ClassC", FireClass.C, new Vector3(18.5f, 1.1f, 0f), new Vector3(1.5f, 1.7f, 1f),
            new Color(0.35f, 0.65f, 1f), "CLASS C\nelectrical → Ext C", 100f);

        // Player with modular combat systems
        var player = CreateFirefighter(new Vector3(4.8f, 1.0f, 0f), water, hydrant);

        // Camera
        var cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            cam = camGo.AddComponent<Camera>();
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
        }

        cam.orthographic = true;
        cam.orthographicSize = 5.5f;
        cam.backgroundColor = new Color(0.10f, 0.11f, 0.14f, 1f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(player.transform.position.x, 2.4f, -10f);

        var follow = cam.GetComponent<CameraFollow2D>();
        if (follow == null)
            follow = cam.gameObject.AddComponent<CameraFollow2D>();
        follow.SetTarget(player.transform);
        follow.SetBounds(new Vector2(3f, 2f), new Vector2(20f, 4f));

        // HUD
        var hudGo = new GameObject("CombatHUD");
        hudGo.transform.SetParent(transform, false);
        var hud = hudGo.AddComponent<CombatHUD>();
        hud.Bind(player.GetComponent<FirefighterCombatController>());

        // Hint placard
        CreateWorldLabel(transform, "FIRE COMBAT GREYBOX — match agent to class", new Vector3(11f, 5.2f, 0f), new Color(0.9f, 0.9f, 0.85f));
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

        var col = root.AddComponent<CapsuleCollider2D>();
        col.direction = CapsuleDirection2D.Vertical;
        col.size = new Vector2(0.65f, 1.6f);

        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = new Vector3(0.7f, 1.6f, 1f);
        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = GreyboxSpriteUtil.White;
        sr.color = new Color(0.92f, 0.72f, 0.12f);
        sr.sortingOrder = 10;

        var movement = root.AddComponent<FirefighterController>();
        movement.SetVisual(visual.transform);

        // Distinct modules (not a god class)
        root.AddComponent<EquipmentSystem>();
        root.AddComponent<NozzleSystem>();
        root.AddComponent<OxygenSystem>();
        root.AddComponent<HeatSystem>();
        var combat = root.AddComponent<FirefighterCombatController>();
        combat.Bind(water, hydrant);

        return root;
    }

    GameObject CreateFire(string name, FireClass cls, Vector3 pos, Vector3 scale, Color color, string label, float startIntensity)
    {
        var go = CreateSpriteObject(name, pos, scale, color);
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = Vector2.one;
        var fire = go.AddComponent<FireSource>();
        fire.Configure(cls, 100f, label, color);
        fire.SetIntensity(startIntensity);
        var sr = go.GetComponent<SpriteRenderer>();
        if (sr != null) sr.sortingOrder = 8;
        return go;
    }

    GameObject CreateSolid(string name, Vector3 position, Vector3 scale, Color color)
    {
        var go = CreateSpriteObject(name, position, scale, color);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;
        return go;
    }

    GameObject CreateSpriteObject(string name, Vector3 position, Vector3 scale, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GreyboxSpriteUtil.White;
        sr.color = color;
        return go;
    }

    static TextMesh CreateWorldLabel(Transform parent, string text, Vector3 localPos, Color color)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.characterSize = 0.14f;
        tm.fontSize = 48;
        tm.color = color;
        return tm;
    }
}
