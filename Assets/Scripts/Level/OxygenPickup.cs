using UnityEngine;

/// <summary>
/// World O2 tank pickup — hold/press E near it to restore oxygen.
/// </summary>
public class OxygenPickup : MonoBehaviour
{
    [SerializeField] float interactRadius = 1.7f;
    [SerializeField] float refillAmount = 50f;
    [SerializeField] string labelName = "TANQUE O2 +50";
    [SerializeField] TextMesh label;

    bool taken;

    public bool IsTaken => taken;

    public void Configure(float amount, string displayName = null)
    {
        refillAmount = Mathf.Max(1f, amount);
        if (!string.IsNullOrEmpty(displayName))
            labelName = displayName;
        EnsureLabel();
        if (label != null) label.text = $"{labelName}\n[E] Tomar";
    }

    void Awake() => EnsureLabel();

    void EnsureLabel()
    {
        if (label != null) return;
        var go = new GameObject("O2PickupLabel");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 1.25f, 0f);
        label = go.AddComponent<TextMesh>();
        label.anchor = TextAnchor.LowerCenter;
        label.alignment = TextAlignment.Center;
        label.characterSize = 0.09f;
        label.fontSize = 34;
        label.color = new Color(0.45f, 0.85f, 1f);
        label.text = $"{labelName}\n[E] Tomar";
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 18;
    }

    void Update()
    {
        if (taken) return;

        var combat = FindObjectOfType<FirefighterCombatController>();
        if (combat == null || combat.Oxygen == null) return;

        bool near = Vector2.Distance(combat.transform.position, transform.position) <= interactRadius;
        if (label != null)
            label.text = near
                ? (RedlinePromptIcons.PreferPad ? $"{labelName}\nTouchpad Tomar" : $"{labelName}\n[E] Tomar")
                : labelName;

        bool take = near && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.R) ||
                             RedlineGamepad.TouchpadDown());
        if (!take) return;

        float gained = combat.Oxygen.AddOxygen(refillAmount);
        taken = true;
        LevelMedals.NotifyOxygenPickupUsed();
        GameplaySfx.NotifyO2Pickup();
        if (label != null)
            label.text = gained > 0.5f ? $"O2 +{gained:0}" : "O2 LLENO";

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
