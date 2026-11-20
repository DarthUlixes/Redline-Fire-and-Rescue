using UnityEngine;
using System;

/// <summary>
/// Heat stress system: rises near intense fire; fog nozzle reduces gain; max = fail/stun.
/// </summary>
public class HeatSystem : MonoBehaviour
{
    [SerializeField] float maxHeat = 100f;
    [SerializeField] float heat;
    [SerializeField] float ambientCoolRate = 3f;
    [SerializeField] float stunDuration = 1.6f;

    float stunTimer;

    public float Heat => heat;
    public float MaxHeat => maxHeat;
    public float Normalized => maxHeat <= 0f ? 0f : heat / maxHeat;
    public bool IsStunned => stunTimer > 0f;
    public bool Failed { get; private set; }

    public event Action OnHeatMax;
    public event Action OnStunEnded;

    public void ResetHeat()
    {
        heat = 0f;
        stunTimer = 0f;
        Failed = false;
    }

    /// <summary>Tune cool/stun (tutorial uses higher cool so heat rises slowly).</summary>
    public void ConfigureRates(float ambientCool, float stunSeconds = 1.2f)
    {
        ambientCoolRate = Mathf.Max(0f, ambientCool);
        stunDuration = Mathf.Max(0.2f, stunSeconds);
    }

    /// <summary>
    /// ambientGain: sum of fire heat at player. fogCooling: from NozzleSystem while spraying fog.
    /// </summary>
    public void Tick(float dt, float ambientGain, float fogCooling)
    {
        if (stunTimer > 0f)
        {
            stunTimer -= dt;
            if (stunTimer <= 0f)
                OnStunEnded?.Invoke();
        }

        float delta = ambientGain - ambientCoolRate - fogCooling;
        heat = Mathf.Clamp(heat + delta * dt, 0f, maxHeat);

        if (heat >= maxHeat - 0.01f && !Failed)
        {
            Failed = true;
            stunTimer = stunDuration;
            OnHeatMax?.Invoke();
        }
    }

    public void ClearFailAfterStun()
    {
        // Allow recovery after stun — heat drops a bit so player can continue learning
        if (Failed && stunTimer <= 0f)
        {
            Failed = false;
            heat = Mathf.Min(heat, maxHeat * 0.55f);
        }
    }
}
