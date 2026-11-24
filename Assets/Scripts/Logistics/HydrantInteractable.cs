using UnityEngine;

/// <summary>
/// Hydrant interaction: hold Interact (E / Hold) near hydrant to SUPPLY truck tank.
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
        // High local Y so label stays readable when the prop is scaled down (e.g. ×0.3375).
        go.transform.localPosition = new Vector3(0f, 3.2f, 0f);
        label = go.AddComponent<TextMesh>();
        label.anchor = TextAnchor.LowerCenter;
        label.alignment = TextAlignment.Center;
        label.characterSize = 0.11f;
        label.fontSize = 42;
        label.color = new Color(0.4f, 0.75f, 1f);
        label.text = SpanishLabels ? "HIDRANTE\n[E] Mantén" : "HYDRANT\n[E] Hold";
    }

    void Update()
    {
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
            label.text = SpanishLabels ? "HIDRANTE\n[E] Mantén" : "HYDRANT\n[E] Hold";
        else
            label.text = SpanishLabels ? "HIDRANTE" : "HYDRANT";
    }

    public bool TryInteract(bool holdInteract)
    {
        if (!AllowInteract || !playerInRange || truck == null) return false;
        if (holdInteract)
        {
            truck.BeginSupply();
            return true;
        }

        truck.EndSupply();
        return false;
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
            playerInRange = false;
            if (truck != null)
                truck.EndSupply();
        }
    }
}
