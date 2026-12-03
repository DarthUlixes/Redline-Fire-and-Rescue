using UnityEngine;
using System;

/// <summary>
/// Oxygen / ERA system: drains in smoke/fire zones while fighting; empty = fail/retreat.
/// </summary>
public class OxygenSystem : MonoBehaviour
{
    [SerializeField] float maxOxygen = 100f;
    [SerializeField] float oxygen = 100f;
    [SerializeField] float idleDrain = 0.8f;
    [SerializeField] float smokeDrain = 7.5f;
    [SerializeField] float fightingMul = 1.35f;
    [SerializeField] float lowWarningThreshold = 25f;

    public float Oxygen => oxygen;
    public float MaxOxygen => maxOxygen;
    public float Normalized => maxOxygen <= 0f ? 0f : oxygen / maxOxygen;
    public bool IsLow => oxygen <= lowWarningThreshold && oxygen > 0f;
    public bool IsEmpty => oxygen <= 0.01f;
    public bool Failed { get; private set; }

    public event Action OnOxygenEmpty;
    public event Action OnLowOxygen;

    bool lowFired;

    public void ResetOxygen(float value = -1f)
    {
        oxygen = value < 0f ? maxOxygen : Mathf.Clamp(value, 0f, maxOxygen);
        Failed = false;
        lowFired = false;
    }

    /// <summary>Add oxygen (clamped). Returns actual amount gained. Does not clear Failed.</summary>
    public float AddOxygen(float amount)
    {
        if (Failed || amount <= 0f) return 0f;
        float before = oxygen;
        oxygen = Mathf.Min(maxOxygen, oxygen + amount);
        if (oxygen > lowWarningThreshold)
            lowFired = false;
        return oxygen - before;
    }

    /// <summary>Tune drain rates (tutorial uses soft values so HUD still moves without punishing).</summary>
    public void ConfigureRates(float idle, float smoke, float fightingMultiplier, float lowThreshold = 25f)
    {
        idleDrain = Mathf.Max(0f, idle);
        smokeDrain = Mathf.Max(0f, smoke);
        fightingMul = Mathf.Max(0.1f, fightingMultiplier);
        lowWarningThreshold = Mathf.Clamp(lowThreshold, 1f, maxOxygen);
    }

    /// <summary>
    /// Call each frame from combat coordinator with smoke exposure + fighting state.
    /// </summary>
    public void Tick(float dt, bool inSmokeOrFire, bool fighting)
    {
        if (Failed) return;

        float drain = idleDrain;
        if (inSmokeOrFire)
            drain = smokeDrain;
        if (fighting)
            drain *= fightingMul;

        oxygen = Mathf.Max(0f, oxygen - drain * dt);

        if (IsLow && !lowFired)
        {
            lowFired = true;
            OnLowOxygen?.Invoke();
        }

        if (oxygen <= 0.01f && !Failed)
        {
            Failed = true;
            OnOxygenEmpty?.Invoke();
        }
    }
}
