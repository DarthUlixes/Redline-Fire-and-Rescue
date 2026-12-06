using UnityEngine;

/// <summary>
/// Hydrant interaction: hold [R] or DualShock touchpad near hydrant to SUPPLY truck tank.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class HydrantInteractable : MonoBehaviour
{
    [SerializeField] TruckWaterSystem truck;

    TextMesh label;
    bool playerInRange;

    public bool PlayerInRange => playerInRange;
    public TruckWaterSystem Truck => truck;

    /// <summary>When false, supply cannot start (tutorial gating).</summary>
    public bool AllowInteract { get; set; } = true;

    /// <summary>Spanish world label for Level 1.</summary>
    public bool SpanishLabels { get; set; }

    public void BindTruck(TruckWaterSystem water)
    {
        truck = water;
    }

    void Awake()
    {
        var col = GetComponent<Collider2D>();
        col.isTrigger = true;

        var go = new GameObject("HydrantLabel");
        go.transform.SetParent(transform, false);
        // Counter parent HydrantScale so label isn't shrunk with the prop.
        float inv = 1f / Mathf.Max(0.05f, Mathf.Abs(transform.localScale.x));
        go.transform.localScale = new Vector3(inv, inv, 1f);
        // Sit just above hydrant crown (world ~1.15); smaller type so full word stays on-screen.
        go.transform.localPosition = new Vector3(0f, 1.15f * inv, 0f);
        label = go.AddComponent<TextMesh>();
        label.anchor = TextAnchor.LowerCenter;
        label.alignment = TextAlignment.Center;
        label.characterSize = 0.11f;
        label.fontSize = 36;
        label.color = new Color(0.45f, 0.85f, 1f, 1f);
        label.text = SpanishLabels ? "HIDRANTE\n[R] Mantén" : "HYDRANT\n[R] Hold";
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sortingOrder = 20;
            // Avoid frustum / wall panels eating the glyph edges.
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    void Update()
    {
        // Re-probe range each frame so repeat visits still register after first refill.
        RefreshPlayerInRange();

        if (label == null || truck == null) return;
        if (!AllowInteract)
        {
            label.text = SpanishLabels ? "HIDRANTE" : "HYDRANT";
            return;
        }
        if (truck.IsSupplying)
            label.text = SpanishLabels
                ? $"ABASTECIENDO\n{Mathf.RoundToInt(truck.SupplyProgress * 100f)}%"
                : $"SUPPLYING\n{Mathf.RoundToInt(truck.SupplyProgress * 100f)}%";
        else if (playerInRange)
        {
            bool pad = RedlinePromptIcons.PreferPad;
            if (SpanishLabels)
                label.text = pad ? "HIDRANTE\nTouchpad Mantén" : "HIDRANTE\n[R] Mantén";
            else
                label.text = pad ? "HYDRANT\nHold Touchpad" : "HYDRANT\n[R] Hold";
        }
        else
            label.text = SpanishLabels ? "HIDRANTE" : "HYDRANT";
    }

    public bool TryInteract(bool holdInteract)
    {
        if (!AllowInteract || truck == null) return false;
        RefreshPlayerInRange();
        if (!playerInRange)
        {
            truck.EndSupply();
            return false;
        }

        if (holdInteract)
        {
            truck.BeginSupply();
            return true;
        }

        truck.EndSupply();
        return false;
    }

    void RefreshPlayerInRange()
    {
        var col = GetComponent<Collider2D>();
        if (col == null) return;
        var filter = new ContactFilter2D { useTriggers = true, useLayerMask = false };
        var hits = new Collider2D[8];
        int n = col.OverlapCollider(filter, hits);
        bool found = false;
        for (int i = 0; i < n; i++)
        {
            if (hits[i] == null) continue;
            if (hits[i].GetComponent<FirefighterController>() != null ||
                hits[i].GetComponentInParent<FirefighterController>() != null)
            {
                found = true;
                break;
            }
        }
        if (!found && playerInRange && truck != null)
            truck.EndSupply();
        playerInRange = found;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<FirefighterController>() != null ||
            other.GetComponentInParent<FirefighterController>() != null)
            playerInRange = true;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponent<FirefighterController>() != null ||
            other.GetComponentInParent<FirefighterController>() != null)
        {
            // Defer to RefreshPlayerInRange — may still overlap another collider on the player.
            RefreshPlayerInRange();
            if (!playerInRange && truck != null)
                truck.EndSupply();
        }
    }
}
