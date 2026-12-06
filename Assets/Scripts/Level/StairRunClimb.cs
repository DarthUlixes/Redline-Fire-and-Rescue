using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tread geometry for a side-view stair run. Climbing drives X along the run;
/// feet Y always snap to the brown tread top under that X (W up / S down).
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

    readonly List<Collider2D> solidColliders = new List<Collider2D>(16);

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
        float rise = Mathf.Max(0.5f, midFloorY - groundTopY);
        float stepH = rise / steps;
        MinX = float.MaxValue;
        MaxX = float.MinValue;

        for (int i = 0; i < steps; i++)
        {
            float top = groundTopY + (i + 1) * stepH;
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

    /// <summary>Solid tread (or landing) colliders disabled while the player is climbing this run.</summary>
    public void RegisterSolid(Collider2D col)
    {
        if (col != null && !solidColliders.Contains(col))
            solidColliders.Add(col);
    }

    public void SetSolidsEnabled(bool enabled)
    {
        for (int i = 0; i < solidColliders.Count; i++)
        {
            if (solidColliders[i] != null)
                solidColliders[i].enabled = enabled;
        }
    }

    /// <summary>True when feet are on the ground approach or mezzanine landing of this run.</summary>
    public bool IsNearLanding(float feetY, float slack = 0.12f)
    {
        return feetY <= groundY + slack || feetY >= deckY - slack;
    }

    public bool IsAtTopLanding(float feetY, float slack = 0.18f) => feetY >= deckY - slack;
    public bool IsAtBottomLanding(float feetY, float slack = 0.18f) => feetY <= groundY + slack;

    /// <summary>
    /// Deck only accepts S↓ to start a climb; ground only W↑. Mid-run accepts either.
    /// Prevents W on the mezzanine from re-grabbing after a finished ascent.
    /// </summary>
    public bool AllowsClimbStart(float feetY, float moveY)
    {
        if (moveY > 0.1f)
            return !IsAtTopLanding(feetY);
        if (moveY < -0.1f)
            return !IsAtBottomLanding(feetY);
        return false;
    }

    /// <summary>Nearest landing feet Y (deck or ground) for a firm seat after climb exit.</summary>
    public float SeatFeetY(float feetY, float clearance = 0.05f)
    {
        float mid = (groundY + deckY) * 0.5f;
        return feetY >= mid ? deckY + clearance : groundY + clearance;
    }

    /// <summary>World X past the climb clamp in the walk-away direction for this landing.</summary>
    public bool WantsToLeaveRun(float worldX, float moveX, float feetY, float slack = 0.12f)
    {
        if (Mathf.Abs(moveX) < 0.1f) return false;
        bool atTop = feetY >= deckY - slack;
        bool atBot = feetY <= groundY + slack;
        if (!atTop && !atBot) return false;

        // Top landing: walk further onto the deck (riseDir). Bottom: walk away from the run.
        if (atTop)
            return riseDir > 0f ? moveX > 0.1f : moveX < -0.1f;
        return riseDir > 0f ? moveX < -0.1f : moveX > 0.1f;
    }

    /// <summary>Feet Y on the drawn tread under world X (or ground/deck past the run).</summary>
    public float FeetYAtX(float worldX)
    {
        if (treadTopY == null || treadTopY.Length == 0)
            return groundY;

        float first = treadCenterX[0];
        float last = treadCenterX[treadCenterX.Length - 1];

        // Past bottom approach → ground.
        if (riseDir > 0f)
        {
            if (worldX < first - treadHalfW * 0.85f) return groundY;
            if (worldX > last + treadHalfW * 0.35f) return deckY;
        }
        else
        {
            if (worldX > first + treadHalfW * 0.85f) return groundY;
            if (worldX < last - treadHalfW * 0.35f) return deckY;
        }

        int best = 0;
        float bestDist = float.MaxValue;
        for (int i = 0; i < treadCenterX.Length; i++)
        {
            float d = Mathf.Abs(worldX - treadCenterX[i]);
            if (d < bestDist)
            {
                bestDist = d;
                best = i;
            }
        }
        return treadTopY[best];
    }

    /// <summary>
    /// Climb along the stair: W moves up the run, S down. Feet Y always match tread tops.
    /// </summary>
    public Vector2 StepAlong(float currentX, float currentY, float alongSigned, float lateral, float distance)
    {
        float x = currentX;

        if (Mathf.Abs(alongSigned) > 0.05f)
        {
            // W (along&gt;0) → move toward higher treads (riseDir). S → opposite.
            float alongX = Mathf.Sign(alongSigned) * riseDir;
            x += alongX * distance;
        }

        if (Mathf.Abs(lateral) > 0.05f)
            x += lateral * distance * 0.55f;

        x = Mathf.Clamp(x, MinX, MaxX);
        float feetY = FeetYAtX(x);

        // Soft blend when leaving deck downward so first S↓ grabs the top tread.
        if (currentY >= deckY - 0.05f && alongSigned < -0.05f && Mathf.Abs(feetY - deckY) < 0.01f)
        {
            // Nudge onto the top tread center so descent doesn't stick on the deck sample.
            x = Mathf.MoveTowards(x, treadCenterX[treadCenterX.Length - 1], distance * 1.25f);
            x = Mathf.Clamp(x, MinX, MaxX);
            feetY = FeetYAtX(x);
        }

        return new Vector2(x, feetY);
    }
}
