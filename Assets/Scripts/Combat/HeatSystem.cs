using UnityEngine;
using System;

/// <summary>
/// Heat stress. Greybox uses abstract 0–100 with recoverable stun.
/// Level 1 uses Celsius exposure; reaching the fatal threshold is a permanent lose.
/// </summary>
public class HeatSystem : MonoBehaviour
{
    [SerializeField] float maxHeat = 100f;
    [SerializeField] float heat;
    [SerializeField] float ambientCoolRate = 3f;
    [SerializeField] float stunDuration = 1.6f;

    // --- Celsius mode (Level 1) ---
    // Fatal threshold ~55°C: modeled as intolerable turnout-gear exposure / core heat stress
    // where the firefighter can no longer continue (game lose). Ambient bunker start ~26°C.
    const float DefaultBaselineCelsius = 26f;
    const float DefaultFatalCelsius = 55f;

    bool celsiusMode;
    bool permanentFatal;
    float baselineCelsius = DefaultBaselineCelsius;
    float fatalCelsius = DefaultFatalCelsius;
    float stunTimer;

    public float Heat => heat;
    public float MaxHeat => maxHeat;
    public float Normalized => maxHeat <= 0f ? 0f : Mathf.Clamp01(heat / maxHeat);
    public bool IsStunned => stunTimer > 0f;
    public bool Failed { get; private set; }
    public bool IsCelsiusMode => celsiusMode;
    public float Celsius => celsiusMode ? heat : Mathf.Lerp(baselineCelsius, fatalCelsius, Normalized);
    public float FatalCelsius => fatalCelsius;
    public float BaselineCelsius => baselineCelsius;

    public event Action OnHeatMax;
    public event Action OnStunEnded;

    public void ResetHeat()
    {
        heat = celsiusMode ? baselineCelsius : 0f;
        stunTimer = 0f;
        Failed = false;
    }

    /// <summary>Tune cool/stun (abstract greybox mode).</summary>
    public void ConfigureRates(float ambientCool, float stunSeconds = 1.2f)
    {
        ambientCoolRate = Mathf.Max(0f, ambientCool);
        stunDuration = Mathf.Max(0.2f, stunSeconds);
    }

    /// <summary>
    /// Level 1: track exposure in °C. Hitting fatalCelsius is a permanent lose (no stun recovery).
    /// Fatal ≈ 55°C — humanly intolerable heat stress under PPE for this game model.
    /// </summary>
    public void ConfigureCelsiusFatal(float baseline = DefaultBaselineCelsius, float fatal = DefaultFatalCelsius,
        float coolPerSec = 4f, bool permanentLose = true)
    {
        celsiusMode = true;
        permanentFatal = permanentLose;
        baselineCelsius = baseline;
        fatalCelsius = fatal;
        maxHeat = fatal;
        ambientCoolRate = Mathf.Max(0f, coolPerSec);
        heat = baseline;
        Failed = false;
        stunTimer = 0f;
    }

    /// <summary>
    /// ambientGain: °C/s (celsius mode) or abstract units/s (greybox).
    /// fogCooling: subtracts from gain while spraying fog.
    /// </summary>
    public void Tick(float dt, float ambientGain, float fogCooling)
    {
        if (Failed && permanentFatal)
            return;

        if (stunTimer > 0f)
        {
            stunTimer -= dt;
            if (stunTimer <= 0f)
                OnStunEnded?.Invoke();
        }

        float delta = ambientGain - ambientCoolRate - fogCooling;
        if (celsiusMode)
        {
            // Drift back toward baseline when away from fire; rise when gain exceeds cool.
            if (ambientGain <= 0.01f && fogCooling <= 0.01f)
                heat = Mathf.MoveTowards(heat, baselineCelsius, ambientCoolRate * dt);
            else
                heat = Mathf.Clamp(heat + delta * dt, baselineCelsius, fatalCelsius);
        }
        else
        {
            heat = Mathf.Clamp(heat + delta * dt, 0f, maxHeat);
        }

        float failAt = celsiusMode ? fatalCelsius : maxHeat;
        if (heat >= failAt - 0.01f && !Failed)
        {
            Failed = true;
            if (!permanentFatal)
                stunTimer = stunDuration;
            OnHeatMax?.Invoke();
        }
    }

    public void ClearFailAfterStun()
    {
        if (permanentFatal)
            return;

        if (Failed && stunTimer <= 0f)
        {
            Failed = false;
            heat = Mathf.Min(heat, maxHeat * 0.55f);
        }
    }
}
