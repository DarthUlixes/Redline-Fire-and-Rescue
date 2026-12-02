using UnityEngine;

/// <summary>
/// Level 2 civilian: approach and hold E/R to rescue (safe extraction).
/// </summary>
public class CivilianRescue : MonoBehaviour
{
    [SerializeField] float interactRadius = 1.6f;
    [SerializeField] float rescueSeconds = 1.4f;

    TextMesh label;
    float progress;
    bool rescued;

    public bool IsRescued => rescued;
    public float Progress => progress;

    void Awake()
    {
        var go = new GameObject("CivilianLabel");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        label = go.AddComponent<TextMesh>();
        label.anchor = TextAnchor.LowerCenter;
        label.alignment = TextAlignment.Center;
        label.characterSize = 0.1f;
        label.fontSize = 40;
        label.color = new Color(0.95f, 0.9f, 0.55f);
        label.text = "CIVIL\n[E] Rescatar";
    }

    void Update()
    {
        if (rescued)
        {
            label.text = "¡RESCATADO!";
            return;
        }

        var player = FindObjectOfType<FirefighterController>();
        bool near = player != null &&
                    Vector2.Distance(player.transform.position, transform.position) <= interactRadius;
        bool hold = Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.R);

        if (near && hold)
        {
            progress += Time.deltaTime / Mathf.Max(0.2f, rescueSeconds);
            label.text = $"RESCATANDO\n{Mathf.Clamp01(progress) * 100f:0}%";
            if (progress >= 1f)
            {
                rescued = true;
                label.text = "¡RESCATADO!";
                // Move civilian off the danger lane.
                transform.position = new Vector3(transform.position.x - 2.5f, transform.position.y, 0f);
            }
        }
        else
        {
            progress = Mathf.MoveTowards(progress, 0f, Time.deltaTime * 0.6f);
            label.text = near ? "CIVIL\n[E] Rescatar" : "CIVIL";
        }
    }
}
