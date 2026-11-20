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
        supplying = true;
    }

    public void EndSupply()
    {
        supplying = false;
        if (liters >= maxLiters - 0.1f)
            supplyProgress = 1f;
        else if (!supplying)
            supplyProgress = Mathf.MoveTowards(supplyProgress, 0f, Time.deltaTime);
    }

    public void TickSupply(float dt)
    {
        if (!supplying)
        {
            supplyProgress = Mathf.MoveTowards(supplyProgress, liters >= maxLiters - 0.1f ? 1f : 0f, dt * 2f);
            return;
        }

        liters = Mathf.Min(maxLiters, liters + refillRate * dt);
        supplyProgress = Normalized;
    }

    public void SetLiters(float value) => liters = Mathf.Clamp(value, 0f, maxLiters);
}
