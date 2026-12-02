using UnityEngine;

/// <summary>
/// Level 2 furniture/debris: solid hitbox until the axe (ExtB / [3]) lands enough swings.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class DestructibleObstacle : MonoBehaviour
{
    [SerializeField] int hitsRequired = 2;
    [SerializeField] Collider2D blockCollider;
    [SerializeField] bool showSpaceInLabel = true;
    /// <summary>When true, destroy toast is "se rompió la cómoda" (first dresser only).</summary>
    [SerializeField] bool announceBreakToast;
    [SerializeField] TextMesh label;

    int hits;
    bool destroyed;

    public bool IsDestroyed => destroyed;
    public int HitsRemaining => Mathf.Max(0, hitsRequired - hits);
    public bool AnnounceBreakToast => announceBreakToast;

    public void Configure(int requiredHits, bool spacePromptInLabel = true, bool announceBreak = false)
    {
        hitsRequired = Mathf.Max(1, requiredHits);
        showSpaceInLabel = spacePromptInLabel;
        announceBreakToast = announceBreak;
        RefreshLabel();
    }

    void Awake()
    {
        if (blockCollider == null) blockCollider = GetComponent<Collider2D>();
        EnsureLabel();
    }

    void EnsureLabel()
    {
        if (label != null) return;
        var go = new GameObject("ObstacleLabel");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 1.05f, 0f);
        label = go.AddComponent<TextMesh>();
        label.anchor = TextAnchor.LowerCenter;
        label.alignment = TextAlignment.Center;
        label.characterSize = 0.08f;
        label.fontSize = 32;
        label.color = new Color(0.95f, 0.82f, 0.45f);
        RefreshLabel();
    }

    void RefreshLabel()
    {
        if (label == null) return;
        if (destroyed)
        {
            label.text = "";
            return;
        }
        string how = showSpaceInLabel ? "Hacha [3]+Espacio" : "Hacha [3]";
        label.text = hitsRequired <= 1
            ? $"OBSTÁCULO\n{how}"
            : $"OBSTÁCULO ({HitsRemaining})\n{how}";
    }

    /// <summary>Apply one axe hit. Returns true if this swing destroyed the obstacle.</summary>
    public bool TryAxeHit()
    {
        if (destroyed) return false;
        hits++;
        RefreshLabel();
        if (hits < hitsRequired)
        {
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
                sr.color = Color.Lerp(sr.color, Color.white, 0.45f);
            return false;
        }

        DestroyObstacle();
        return true;
    }

    void DestroyObstacle()
    {
        destroyed = true;
        if (blockCollider != null)
            blockCollider.enabled = false;
        // Full vanish — all child visuals (body, drawers, knobs, label).
        if (label != null) label.text = "";
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
            sr.enabled = false;
        foreach (var mr in GetComponentsInChildren<MeshRenderer>(true))
            mr.enabled = false;
        Destroy(gameObject);
    }
}
