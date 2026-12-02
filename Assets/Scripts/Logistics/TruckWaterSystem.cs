using UnityEngine;

/// <summary>
/// Truck water tank logistics: liters deplete with hose use; refill via hydrant SUPPLYING.
/// </summary>
public class TruckWaterSystem : MonoBehaviour
{
    [SerializeField] float maxLiters = 500f;
    [SerializeField] float liters = 500f;
    [SerializeField] float basePsi = 120f;
    [SerializeField] float minPsi = 40f;
    [SerializeField] float refillRate = 90f; // L/s while supplying

    float supplyProgress; // 0-1 visual while holding hydrant
    bool supplying;

    public float Liters => liters;
    public float MaxLiters => maxLiters;
    public float Normalized => maxLiters <= 0f ? 0f : liters / maxLiters;
    public bool IsEmpty => liters <= 0.01f;
    public bool IsSupplying => supplying;
    public float SupplyProgress => supplyProgress;

    /// <summary>PSI scales with tank fill for greybox feedback.</summary>
    public float Psi => Mathf.Lerp(minPsi, basePsi, Normalized);

    public void Configure(float max, float current)
    {
        maxLiters = max;
        liters = Mathf.Clamp(current, 0f, max);
    }

    public bool TryConsume(float litersPerSecond, float dt)
    {
        if (liters <= 0f) return false;
        float use = litersPerSecond * dt;
        if (use <= 0f) return true;
        liters = Mathf.Max(0f, liters - use);
        return true;
    }

    public void BeginSupply()
    {
        // Always allow restarting supply after a previous fill (tank need not be empty).
        supplying = true;
    }

    public void EndSupply()
    {
        supplying = false;
    }

    public void TickSupply(float dt)
    {
        if (!supplying)
        {
            // Progress eases toward fill ratio for HUD; never blocks a later BeginSupply.
            float target = liters >= maxLiters - 0.1f ? 1f : Normalized * 0.15f;
            supplyProgress = Mathf.MoveTowards(supplyProgress, target, dt * 2f);
            return;
        }

        liters = Mathf.Min(maxLiters, liters + refillRate * dt);
        supplyProgress = Normalized;
        // Stay supplying at full tank until player releases hold (repeat sessions still start cleanly).
    }

    public void SetLiters(float value) => liters = Mathf.Clamp(value, 0f, maxLiters);
}
