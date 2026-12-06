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
    [SerializeField] bool beatrizNoMask;

    SpriteRenderer sr;
    float walkTimer;
    int walkFrame;

    public void Bind(FirefighterController move, FirefighterCombatController combatCtrl)
    {
        movement = move;
        combat = combatCtrl;
    }

    /// <summary>Balada Beatriz: open face + helmet, no gas mask / no ponytail.</summary>
    public void SetBeatrizNoMask(bool on)
    {
        beatrizNoMask = on;
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr != null)
            sr.sprite = on ? FirefighterPixelArt.HoseForwardOpen : FirefighterPixelArt.HoseForward;
    }

    public void SetVisualScale(float scale)
    {
        visualScale = Mathf.Max(0.1f, scale);
        transform.localScale = new Vector3(visualScale, visualScale, 1f);
    }

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        sr.sprite = beatrizNoMask ? FirefighterPixelArt.HoseForwardOpen : FirefighterPixelArt.HoseForward;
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
            sr.sprite = beatrizNoMask ? FirefighterPixelArt.CollapseOpen : FirefighterPixelArt.Collapse;
            return;
        }

        var eq = combat != null ? combat.Equipment : null;
        bool axe = eq != null && eq.ActiveTool == ToolKind.ExtB;
        bool extinguisher = eq != null &&
                            (eq.ActiveTool == ToolKind.ExtA || eq.ActiveTool == ToolKind.ExtC);
        bool spraying = combat != null && (combat.IsSpraying || (eq != null && eq.IsUsing && !axe));
        float aim = combat != null ? combat.AimPitch : 0f;
        bool hose = eq == null || eq.ActiveTool == ToolKind.Hose;
        bool open = beatrizNoMask;

        if (axe && combat != null && combat.IsSwingingAxe)
        {
            sr.sprite = open ? FirefighterPixelArt.AxeSwingOpen : FirefighterPixelArt.AxeSwing;
            return;
        }

        if (spraying)
        {
            if (hose)
            {
                if (aim > 0.2f) sr.sprite = open ? FirefighterPixelArt.HoseUpOpen : FirefighterPixelArt.HoseUp;
                else if (aim < -0.2f) sr.sprite = open ? FirefighterPixelArt.HoseDownOpen : FirefighterPixelArt.HoseDown;
                else sr.sprite = open ? FirefighterPixelArt.HoseForwardOpen : FirefighterPixelArt.HoseForward;
            }
            else
            {
                if (aim > 0.2f) sr.sprite = open ? FirefighterPixelArt.ExtUpOpen : FirefighterPixelArt.ExtUp;
                else if (aim < -0.2f) sr.sprite = open ? FirefighterPixelArt.ExtDownOpen : FirefighterPixelArt.ExtDown;
                else sr.sprite = open ? FirefighterPixelArt.ExtForwardOpen : FirefighterPixelArt.ExtForward;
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
            if (axe) sr.sprite = open ? FirefighterPixelArt.AxeWalkOpen(walkFrame) : FirefighterPixelArt.AxeWalk(walkFrame);
            else if (extinguisher) sr.sprite = open ? FirefighterPixelArt.ExtWalkOpen(walkFrame) : FirefighterPixelArt.ExtWalk(walkFrame);
            else sr.sprite = open ? FirefighterPixelArt.WalkOpen(walkFrame) : FirefighterPixelArt.Walk(walkFrame);
        }
        else
        {
            walkFrame = 0;
            if (axe) sr.sprite = open ? FirefighterPixelArt.AxeIdleOpen : FirefighterPixelArt.AxeIdle;
            else if (extinguisher) sr.sprite = open ? FirefighterPixelArt.ExtForwardOpen : FirefighterPixelArt.ExtForward;
            else sr.sprite = hose
                ? (open ? FirefighterPixelArt.HoseForwardOpen : FirefighterPixelArt.HoseForward)
                : (open ? FirefighterPixelArt.ExtForwardOpen : FirefighterPixelArt.ExtForward);
        }
    }
}
