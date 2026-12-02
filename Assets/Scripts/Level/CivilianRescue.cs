using UnityEngine;

/// <summary>
/// Level 2 civilian: polished standing figure with readable "ayuda!!!" comic bubble;
/// hold E to rescue, then walks to the truck.
/// </summary>
public class CivilianRescue : MonoBehaviour
{
    [SerializeField] float interactRadius = 1.7f;
    [SerializeField] float rescueSeconds = 1.4f;
    [SerializeField] float walkSpeed = 3.4f;
    [SerializeField] Vector3 truckTarget = new Vector3(1.4f, 0.05f, 0f);

    TextMesh label;
    Transform bubbleRoot;
    TextMesh bubbleText;
    TextMesh[] bubbleOutline;
    float progress;
    bool rescued;
    bool walkingToTruck;
    bool arrivedAtTruck;
    float bubbleBob;

    static readonly Color BubbleFill = new Color(1f, 0.96f, 0.78f, 1f);
    static readonly Color BubbleEdge = new Color(0.12f, 0.1f, 0.08f, 1f);
    static readonly Color TextDark = new Color(0.08f, 0.06f, 0.05f, 1f);

    public bool IsRescued => rescued;
    public bool ArrivedAtTruck => arrivedAtTruck;
    public float Progress => progress;

    public void BindTruckTarget(Vector3 worldPos)
    {
        truckTarget = worldPos;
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
        go.transform.localPosition = new Vector3(0f, -0.2f, 0f);
        label = go.AddComponent<TextMesh>();
        label.anchor = TextAnchor.UpperCenter;
        label.alignment = TextAlignment.Center;
        label.characterSize = 0.08f;
        label.fontSize = 32;
        label.color = new Color(0.95f, 0.88f, 0.35f);
        label.text = "";
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 22;
    }

    void EnsureHelpBubble()
    {
        if (bubbleRoot != null) return;

        bubbleRoot = new GameObject("HelpBubble").transform;
        bubbleRoot.SetParent(transform, false);
        bubbleRoot.localPosition = new Vector3(0.25f, 2.15f, 0f);

        // Dark outline plate then cream fill — readable on light walls.
        MakeBubblePlate("BubbleEdge", Vector3.zero, new Vector3(1.72f, 0.82f, 1f), BubbleEdge, 20);
        MakeBubblePlate("BubbleFill", Vector3.zero, new Vector3(1.58f, 0.70f, 1f), BubbleFill, 21);

        var tailEdge = MakeBubblePlate("TailEdge", new Vector3(-0.18f, -0.48f, 0f), new Vector3(0.28f, 0.28f, 1f), BubbleEdge, 19);
        tailEdge.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        var tailFill = MakeBubblePlate("TailFill", new Vector3(-0.18f, -0.46f, 0f), new Vector3(0.2f, 0.2f, 1f), BubbleFill, 20);
        tailFill.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

        // Black outline copies behind dark text (TextMesh has no native outline).
        bubbleOutline = new TextMesh[4];
        Vector3[] offs = { new Vector3(0.03f, 0f, 0f), new Vector3(-0.03f, 0f, 0f), new Vector3(0f, 0.03f, 0f), new Vector3(0f, -0.03f, 0f) };
        for (int i = 0; i < 4; i++)
            bubbleOutline[i] = MakeBubbleText($"Outline{i}", offs[i], Color.black, 23);

        bubbleText = MakeBubbleText("BubbleText", Vector3.zero, TextDark, 24);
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
        tm.characterSize = 0.09f;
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
        bubbleBob += Time.deltaTime * 3.2f;
        if (bubbleRoot != null && !rescued)
            bubbleRoot.localPosition = new Vector3(0.25f, 2.15f + Mathf.Sin(bubbleBob) * 0.06f, 0f);

        if (walkingToTruck)
        {
            TickWalkToTruck();
            return;
        }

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
            if (label != null) label.text = near ? "[E] Rescatar" : "";
            SetBubbleCopy("ayuda!!!");
        }
    }

    void BeginRescueWalk()
    {
        rescued = true;
        walkingToTruck = true;
        if (bubbleRoot != null) bubbleRoot.gameObject.SetActive(false);
        if (label != null) label.text = "→ camión";
    }

    void TickWalkToTruck()
    {
        Vector3 target = truckTarget;
        target.y = transform.position.y;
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
        if (label != null) label.text = "→ camión";

        if (Vector2.Distance(new Vector2(next.x, next.y), new Vector2(target.x, target.y)) < 0.12f)
        {
            walkingToTruck = false;
            arrivedAtTruck = true;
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
}
