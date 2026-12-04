using UnityEngine;

/// <summary>
/// Civilian (~firefighter scale) with readable "ayuda!!!" bubble;
/// hold E to rescue, then walks to the truck with a leg walk cycle.
/// Optional upstairs civs can perish if a bound threat fire is not cleared in time.
/// </summary>
public class CivilianRescue : MonoBehaviour
{
    [SerializeField] float interactRadius = 2.1f;
    [SerializeField] float rescueSeconds = 1.4f;
    [SerializeField] float walkSpeed = 3.6f;
    [SerializeField] float walkAnimHz = 7.5f;
    [SerializeField] Vector3 truckTarget = new Vector3(1.4f, 0.05f, 0f);

    TextMesh label;
    Transform bubbleRoot;
    TextMesh bubbleText;
    TextMesh[] bubbleOutline;
    Transform legL;
    Transform legR;
    Transform shoeL;
    Transform shoeR;
    Vector3 legL0;
    Vector3 legR0;
    Vector3 shoeL0;
    Vector3 shoeR0;
    float progress;
    bool rescued;
    bool walkingToTruck;
    bool arrivedAtTruck;
    bool perished;
    bool optional;
    FireSource threatFire;
    float threatSeconds;
    float threatRemaining = -1f;
    float bubbleBob;
    float walkPhase;

    static readonly Color BubbleFill = new Color(1f, 0.96f, 0.78f, 1f);
    static readonly Color BubbleEdge = new Color(0.12f, 0.1f, 0.08f, 1f);
    static readonly Color TextDark = new Color(0.08f, 0.06f, 0.05f, 1f);
    static readonly Color HaloGold = new Color(1f, 0.92f, 0.45f, 0.95f);
    static readonly Color WingWhite = new Color(0.96f, 0.97f, 1f, 0.92f);

    static Sprite haloSprite;
    static Sprite wingSprite;

    public bool IsRescued => rescued;
    public bool HasPerished => perished;
    public bool IsOptional => optional;
    public bool ArrivedAtTruck => arrivedAtTruck;
    public float Progress => progress;
    public float ThreatRemaining => threatRemaining;
    public bool ThreatActive =>
        threatFire != null && threatRemaining >= 0f && !rescued && !perished && !threatFire.IsExtinguished;

    public void BindTruckTarget(Vector3 worldPos)
    {
        truckTarget = worldPos;
    }

    /// <summary>
    /// Mark as optional rescue and start a perish countdown while <paramref name="fire"/> stays lit.
    /// </summary>
    public void ConfigureOptionalThreat(FireSource fire, float secondsToPerish)
    {
        optional = true;
        threatFire = fire;
        threatSeconds = Mathf.Max(5f, secondsToPerish);
        threatRemaining = threatSeconds;
    }

    public void BindWalkLegs(Transform leftLeg, Transform rightLeg, Transform leftShoe, Transform rightShoe)
    {
        legL = leftLeg;
        legR = rightLeg;
        shoeL = leftShoe;
        shoeR = rightShoe;
        if (legL != null) legL0 = legL.localPosition;
        if (legR != null) legR0 = legR.localPosition;
        if (shoeL != null) shoeL0 = shoeL.localPosition;
        if (shoeR != null) shoeR0 = shoeR.localPosition;
    }

    void Awake()
    {
        EnsureHelpBubble();
        EnsurePromptLabel();
    }

