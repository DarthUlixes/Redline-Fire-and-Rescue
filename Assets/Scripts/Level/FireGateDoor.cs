using UnityEngine;

/// <summary>
/// Blocking door that opens only after a required fire is extinguished.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class FireGateDoor : MonoBehaviour
{
    [SerializeField] FireSource requiredFire;
    [SerializeField] Collider2D blockCollider;
    [SerializeField] SpriteRenderer doorVisual;
    [SerializeField] TextMesh label;

    bool open;

    public bool IsOpen => open;

    public void Bind(FireSource fire)
    {
        requiredFire = fire;
        if (blockCollider == null) blockCollider = GetComponent<Collider2D>();
        if (doorVisual == null) doorVisual = GetComponent<SpriteRenderer>();
        EnsureLabel();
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
    }

    void Update()
    {
        if (open) return;
        if (requiredFire != null && requiredFire.IsExtinguished)
            Open();
        else if (label != null)
            label.text = "PUERTA BLOQUEADA\nApaga el fuego cercano";
    }

    void Open()
    {
        open = true;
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
