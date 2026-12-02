using UnityEngine;

/// <summary>
/// Drives firefighter SpriteRenderer from procedural <see cref="FirefighterPixelArt"/> poses.
/// Never loads the concept JPG sheet.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class FirefighterVisualController : MonoBehaviour
{
    [SerializeField] FirefighterController movement;
    [SerializeField] FirefighterCombatController combat;
    [SerializeField] float walkFps = 9f;
    [SerializeField] float visualScale = FirefighterPixelArt.RecommendedVisualScale;

    SpriteRenderer sr;
    float walkTimer;
    int walkFrame;

    public void Bind(FirefighterController move, FirefighterCombatController combatCtrl)
    {
        movement = move;
        combat = combatCtrl;
    }

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        sr.sprite = FirefighterPixelArt.HoseForward;
        transform.localScale = new Vector3(visualScale, visualScale, 1f);
    }

    void LateUpdate()
    {
        if (sr == null) return;
        if (movement == null) movement = GetComponentInParent<FirefighterController>();
        if (combat == null) combat = GetComponentInParent<FirefighterCombatController>();

        transform.localScale = new Vector3(visualScale, visualScale, 1f);

        float facing = movement != null ? movement.Facing : 1f;
        sr.flipX = facing < 0f;

        bool lost = combat != null &&
                    ((combat.Heat != null && combat.Heat.Failed) ||
                     (combat.Oxygen != null && combat.Oxygen.Failed));

        if (lost)
        {
            sr.sprite = FirefighterPixelArt.Collapse;
            return;
        }

        var eq = combat != null ? combat.Equipment : null;
        bool axe = eq != null && eq.ActiveTool == ToolKind.ExtB;
        bool extinguisher = eq != null &&
                            (eq.ActiveTool == ToolKind.ExtA || eq.ActiveTool == ToolKind.ExtC);
        bool spraying = combat != null && (combat.IsSpraying || (eq != null && eq.IsUsing && !axe));
        float aim = combat != null ? combat.AimPitch : 0f;
        bool hose = eq == null || eq.ActiveTool == ToolKind.Hose;

        if (axe && combat != null && combat.IsSwingingAxe)
        {
            sr.sprite = FirefighterPixelArt.AxeSwing;
            return;
        }

        if (spraying)
        {
            if (hose)
            {
                if (aim > 0.2f) sr.sprite = FirefighterPixelArt.HoseUp;
                else if (aim < -0.2f) sr.sprite = FirefighterPixelArt.HoseDown;
                else sr.sprite = FirefighterPixelArt.HoseForward;
            }
            else
            {
                if (aim > 0.2f) sr.sprite = FirefighterPixelArt.ExtUp;
                else if (aim < -0.2f) sr.sprite = FirefighterPixelArt.ExtDown;
                else sr.sprite = FirefighterPixelArt.ExtForward;
            }
            return;
        }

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
            if (axe) sr.sprite = FirefighterPixelArt.AxeWalk(walkFrame);
            else if (extinguisher) sr.sprite = FirefighterPixelArt.ExtWalk(walkFrame);
            else sr.sprite = FirefighterPixelArt.Walk(walkFrame);
        }
        else
        {
            walkFrame = 0;
            if (axe) sr.sprite = FirefighterPixelArt.AxeIdle;
            else if (extinguisher) sr.sprite = FirefighterPixelArt.ExtForward;
            else sr.sprite = hose ? FirefighterPixelArt.HoseForward : FirefighterPixelArt.ExtForward;
        }
    }
}
