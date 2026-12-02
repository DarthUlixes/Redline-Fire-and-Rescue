using UnityEngine;

/// <summary>
/// Visual supply hose: hydrant side outlet → Dante's nozzle hands, sagging curve.
/// Color matches nozzle tip bluish-gray. Does not change refill logic.
/// </summary>
[DefaultExecutionOrder(60)]
public class HydrantHoseFollow : MonoBehaviour
{
    // Nozzle tip bluish-gray (FirefighterPixelArt.Nozzle / tip in hose-color-ref).
    static readonly Color HoseColor = new Color(0.55f, 0.62f, 0.68f, 1f);
    static readonly Color HoseColorEnd = new Color(0.48f, 0.55f, 0.62f, 1f);

    [SerializeField] Transform hydrant;
    [SerializeField] Transform player;
    [SerializeField] float maxLength = 9.5f;
    [SerializeField] int sortingOrder = 9;
    [SerializeField] int curvePoints = 14;
    [SerializeField] float floorClearance = 0.28f;

    LineRenderer line;
    static Material sharedMat;
    SpriteRenderer hydrantSr;

    public void Bind(Transform hydrantRoot, Transform firefighter, float maxLen = 9.5f)
    {
        hydrant = hydrantRoot;
        player = firefighter;
        maxLength = maxLen;
        hydrantSr = hydrant != null ? hydrant.GetComponent<SpriteRenderer>() : null;
        EnsureLine();
        LateUpdate();
    }

    void Awake() => EnsureLine();

    void EnsureLine()
    {
        if (line != null) return;
        line = gameObject.GetComponent<LineRenderer>();
        if (line == null) line = gameObject.AddComponent<LineRenderer>();
        line.positionCount = Mathf.Max(8, curvePoints);
        line.useWorldSpace = true;
        line.numCapVertices = 4;
        line.numCornerVertices = 3;
        line.startWidth = 0.13f;
        line.endWidth = 0.10f;
        line.sortingOrder = sortingOrder;
        line.textureMode = LineTextureMode.Stretch;
        if (sharedMat == null)
        {
            var shader = Shader.Find("Sprites/Default");
            sharedMat = new Material(shader != null ? shader : Shader.Find("Unlit/Color"));
        }
        sharedMat.color = HoseColor;
        line.sharedMaterial = sharedMat;
        line.startColor = HoseColor;
        line.endColor = HoseColorEnd;
        line.enabled = false;
    }

    void LateUpdate()
    {
        if (line == null) EnsureLine();
        if (hydrant == null || player == null)
        {
            line.enabled = false;
            return;
        }

        Vector3 a = HydrantSideOutlet();
        Vector3 b = PlayerNozzleHands();
        float dist = Vector2.Distance(a, b);
        if (dist > maxLength || dist < 0.2f)
        {
            line.enabled = false;
            return;
        }

        // Deep U sag (catenary-like): lowest ~midway between attach heights and floor, not on ground.
        float attachLow = Mathf.Min(a.y, b.y);
        float floorY = 0f; // GroundTopY in Level 1
        float sagFloor = floorY + floorClearance;
        float sagY = Mathf.Lerp(attachLow, sagFloor, 0.62f);
        // Extra dip with distance so long runs read like the green ref curve.
        sagY -= Mathf.Lerp(0.05f, 0.35f, Mathf.Clamp01(dist / maxLength));
        sagY = Mathf.Max(sagY, sagFloor);

        Vector3 ctrl = new Vector3((a.x + b.x) * 0.5f, sagY, 0f);
        int n = line.positionCount;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)(n - 1);
            // Quadratic Bezier a → ctrl → b (smooth sag).
            Vector3 p = (1f - t) * (1f - t) * a + 2f * (1f - t) * t * ctrl + t * t * b;
            line.SetPosition(i, p);
        }
        line.enabled = true;
    }

    /// <summary>Side outlet facing the player (mid-height nub on hydrant).</summary>
    Vector3 HydrantSideOutlet()
    {
        if (hydrantSr == null)
            hydrantSr = hydrant.GetComponent<SpriteRenderer>();

        Bounds b;
        if (hydrantSr != null && hydrantSr.sprite != null)
            b = hydrantSr.bounds;
        else
            b = new Bounds(hydrant.position + Vector3.up * 1.2f, new Vector3(0.8f, 2.4f, 0f));

        float midY = Mathf.Lerp(b.min.y, b.max.y, 0.48f);
        // Outlet on the side toward the firefighter.
        float sideX = player.position.x < hydrant.position.x ? b.min.x : b.max.x;
        // Nudge slightly out from the body so the hose leaves the stub.
        float nudge = player.position.x < hydrant.position.x ? -0.06f : 0.06f;
        return new Vector3(sideX + nudge, midY, 0f);
    }

    /// <summary>Back of nozzle / hands (matches tip local used by combat spray).</summary>
    Vector3 PlayerNozzleHands()
    {
        float facing = 1f;
        var fc = player.GetComponent<FirefighterController>();
        if (fc != null) facing = fc.Facing;

        // Tip is nozzle end; slide back toward hands along facing.
        Vector2 tip = FirefighterPixelArt.NozzleTipLocal(facing, 0f, hose: true);
        Vector3 worldTip = player.TransformPoint(new Vector3(tip.x, tip.y, 0f));
        // Hose attaches behind the tip (hands / coupling), not past the muzzle.
        worldTip.x -= facing * 0.28f;
        worldTip.y -= 0.04f;
        return worldTip;
    }
}
