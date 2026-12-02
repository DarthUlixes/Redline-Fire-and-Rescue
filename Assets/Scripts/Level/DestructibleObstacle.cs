using UnityEngine;

/// <summary>
/// Level 2 furniture/debris: solid hitbox until the axe (ExtB / [3]) lands enough swings.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class DestructibleObstacle : MonoBehaviour
{
    [SerializeField] int hitsRequired = 2;
    [SerializeField] Collider2D blockCollider;
    [SerializeField] SpriteRenderer visual;
    [SerializeField] TextMesh label;

    int hits;
    bool destroyed;

    public bool IsDestroyed => destroyed;
    public int HitsRemaining => Mathf.Max(0, hitsRequired - hits);

    public void Configure(int requiredHits)
    {
        hitsRequired = Mathf.Max(1, requiredHits);
    }

    void Awake()
    {
        if (blockCollider == null) blockCollider = GetComponent<Collider2D>();
        if (visual == null) visual = GetComponent<SpriteRenderer>();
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
        label.text = hitsRequired <= 1
            ? "OBSTÁCULO\nHacha [3]+Espacio"
            : $"OBSTÁCULO ({HitsRemaining})\nHacha [3]+Espacio";
    }

    /// <summary>Apply one axe hit. Returns true if this swing destroyed the obstacle.</summary>
    public bool TryAxeHit()
    {
        if (destroyed) return false;
        hits++;
        RefreshLabel();
        if (hits < hitsRequired)
        {
            // Brief flash on hit.
            if (visual != null)
                visual.color = Color.Lerp(visual.color, Color.white, 0.45f);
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
        if (visual != null)
        {
            var c = visual.color;
            c.a = 0.15f;
            visual.color = c;
        }
        RefreshLabel();
        // Soft remove after a beat so the flash is readable.
        Destroy(gameObject, 0.35f);
    }
}
