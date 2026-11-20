using UnityEngine;

/// <summary>
/// Drives firefighter SpriteRenderer from Jorge's pixel sheet when available.
/// Poses: walk cycle, hose aim forward/up/down, extinguisher aim, collapse on lose.
/// Sheet includes tools in-pose — held-tool overlay is hidden while sheet is active.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class FirefighterVisualController : MonoBehaviour
{
    [SerializeField] FirefighterController movement;
    [SerializeField] FirefighterCombatController combat;
    [SerializeField] float walkFps = 8f;

    SpriteRenderer sr;
    float walkTimer;
    int walkFrame;
    bool sheetOk;

    public void Bind(FirefighterController move, FirefighterCombatController combatCtrl)
    {
        movement = move;
        combat = combatCtrl;
    }

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        sheetOk = FirefighterSpriteSheet.Ready;
        if (sheetOk)
        {
            var idle = FirefighterSpriteSheet.WalkFrame(0);
            if (idle != null) sr.sprite = idle;
            transform.localScale = new Vector3(1.7f, 1.7f, 1f);
        }
    }

    void LateUpdate()
    {
        if (!sheetOk || sr == null) return;
        if (movement == null) movement = GetComponentInParent<FirefighterController>();
        if (combat == null) combat = GetComponentInParent<FirefighterCombatController>();

        transform.localScale = new Vector3(1.7f, 1.7f, 1f);

        float facing = movement != null ? movement.Facing : 1f;
        sr.flipX = facing < 0f;

        bool lost = combat != null &&
                    ((combat.Heat != null && combat.Heat.Failed) ||
                     (combat.Oxygen != null && combat.Oxygen.Failed));

        if (lost)
        {
            var col = FirefighterSpriteSheet.Collapse;
            if (col != null) sr.sprite = col;
            return;
        }

        var eq = combat != null ? combat.Equipment : null;
        bool spraying = combat != null && combat.IsSpraying;
        float aim = combat != null ? combat.AimPitch : 0f;
        bool hose = eq == null || eq.ActiveTool == ToolKind.Hose;

        if (spraying || (eq != null && eq.IsUsing))
        {
            if (hose)
            {
                if (aim > 0.2f) sr.sprite = FirefighterSpriteSheet.HoseUp ?? FirefighterSpriteSheet.HoseForward;
                else if (aim < -0.2f) sr.sprite = FirefighterSpriteSheet.HoseDown ?? FirefighterSpriteSheet.HoseForward;
                else sr.sprite = FirefighterSpriteSheet.HoseForward ?? FirefighterSpriteSheet.WalkFrame(0);
            }
            else
            {
                if (aim > 0.2f) sr.sprite = FirefighterSpriteSheet.ExtUp ?? FirefighterSpriteSheet.ExtForward;
                else if (aim < -0.2f) sr.sprite = FirefighterSpriteSheet.ExtDown ?? FirefighterSpriteSheet.ExtForward;
                else sr.sprite = FirefighterSpriteSheet.ExtForward ?? FirefighterSpriteSheet.WalkFrame(0);
            }
            return;
        }

        // Walk / idle
        float speed = 0f;
        if (movement != null && movement.Body != null)
            speed = Mathf.Abs(movement.Body.velocity.x);

        if (speed > 0.15f)
        {
            walkTimer += Time.deltaTime * walkFps;
            if (walkTimer >= 1f)
            {
                walkTimer -= 1f;
                walkFrame = (walkFrame + 1) % 5;
            }
            var wf = FirefighterSpriteSheet.WalkFrame(walkFrame);
            if (wf != null) sr.sprite = wf;
        }
        else
        {
            walkFrame = 0;
            var idle = hose
                ? (FirefighterSpriteSheet.HoseForward ?? FirefighterSpriteSheet.WalkFrame(0))
                : (FirefighterSpriteSheet.ExtForward ?? FirefighterSpriteSheet.WalkFrame(0));
            if (idle != null) sr.sprite = idle;
        }
    }
}