    void EnsurePromptLabel()
    {
        if (label != null) return;
        var go = new GameObject("CivilianPrompt");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, -0.25f, 0f);
        label = go.AddComponent<TextMesh>();
        label.anchor = TextAnchor.UpperCenter;
        label.alignment = TextAlignment.Center;
        label.characterSize = 0.09f;
        label.fontSize = 34;
        label.color = new Color(0.95f, 0.88f, 0.35f);
        label.text = "";
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 36;
    }

    void EnsureHelpBubble()
    {
        if (bubbleRoot != null) return;

        bubbleRoot = new GameObject("HelpBubble").transform;
        bubbleRoot.SetParent(transform, false);
        // Higher — civilian is firefighter-tall.
        bubbleRoot.localPosition = new Vector3(0.35f, 3.55f, 0f);

        MakeBubblePlate("BubbleEdge", Vector3.zero, new Vector3(1.85f, 0.88f, 1f), BubbleEdge, 32);
        MakeBubblePlate("BubbleFill", Vector3.zero, new Vector3(1.7f, 0.74f, 1f), BubbleFill, 33);

        var tailEdge = MakeBubblePlate("TailEdge", new Vector3(-0.2f, -0.5f, 0f), new Vector3(0.3f, 0.3f, 1f), BubbleEdge, 31);
        tailEdge.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        var tailFill = MakeBubblePlate("TailFill", new Vector3(-0.2f, -0.48f, 0f), new Vector3(0.22f, 0.22f, 1f), BubbleFill, 32);
        tailFill.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

        bubbleOutline = new TextMesh[4];
        Vector3[] offs = { new Vector3(0.035f, 0f, 0f), new Vector3(-0.035f, 0f, 0f), new Vector3(0f, 0.035f, 0f), new Vector3(0f, -0.035f, 0f) };
        for (int i = 0; i < 4; i++)
            bubbleOutline[i] = MakeBubbleText($"Outline{i}", offs[i], Color.black, 34);

        bubbleText = MakeBubbleText("BubbleText", Vector3.zero, TextDark, 35);
        SetBubbleCopy("ayuda!!!");
    }

    GameObject MakeBubblePlate(string name, Vector3 localPos, Vector3 scale, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(bubbleRoot, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GreyboxSpriteUtil.White;
        sr.color = color;
        sr.sortingOrder = order;
        return go;
    }

    TextMesh MakeBubbleText(string name, Vector3 localPos, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(bubbleRoot, false);
        go.transform.localPosition = localPos + new Vector3(0f, 0.02f, -0.01f);
        var tm = go.AddComponent<TextMesh>();
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.characterSize = 0.095f;
        tm.fontSize = 48;
        tm.fontStyle = FontStyle.Bold;
        tm.color = color;
        tm.text = "ayuda!!!";
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = order;
        return tm;
    }

    void SetBubbleCopy(string text)
    {
        if (bubbleText != null) bubbleText.text = text;
        if (bubbleOutline == null) return;
        for (int i = 0; i < bubbleOutline.Length; i++)
            if (bubbleOutline[i] != null) bubbleOutline[i].text = text;
    }

    void Update()
    {
        if (perished) return;

        bubbleBob += Time.deltaTime * 3.2f;
        if (bubbleRoot != null && !rescued)
            bubbleRoot.localPosition = new Vector3(0.35f, 3.55f + Mathf.Sin(bubbleBob) * 0.07f, 0f);

        TickThreat();

        if (walkingToTruck)
        {
            TickWalkToTruck();
            return;
        }

        ResetLegs();

        if (rescued)
        {
            if (bubbleRoot != null) bubbleRoot.gameObject.SetActive(false);
            if (label != null) label.text = "¡RESCATADO!";
            return;
        }

        var player = FindObjectOfType<FirefighterController>();
        bool near = player != null &&
                    Vector2.Distance(player.transform.position, transform.position) <= interactRadius;
        bool hold = Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.R);

        if (near && hold)
        {
            progress += Time.deltaTime / Mathf.Max(0.2f, rescueSeconds);
            if (label != null) label.text = $"RESCATANDO\n{Mathf.Clamp01(progress) * 100f:0}%";
            SetBubbleCopy("gracias…");
            if (progress >= 1f)
                BeginRescueWalk();
        }
        else
        {
            progress = Mathf.MoveTowards(progress, 0f, Time.deltaTime * 0.6f);
            if (label != null)
            {
                if (ThreatActive)
                    label.text = near
                        ? $"[E] Rescatar\n¡FUEGO! {Mathf.CeilToInt(threatRemaining)}s"
                        : $"¡PELIGRO!\n{Mathf.CeilToInt(threatRemaining)}s";
                else
                    label.text = near ? "[E] Rescatar" : "";
            }
            SetBubbleCopy(ThreatActive ? "¡ayuda!!!" : "ayuda!!!");
        }
    }

    void TickThreat()
    {
        if (rescued || perished || threatFire == null || threatRemaining < 0f) return;
        if (threatFire.IsExtinguished)
        {
            threatRemaining = -1f;
            return;
        }

        threatRemaining -= Time.deltaTime;
        if (threatRemaining <= 0f)
            Perish();
    }

    /// <summary>Optional upstairs civ dies when the threat fire is not cleared in time.</summary>
    public void Perish()
    {
        if (rescued || perished) return;
        perished = true;
        walkingToTruck = false;
        progress = 0f;
        threatRemaining = 0f;
        if (bubbleRoot != null) bubbleRoot.gameObject.SetActive(false);
        if (label != null) label.text = "FALLECIDO";
        // Existing bluish/gray death tint on the living body first…
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>())
        {
            if (sr == null) continue;
            var c = sr.color;
            if (c.a < 0.01f) continue;
            sr.color = new Color(0.35f, 0.32f, 0.32f, 0.55f);
        }
        // …then angel extras only after death (never while alive / rescued).
        ShowAngelAura();
    }

    /// <summary>Halo + wings only once perished; kept off living civilians.</summary>
    void ShowAngelAura()
    {
        if (!perished || rescued) return;
        var visual = transform.Find("Visual");
        Transform parent = visual != null ? visual : transform;
        if (parent.Find("AngelHalo") != null) return; // already applied

        EnsureAngelSprites();

        var halo = new GameObject("AngelHalo");
        halo.transform.SetParent(parent, false);
        halo.transform.localPosition = new Vector3(0f, 2.85f, 0f);
        halo.transform.localScale = new Vector3(0.85f, 0.28f, 1f);
        var haloSr = halo.AddComponent<SpriteRenderer>();
        haloSr.sprite = haloSprite;
        haloSr.color = HaloGold;
        haloSr.sortingOrder = 30;

        SpawnWing(parent, "AngelWingL", new Vector3(-0.95f, 1.55f, 0.05f), new Vector3(1.15f, 1.05f, 1f), flipX: true);
        SpawnWing(parent, "AngelWingR", new Vector3(0.95f, 1.55f, 0.05f), new Vector3(1.15f, 1.05f, 1f), flipX: false);
    }

    void SpawnWing(Transform parent, string name, Vector3 local, Vector3 scale, bool flipX)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = local;
        go.transform.localScale = scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = wingSprite;
        sr.color = WingWhite;
        sr.flipX = flipX;
        sr.sortingOrder = 18; // behind civilian body (20+)
    }

    static void EnsureAngelSprites()
    {
        if (haloSprite == null) haloSprite = BuildHaloSprite();
        if (wingSprite == null) wingSprite = BuildWingSprite();
    }

    static Sprite BuildHaloSprite()
    {
        const int w = 48, h = 48;
        var px = new Color[w * h];
        float cx = (w - 1) * 0.5f, cy = (h - 1) * 0.5f;
        float rOut = 18f, rIn = 13.5f;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float dx = x - cx, dy = y - cy;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            if (d <= rOut && d >= rIn)
            {
                float edge = 1f - Mathf.Abs(d - (rOut + rIn) * 0.5f) / ((rOut - rIn) * 0.5f);
                px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(edge));
            }
        }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        tex.SetPixels(px);
        tex.Apply(false, false);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 40f);
    }

    static Sprite BuildWingSprite()
    {
        // Right-facing wing silhouette (flipX for left). Soft feather lobes.
        const int w = 48, h = 56;
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float u = x / (float)(w - 1);
            float v = y / (float)(h - 1);
            // Teardrop / feather: wide near shoulder (left), taper to tip (right).
            float shoulder = 0.12f + 0.55f * Mathf.Sin(v * Mathf.PI);
            float tipTaper = 1f - Mathf.Pow(u, 1.35f);
            float half = shoulder * tipTaper;
            float mid = 0.5f + 0.08f * Mathf.Sin(u * 3.2f);
            if (Mathf.Abs(v - mid) <= half * 0.55f && u > 0.04f && u < 0.96f)
            {
                float a = 1f - Mathf.Abs(v - mid) / Mathf.Max(0.08f, half * 0.55f);
                a *= 0.55f + 0.45f * tipTaper;
                // Feather notches
                if (u > 0.35f && (Mathf.FloorToInt(v * 9f) % 2 == 0) && a < 0.55f)
                    a *= 0.35f;
                px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
            }
        }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        tex.SetPixels(px);
        tex.Apply(false, false);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.05f, 0.5f), 40f);
    }

    void BeginRescueWalk()
    {
        rescued = true;
        walkingToTruck = true;
        if (bubbleRoot != null) bubbleRoot.gameObject.SetActive(false);
        if (label != null) label.text = "";
    }

    void TickWalkToTruck()
    {
        // Allow upstairs rescues to descend toward ground truck height (not float mid-air).
        Vector3 target = truckTarget;
        Vector3 pos = transform.position;
        Vector3 next = Vector3.MoveTowards(pos, target, walkSpeed * Time.deltaTime);
        float dx = next.x - pos.x;
        if (Mathf.Abs(dx) > 0.001f)
        {
            var s = transform.localScale;
            s.x = Mathf.Abs(s.x) * (dx < 0f ? -1f : 1f);
            transform.localScale = s;
        }

        transform.position = next;
        if (label != null) label.text = "";
        AnimateLegs(Time.deltaTime);

        if (Vector2.Distance(new Vector2(next.x, next.y), new Vector2(target.x, target.y)) < 0.12f)
        {
            walkingToTruck = false;
            arrivedAtTruck = true;
            ResetLegs();
            if (label != null) label.text = "A SALVO";
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>())
            {
                if (sr == null || sr.color.a < 0.01f) continue;
                var c = sr.color;
                c.a = Mathf.Min(c.a, 0.55f);
                sr.color = c;
            }
        }
    }

    void AnimateLegs(float dt)
    {
        if (legL == null || legR == null) return;
        walkPhase += dt * walkAnimHz * Mathf.PI * 2f;
        float swing = Mathf.Sin(walkPhase) * 0.22f;
        float lift = Mathf.Abs(Mathf.Sin(walkPhase)) * 0.08f;
        legL.localPosition = legL0 + new Vector3(swing, lift, 0f);
        legR.localPosition = legR0 + new Vector3(-swing, Mathf.Abs(Mathf.Sin(walkPhase + Mathf.PI)) * 0.08f, 0f);
        if (shoeL != null) shoeL.localPosition = shoeL0 + new Vector3(swing, lift * 0.5f, 0f);
        if (shoeR != null) shoeR.localPosition = shoeR0 + new Vector3(-swing, Mathf.Abs(Mathf.Sin(walkPhase + Mathf.PI)) * 0.04f, 0f);
    }

    void ResetLegs()
    {
        if (legL != null) legL.localPosition = legL0;
        if (legR != null) legR.localPosition = legR0;
        if (shoeL != null) shoeL.localPosition = shoeL0;
        if (shoeR != null) shoeR.localPosition = shoeR0;
        walkPhase = 0f;
    }
}
