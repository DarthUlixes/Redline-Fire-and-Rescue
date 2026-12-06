using UnityEngine;

/// <summary>
/// World pickup that fills a chosen extinguisher slot (Ext A or Class B / Ext C).
/// </summary>
public class ExtinguisherPickup : MonoBehaviour
{
    [SerializeField] float interactRadius = 1.55f;
    [SerializeField] float refillAmount = 200f;
    [SerializeField] ToolKind fillKind = ToolKind.ExtA;
    [SerializeField] string labelName = "EXTINTOR";
    [SerializeField] TextMesh label;

    bool taken;

    public bool IsTaken => taken;

    public void Configure(ToolKind kind, float amount, string displayName)
    {
        fillKind = kind;
        refillAmount = Mathf.Max(1f, amount);
        if (!string.IsNullOrEmpty(displayName))
            labelName = displayName;
        EnsureLabel();
        if (label != null) label.text = $"{labelName}\n[E] Tomar";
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
        label.text = $"{labelName}\n[E] Tomar";
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 18;
    }

    void Update()
    {
        if (taken) return;

        var combat = FindObjectOfType<FirefighterCombatController>();
        if (combat == null || combat.Equipment == null) return;

        bool near = Vector2.Distance(combat.transform.position, transform.position) <= interactRadius;
        if (label != null)
            label.text = near
                ? (RedlinePromptIcons.PreferPad ? $"{labelName}\nTouchpad Tomar" : $"{labelName}\n[E] Tomar")
                : labelName;

        bool take = near && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.R) ||
                             RedlineGamepad.TouchpadDown());
        if (!take) return;

        var tools = combat.Equipment.Tools;
        for (int i = 0; i < tools.Length; i++)
        {
            if (tools[i].kind != fillKind) continue;
            tools[i].maxCharge = Mathf.Max(tools[i].maxCharge, refillAmount);
            tools[i].charge = Mathf.Min(tools[i].maxCharge, refillAmount);
            break;
        }

        // Auto-equip Class B when picked for the boss fight.
        if (fillKind == ToolKind.ExtC)
            combat.Equipment.Select(ToolKind.ExtC);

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
