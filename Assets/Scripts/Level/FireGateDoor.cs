using UnityEngine;

/// <summary>
/// Blocking door that opens only after required fire(s) are extinguished.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class FireGateDoor : MonoBehaviour
{
    [SerializeField] FireSource requiredFire;
    [SerializeField] FireSource[] requiredFires;
    [SerializeField] Collider2D blockCollider;
    [SerializeField] SpriteRenderer doorVisual;
    [SerializeField] TextMesh label;
    [SerializeField] string lockedHint = "PUERTA BLOQUEADA\nApaga el fuego cercano";

    bool open;

    public bool IsOpen => open;
    public float GateX => transform.position.x;

    public void Bind(FireSource fire)
    {
        requiredFire = fire;
        requiredFires = fire != null ? new[] { fire } : null;
        if (blockCollider == null) blockCollider = GetComponent<Collider2D>();
        if (doorVisual == null) doorVisual = GetComponent<SpriteRenderer>();
        EnsureLabel();
    }

    /// <summary>Open only when every listed fire is extinguished.</summary>
    public void BindAll(params FireSource[] fires)
    {
        requiredFires = fires;
        requiredFire = fires != null && fires.Length > 0 ? fires[0] : null;
        if (blockCollider == null) blockCollider = GetComponent<Collider2D>();
        if (doorVisual == null) doorVisual = GetComponent<SpriteRenderer>();
        EnsureLabel();
    }

    public void SetLockedHint(string hint)
    {
        if (!string.IsNullOrEmpty(hint))
            lockedHint = hint;
    }

    /// <summary>
    /// Closed door blocks hose/agents from outside hitting fires past the gate (and vice versa).
    /// </summary>
    public bool BlocksLineTo(Vector2 from, Vector2 to)
    {
        if (open) return false;
        float dx = GateX;
        return (from.x < dx && to.x > dx) || (from.x > dx && to.x < dx);
    }

    bool AllRequiredOut()
    {
        if (requiredFires != null && requiredFires.Length > 0)
        {
            for (int i = 0; i < requiredFires.Length; i++)
            {
                if (requiredFires[i] == null) continue;
                if (!requiredFires[i].IsExtinguished) return false;
            }
            return true;
        }
        return requiredFire != null && requiredFire.IsExtinguished;
    }

    int RemainingRequired()
    {
        int n = 0;
        if (requiredFires != null)
        {
            for (int i = 0; i < requiredFires.Length; i++)
                if (requiredFires[i] != null && !requiredFires[i].IsExtinguished) n++;
            return n;
        }
        return requiredFire != null && !requiredFire.IsExtinguished ? 1 : 0;
    }

    void EnsureLabel()
    {
        if (label != null) return;
        var go = new GameObject("DoorLabel");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        label = go.AddComponent<TextMesh>();
        label.anchor = TextAnchor.LowerCenter;
        label.alignment = TextAlignment.Center;
        label.characterSize = 0.09f;
        label.fontSize = 36;
        label.color = new Color(1f, 0.7f, 0.35f);
        label.text = "PUERTA\nApaga el fuego";
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 18;
    }

    void Update()
    {
        if (open) return;
        if (AllRequiredOut())
            Open();
        else if (label != null)
        {
            int left = RemainingRequired();
            label.text = left > 1
                ? $"{lockedHint}\n({left} focos)"
                : lockedHint;
        }
    }

    void Open()
    {
        open = true;
        GameplaySfx.NotifyDoorOpen();
        if (blockCollider != null)
        {
            blockCollider.enabled = false;
            blockCollider.isTrigger = true;
        }
        if (doorVisual != null)
        {
            var c = doorVisual.color;
            c.a = 0.25f;
            doorVisual.color = c;
        }
        if (label != null)
            label.text = "PUERTA ABIERTA";
    }
}
