using UnityEngine;

/// <summary>
/// Level 2 outdoor pickup: walk near / press E to fill Ext A after the fire truck.
/// </summary>
public class ExtinguisherPickup : MonoBehaviour
{
    [SerializeField] float interactRadius = 1.55f;
    [SerializeField] float refillAmount = 200f;
    [SerializeField] TextMesh label;

    bool taken;

    public bool IsTaken => taken;

    public void Configure(float amount)
    {
        refillAmount = Mathf.Max(1f, amount);
    }

    void Awake()
    {
        EnsureLabel();
    }

    void EnsureLabel()
    {
        if (label != null) return;
        var go = new GameObject("PickupLabel");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 1.15f, 0f);
        label = go.AddComponent<TextMesh>();
        label.anchor = TextAnchor.LowerCenter;
        label.alignment = TextAlignment.Center;
        label.characterSize = 0.09f;
        label.fontSize = 36;
        label.color = new Color(0.95f, 0.55f, 0.35f);
        label.text = "EXTINTOR\n[E] Tomar";
    }

    void Update()
    {
        if (taken) return;

        var combat = FindObjectOfType<FirefighterCombatController>();
        if (combat == null || combat.Equipment == null) return;

        bool near = Vector2.Distance(combat.transform.position, transform.position) <= interactRadius;
        if (label != null)
            label.text = near ? "EXTINTOR\n[E] Tomar" : "EXTINTOR";

        // Key-down only — avoid fighting nozzle [E] toggle while walking past.
        bool take = near && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.R));
        if (!take) return;

        var tools = combat.Equipment.Tools;
        for (int i = 0; i < tools.Length; i++)
        {
            if (tools[i].kind != ToolKind.ExtA) continue;
            tools[i].charge = Mathf.Min(tools[i].maxCharge, tools[i].charge + refillAmount);
            break;
        }

        taken = true;
        if (label != null) label.text = "¡TOMADO!";
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            var c = sr.color;
            c.a = 0.2f;
            sr.color = c;
        }
        Destroy(gameObject, 0.45f);
    }
}
