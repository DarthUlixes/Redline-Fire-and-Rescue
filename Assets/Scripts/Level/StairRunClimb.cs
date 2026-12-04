using UnityEngine;

/// <summary>
/// Tread geometry for a side-view stair run. Climbing snaps feet to brown tread tops
/// and walks the drawn step path (not a free-float diagonal).
/// </summary>
public class StairRunClimb : MonoBehaviour
{
    [SerializeField] float[] treadTopY = System.Array.Empty<float>();
    [SerializeField] float[] treadCenterX = System.Array.Empty<float>();
    [SerializeField] float treadHalfW = 0.475f;
    [SerializeField] float riseDir = 1f;
    [SerializeField] float groundY;
    [SerializeField] float deckY;
    [SerializeField] float stepPitchX = 0.684f;
    [SerializeField] float anchorX;

    public float MinX { get; private set; }
    public float MaxX { get; private set; }
    public float MinFeetY => groundY;
    public float MaxFeetY => deckY;
    public float RiseDir => riseDir;

    public void Configure(float stairAnchorX, bool riseRight, int steps, float midFloorY, float treadW, float groundTopY)
    {
        anchorX = stairAnchorX;
        riseDir = riseRight ? 1f : -1f;
        groundY = groundTopY;
        deckY = midFloorY;
        treadHalfW = treadW * 0.5f;
        stepPitchX = treadW * 0.72f;

        treadTopY = new float[steps];
        treadCenterX = new float[steps];
        float stepH = midFloorY / steps;
        MinX = float.MaxValue;
        MaxX = float.MinValue;

        for (int i = 0; i < steps; i++)
        {
            float top = (i + 1) * stepH;
            float cx = stairAnchorX + riseDir * ((i + 0.5f) * stepPitchX - 0.15f);
            treadTopY[i] = top;
            treadCenterX[i] = cx;
            MinX = Mathf.Min(MinX, cx - treadHalfW);
            MaxX = Mathf.Max(MaxX, cx + treadHalfW);
        }

        // Match climb volume landing extend so S↓ from deck still samples a valid X.
        const float topLandingExtend = 1.5f;
        if (riseRight) MaxX += topLandingExtend;
        else MinX -= topLandingExtend;
    }

    public bool ContainsX(float worldX) => worldX >= MinX - 0.15f && worldX <= MaxX + 0.15f;

    /// <summary>Standing X on the run for a desired feet height (stair centerline).</summary>
    public float XAtHeight(float feetY)
    {
        if (treadTopY == null || treadTopY.Length == 0)
            return transform.position.x;

        float y = Mathf.Clamp(feetY, groundY, deckY);
        if (y <= treadTopY[0] * 0.5f)
            return treadCenterX[0] - riseDir * stepPitchX * 0.35f;

        // Invert: treadTop=(i+1)*stepH, cx=anchor+dir*((i+0.5)*pitch-0.15)
        float stepH = deckY / treadTopY.Length;
        float iFloat = Mathf.Clamp(y / stepH - 0.5f, 0f, treadTopY.Length - 0.01f);
        return anchorX + riseDir * ((iFloat + 0.0f) * stepPitchX - 0.15f);
    }

    /// <summary>Snap feet Y to the tread under world X (or nearest tread by height).</summary>
    public float SnapFeetY(float worldX, float approxY)
    {
        if (treadTopY == null || treadTopY.Length == 0)
            return approxY;

        if (approxY >= deckY - 0.08f)
            return deckY;
        if (approxY <= groundY + 0.06f && !NearFirstTread(worldX))
            return groundY;

        int best = 0;
        float bestScore = float.MaxValue;
        for (int i = 0; i < treadCenterX.Length; i++)
        {
            float dx = Mathf.Abs(worldX - treadCenterX[i]) / Mathf.Max(0.2f, treadHalfW);
            float dy = Mathf.Abs(approxY - treadTopY[i]) / 0.55f;
            float score = dx * 1.35f + dy;
            if (score < bestScore)
            {
                bestScore = score;
                best = i;
            }
        }

        return treadTopY[best];
    }

    /// <summary>Next standing pose when climbing along the run (W/S).</summary>
    public Vector2 StepAlong(float currentX, float currentY, float alongSigned, float lateral, float distance)
    {
        float y = currentY + alongSigned * distance;
        y = Mathf.Clamp(y, groundY, deckY);

        float x;
        if (Mathf.Abs(alongSigned) > 0.05f)
        {
            // Follow drawn stair centerline while ascending/descending.
            x = XAtHeight(y);
            if (Mathf.Abs(lateral) > 0.05f)
                x += lateral * treadHalfW * 0.55f;
        }
        else
        {
            x = currentX + lateral * distance;
        }

        x = Mathf.Clamp(x, MinX, MaxX);
        float feetY = SnapFeetY(x, y);
        // Near deck: allow standing on mezzanine height without forcing last tread.
        if (y >= deckY - 0.12f && (riseDir > 0f ? x >= treadCenterX[treadCenterX.Length - 1] : x <= treadCenterX[treadCenterX.Length - 1]))
            feetY = deckY;
        // Near ground approach: allow ground footing past the bottom tread.
        if (y <= groundY + 0.12f && (riseDir > 0f ? x <= treadCenterX[0] - stepPitchX * 0.2f : x >= treadCenterX[0] + stepPitchX * 0.2f))
            feetY = groundY;

        return new Vector2(x, feetY);
    }

    bool NearFirstTread(float worldX)
    {
        if (treadCenterX == null || treadCenterX.Length == 0) return false;
        return Mathf.Abs(worldX - treadCenterX[0]) <= treadHalfW * 1.25f;
    }
}
