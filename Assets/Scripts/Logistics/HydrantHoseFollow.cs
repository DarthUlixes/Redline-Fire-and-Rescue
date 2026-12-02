using UnityEngine;

/// <summary>
/// Visual supply hose from hydrant outlet to the firefighter. Follows Dante; does not change refill logic.
/// </summary>
[DefaultExecutionOrder(60)]
public class HydrantHoseFollow : MonoBehaviour
{
    [SerializeField] Transform hydrant;
    [SerializeField] Transform player;
    [SerializeField] float maxLength = 9.5f;
    [SerializeField] float hydrantOutletLocalY = 1.15f;
    [SerializeField] float playerAttachLocalY = 0.55f;
    [SerializeField] int sortingOrder = 9;

    LineRenderer line;
    static Material sharedMat;

    public void Bind(Transform hydrantRoot, Transform firefighter, float maxLen = 9.5f)
    {
        hydrant = hydrantRoot;
        player = firefighter;
        maxLength = maxLen;
        EnsureLine();
        LateUpdate();
    }

    void Awake() => EnsureLine();

    void EnsureLine()
    {
        if (line != null) return;
        line = gameObject.GetComponent<LineRenderer>();
        if (line == null) line = gameObject.AddComponent<LineRenderer>();
        line.positionCount = 6;
        line.useWorldSpace = true;
        line.numCapVertices = 4;
        line.numCornerVertices = 2;
        line.startWidth = 0.14f;
        line.endWidth = 0.11f;
        line.sortingOrder = sortingOrder;
        line.textureMode = LineTextureMode.Stretch;
        if (sharedMat == null)
        {
            var shader = Shader.Find("Sprites/Default");
            sharedMat = new Material(shader != null ? shader : Shader.Find("Unlit/Color"));
            sharedMat.color = new Color(0.55f, 0.18f, 0.12f, 1f);
        }
        line.sharedMaterial = sharedMat;
        line.startColor = new Color(0.62f, 0.22f, 0.14f, 1f);
        line.endColor = new Color(0.48f, 0.16f, 0.10f, 1f);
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

        Vector3 a = hydrant.position + new Vector3(0f, hydrantOutletLocalY * hydrant.lossyScale.y, 0f);
        Vector3 b = player.position + new Vector3(0f, playerAttachLocalY, 0f);
        float dist = Vector2.Distance(a, b);
        if (dist > maxLength || dist < 0.15f)
        {
            line.enabled = false;
            return;
        }

        // Slight sag so it reads as a hose, not a laser.
        Vector3 mid = (a + b) * 0.5f;
        float sag = Mathf.Lerp(0.15f, 0.55f, Mathf.Clamp01(dist / maxLength));
        mid.y -= sag;
        Vector3 q1 = Vector3.Lerp(a, mid, 0.5f);
        Vector3 q2 = Vector3.Lerp(mid, b, 0.5f);
        line.SetPosition(0, a);
        line.SetPosition(1, Vector3.Lerp(a, q1, 0.5f));
        line.SetPosition(2, q1);
        line.SetPosition(3, mid);
        line.SetPosition(4, q2);
        line.SetPosition(5, b);
        line.enabled = true;
    }
}
