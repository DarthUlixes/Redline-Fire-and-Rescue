using UnityEngine;

/// <summary>
/// Builds the Hito 2 greybox movement slice at runtime (or from the Editor menu).
/// Ground floors, platforms, climbable ladder/pipe, crawl space under a low ceiling.
/// </summary>
public class GreyboxLevelBuilder : MonoBehaviour
{
    [SerializeField] bool buildOnAwake = true;
    [SerializeField] bool clearChildrenFirst = true;

    static Sprite s_WhiteSprite;

    void Awake()
    {
        if (buildOnAwake)
            Build();
    }

    [ContextMenu("Build Greybox Level")]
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

        EnsureClimbableTag();

        // Floors
        CreateSolid("Ground_Floor0", new Vector3(8f, -0.5f, 0f), new Vector3(20f, 1f, 1f), new Color(0.35f, 0.35f, 0.38f));
        CreateSolid("Ground_Floor1", new Vector3(10f, 4.5f, 0f), new Vector3(14f, 1f, 1f), new Color(0.40f, 0.40f, 0.43f));
        CreateSolid("Ground_Floor2", new Vector3(16f, 9.5f, 0f), new Vector3(10f, 1f, 1f), new Color(0.42f, 0.42f, 0.45f));

        // Left wall / right stoppers so player can't fall forever sideways
        CreateSolid("Wall_Left", new Vector3(-2.25f, 4f, 0f), new Vector3(1f, 12f, 1f), new Color(0.28f, 0.28f, 0.30f));
        CreateSolid("Wall_Right", new Vector3(22f, 4f, 0f), new Vector3(1f, 12f, 1f), new Color(0.28f, 0.28f, 0.30f));

        // Platforms
        CreateSolid("Platform_A", new Vector3(3.5f, 1.8f, 0f), new Vector3(2.5f, 0.4f, 1f), new Color(0.55f, 0.45f, 0.30f));
        CreateSolid("Platform_B", new Vector3(6.5f, 3.0f, 0f), new Vector3(2.2f, 0.4f, 1f), new Color(0.55f, 0.45f, 0.30f));
        CreateSolid("Platform_C", new Vector3(18f, 6.5f, 0f), new Vector3(3f, 0.4f, 1f), new Color(0.55f, 0.45f, 0.30f));

        // Stairs (step blocks) up toward floor 1
        CreateSolid("Stair_1", new Vector3(1.0f, 0.25f, 0f), new Vector3(1.2f, 0.5f, 1f), new Color(0.50f, 0.42f, 0.28f));
        CreateSolid("Stair_2", new Vector3(2.0f, 0.75f, 0f), new Vector3(1.2f, 0.5f, 1f), new Color(0.50f, 0.42f, 0.28f));
        CreateSolid("Stair_3", new Vector3(3.0f, 1.25f, 0f), new Vector3(1.2f, 0.5f, 1f), new Color(0.50f, 0.42f, 0.28f));

        // Climbable vertical pipe / ladder between floor 1 and 2
        CreateClimbable("Ladder_Pipe", new Vector3(12.5f, 7.0f, 0f), new Vector3(0.55f, 5.5f, 1f), new Color(0.75f, 0.55f, 0.15f));
        // Second climbable from ground up to floor 1
        CreateClimbable("Ladder_Ground", new Vector3(9.0f, 2.0f, 0f), new Vector3(0.55f, 4.2f, 1f), new Color(0.70f, 0.50f, 0.18f));

        // Crawl space: low ceiling over a short tunnel on the ground floor
        CreateSolid("CrawlCeiling", new Vector3(15.5f, 1.15f, 0f), new Vector3(5.5f, 0.35f, 1f), new Color(0.32f, 0.32f, 0.36f));
        CreateSolid("CrawlWall_L", new Vector3(12.6f, 0.55f, 0f), new Vector3(0.4f, 0.9f, 1f), new Color(0.32f, 0.32f, 0.36f));
        CreateSolid("CrawlWall_R", new Vector3(18.4f, 0.55f, 0f), new Vector3(0.4f, 0.9f, 1f), new Color(0.32f, 0.32f, 0.36f));

        // Player
        var player = CreateFirefighter(new Vector3(0.5f, 1.0f, 0f));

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
        cam.orthographicSize = 6f;
        cam.backgroundColor = new Color(0.12f, 0.13f, 0.16f, 1f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(player.transform.position.x, player.transform.position.y + 1.2f, -10f);

        var follow = cam.GetComponent<CameraFollow2D>();
        if (follow == null)
            follow = cam.gameObject.AddComponent<CameraFollow2D>();
        follow.SetTarget(player.transform);
        follow.SetBounds(new Vector2(2f, 2f), new Vector2(20f, 11f));
    }

    GameObject CreateFirefighter(Vector3 position)
    {
        var root = new GameObject("Firefighter");
        root.transform.SetParent(transform, false);
        root.transform.position = position;
        root.layer = 0;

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
        sr.sprite = GetWhiteSprite();
        sr.color = new Color(0.92f, 0.72f, 0.12f); // PPE yellow placeholder
        sr.sortingOrder = 10;

        var controller = root.AddComponent<FirefighterController>();
        controller.SetVisual(visual.transform);

        return root;
    }

    GameObject CreateSolid(string name, Vector3 position, Vector3 scale, Color color)
    {
        var go = CreateSpriteObject(name, position, scale, color);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;
        return go;
    }

    GameObject CreateClimbable(string name, Vector3 position, Vector3 scale, Color color)
    {
        var go = CreateSpriteObject(name, position, scale, color);
        go.tag = "Climbable";
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.4f, 1f); // slightly wider than visual for forgiving climb grab
        var sr = go.GetComponent<SpriteRenderer>();
        if (sr != null)
            sr.sortingOrder = 5;
        return go;
    }

    GameObject CreateSpriteObject(string name, Vector3 position, Vector3 scale, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.position = position;
        go.transform.localScale = scale;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetWhiteSprite();
        sr.color = color;
        sr.drawMode = SpriteDrawMode.Simple;
        return go;
    }

    static Sprite GetWhiteSprite()
    {
        if (s_WhiteSprite != null)
            return s_WhiteSprite;

        // 1x1 at 1 PPU → 1 world unit; transform scale sets final size.
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.name = "GreyboxWhiteTex";
        tex.SetPixel(0, 0, Color.white);
        tex.Apply(false, false); // must stay readable for Sprite.Create
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        s_WhiteSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        s_WhiteSprite.name = "GreyboxWhite";
        return s_WhiteSprite;
    }

    static void EnsureClimbableTag()
    {
        // Runtime cannot create tags; TagManager.asset must already include Climbable.
        // Fail soft with a clear log if missing.
        try
        {
            // CompareTag throws if tag does not exist — probe via GameObject.FindGameObjectsWithTag safely
            GameObject.FindGameObjectsWithTag("Climbable");
        }
        catch (UnityException)
        {
            Debug.LogError(
                "Tag 'Climbable' is missing. Add it in Project Settings → Tags and Layers " +
                "(or reopen the project after TagManager.asset was updated).");
        }
    }
}
