using UnityEngine;

/// <summary>
/// Level 2 furniture/debris: solid hitbox until the axe (ExtB / [3]) lands enough swings.
/// No world labels — first dresser may announce break via AnnounceBreakToast.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class DestructibleObstacle : MonoBehaviour
{
    [SerializeField] int hitsRequired = 2;
    [SerializeField] Collider2D blockCollider;
    /// <summary>When true, destroy toast is "se rompió la cómoda" (first dresser only).</summary>
    [SerializeField] bool announceBreakToast;

    int hits;
    bool destroyed;

    public bool IsDestroyed => destroyed;
    public int HitsRemaining => Mathf.Max(0, hitsRequired - hits);
    public bool AnnounceBreakToast => announceBreakToast;

    public void Configure(int requiredHits, bool spacePromptInLabel = true, bool announceBreak = false)
    {
        hitsRequired = Mathf.Max(1, requiredHits);
        // spacePromptInLabel kept for call-site compat; world labels removed.
        announceBreakToast = announceBreak;
    }

    void Awake()
    {
        if (blockCollider == null) blockCollider = GetComponent<Collider2D>();
    }

    /// <summary>Apply one axe hit. Returns true if this swing destroyed the obstacle.</summary>
    public bool TryAxeHit()
    {
        if (destroyed) return false;
        hits++;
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
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
            sr.enabled = false;
        foreach (var mr in GetComponentsInChildren<MeshRenderer>(true))
            mr.enabled = false;
        Destroy(gameObject);
    }
}
