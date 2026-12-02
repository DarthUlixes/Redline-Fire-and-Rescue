using UnityEngine;

/// <summary>
/// Level 2 civilian: standing figure with "ayuda!!!" comic bubble; hold E to rescue, then walks to the truck.
/// </summary>
public class CivilianRescue : MonoBehaviour
{
    [SerializeField] float interactRadius = 1.7f;
    [SerializeField] float rescueSeconds = 1.4f;
    [SerializeField] float walkSpeed = 3.4f;
    [SerializeField] Vector3 truckTarget = new Vector3(1.4f, 0.05f, 0f);

    TextMesh label;
    Transform bubbleRoot;
    SpriteRenderer bubbleBg;
    TextMesh bubbleText;
    float progress;
    bool rescued;
    bool walkingToTruck;
    bool arrivedAtTruck;
    float bubbleBob;

    public bool IsRescued => rescued;
    public bool ArrivedAtTruck => arrivedAtTruck;
    public float Progress => progress;

    public void BindTruckTarget(Vector3 worldPos)
    {
        truckTarget = worldPos;
    }

    void Awake()
    {
        EnsureStandingVisual();
        EnsureHelpBubble();
        EnsurePromptLabel();
    }

    void EnsureStandingVisual()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;
        // Tall standing silhouette (legs + torso tint via scale/color already set by builder).
        sr.drawMode = SpriteDrawMode.Simple;
    }

    void EnsurePromptLabel()
    {
        if (label != null) return;
        var go = new GameObject("CivilianPrompt");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, -0.15f, 0f);
        label = go.AddComponent<TextMesh>();
        label.anchor = TextAnchor.UpperCenter;
        label.alignment = TextAlignment.Center;
        label.characterSize = 0.08f;
        label.fontSize = 32;
        label.color = new Color(0.95f, 0.9f, 0.55f);
        label.text = "";
    }

    void EnsureHelpBubble()
    {
        if (bubbleRoot != null) return;

        bubbleRoot = new GameObject("HelpBubble").transform;
        bubbleRoot.SetParent(transform, false);
        bubbleRoot.localPosition = new Vector3(0.15f, 2.05f, 0f);

        var bgGo = new GameObject("BubbleBg");
        bgGo.transform.SetParent(bubbleRoot, false);
        bgGo.transform.localPosition = Vector3.zero;
        bgGo.transform.localScale = new Vector3(1.55f, 0.72f, 1f);
        bubbleBg = bgGo.AddComponent<SpriteRenderer>();
        bubbleBg.sprite = GreyboxSpriteUtil.White;
        bubbleBg.color = new Color(1f, 1f, 1f, 0.94f);
        bubbleBg.sortingOrder = 20;

        // Tail under bubble
        var tail = new GameObject("BubbleTail");
        tail.transform.SetParent(bubbleRoot, false);
        tail.transform.localPosition = new Vector3(-0.15f, -0.42f, 0f);
        tail.transform.localScale = new Vector3(0.22f, 0.22f, 1f);
        tail.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        var tailSr = tail.AddComponent<SpriteRenderer>();
        tailSr.sprite = GreyboxSpriteUtil.White;
        tailSr.color = new Color(1f, 1f, 1f, 0.94f);
        tailSr.sortingOrder = 19;

        var textGo = new GameObject("BubbleText");
        textGo.transform.SetParent(bubbleRoot, false);
        textGo.transform.localPosition = new Vector3(0f, 0.02f, -0.01f);
        bubbleText = textGo.AddComponent<TextMesh>();
        bubbleText.anchor = TextAnchor.MiddleCenter;
        bubbleText.alignment = TextAlignment.Center;
        bubbleText.characterSize = 0.085f;
        bubbleText.fontSize = 42;
        bubbleText.fontStyle = FontStyle.Bold;
        bubbleText.color = new Color(0.12f, 0.1f, 0.1f, 1f);
        bubbleText.text = "ayuda!!!";
    }

    void Update()
    {
        bubbleBob += Time.deltaTime * 3.2f;
        if (bubbleRoot != null && !rescued)
            bubbleRoot.localPosition = new Vector3(0.15f, 2.05f + Mathf.Sin(bubbleBob) * 0.06f, 0f);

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
            if (bubbleText != null) bubbleText.text = "gracias…";
            if (progress >= 1f)
                BeginRescueWalk();
        }
        else
        {
            progress = Mathf.MoveTowards(progress, 0f, Time.deltaTime * 0.6f);
            if (label != null) label.text = near ? "[E] Rescatar" : "";
            if (bubbleText != null) bubbleText.text = "ayuda!!!";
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
            // Flip whole standing figure (children included).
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
                if (sr == null) continue;
                var c = sr.color;
                c.a = Mathf.Min(c.a, 0.55f);
                // Keep prompt/bubble faded if any linger.
                if (sr.color.a > 0.01f) sr.color = c;
            }
        }
    }
}
