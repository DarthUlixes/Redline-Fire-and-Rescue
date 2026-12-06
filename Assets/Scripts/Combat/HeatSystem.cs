using UnityEngine;
using System;

/// <summary>
/// Heat stress. Greybox: abstract 0–100 with recoverable stun.
/// Level 1: distance-based ambient °C — closer to fire = hotter, farther = cooler.
/// Jorge bands: Seguro → Entrando → Medio → Alto → Peligro (&gt;300°C).
/// </summary>
public class HeatSystem : MonoBehaviour
{
    public enum Zone
    {
        Seguro = 0,
        Entrando = 1,
        Medio = 2,
        Alto = 3,
        Peligro = 4
    }

    [SerializeField] float maxHeat = 100f;
    [SerializeField] float heat;
    [SerializeField] float ambientCoolRate = 3f;
    [SerializeField] float stunDuration = 1.6f;

    // --- Distance ambient °C (Level 1) ---
    // Far corridor: 20–30°C with light noise/drift.
    // Peligro: above 260°C (Jorge) — HP drain + strong FX; fatal if they stay / climb higher.
    const float DefaultAmbientMin = 20f;
    const float DefaultAmbientMax = 30f;
    const float DefaultAmbientCenter = 24f;
    const float PeligroCelsius = 260f;
    const float FatalStayCelsius = 340f; // stay in Peligro / climb higher → lose

    bool celsiusMode;
    bool permanentFatal;
    bool suitRegenEnabled = true;
    float ambientMin = DefaultAmbientMin;
    float ambientMax = DefaultAmbientMax;
    float ambientCenter = DefaultAmbientCenter;
    float ambientNoise;
    float ambientNoiseTimer;
    float lerpUpPerSec = 90f;
    float lerpDownPerSec = 55f;
    float suitHp = 100f;
    float suitHpMax = 100f;
    float peligroHoldTimer;
    float stunTimer;
    float targetCelsius;
    Zone zone = Zone.Seguro;

    public float Heat => heat;
    public float MaxHeat => maxHeat;
    public float Normalized => celsiusMode
        ? Mathf.Clamp01((Celsius - ambientMin) / Mathf.Max(1f, FatalStayCelsius - ambientMin))
        : (maxHeat <= 0f ? 0f : Mathf.Clamp01(heat / maxHeat));
    public bool IsStunned => stunTimer > 0f;
    public bool Failed { get; private set; }
    public bool IsCelsiusMode => celsiusMode;
    public float Celsius => celsiusMode ? heat : Mathf.Lerp(ambientCenter, PeligroCelsius, Normalized);
    public float TargetCelsius => targetCelsius;
    public float FatalCelsius => FatalStayCelsius;
    public float BaselineCelsius => ambientCenter;
    public float PeligroThreshold => PeligroCelsius;
    public Zone CurrentZone => zone;
    public float SuitHp => suitHp;
    public float SuitHpNormalized => suitHpMax <= 0f ? 0f : Mathf.Clamp01(suitHp / suitHpMax);

    public event Action OnHeatMax;
    public event Action OnStunEnded;
    public event Action OnSuitBroken;

    public string ZoneLabelSpanish => zone switch
    {
        Zone.Seguro => "Seguro",
        Zone.Entrando => "Entrando",
        Zone.Medio => "Medio",
        Zone.Alto => "Alto",
        Zone.Peligro => "Peligro",
        _ => "Seguro"
    };

    public void ResetHeat()
    {
        heat = celsiusMode ? ambientCenter : 0f;
        targetCelsius = heat;
        suitHp = suitHpMax;
        peligroHoldTimer = 0f;
        stunTimer = 0f;
        Failed = false;
        zone = Zone.Seguro;
        ambientNoise = 0f;
    }

    /// <summary>Tune cool/stun (abstract greybox mode).</summary>
    public void ConfigureRates(float ambientCool, float stunSeconds = 1.2f)
    {
        ambientCoolRate = Mathf.Max(0f, ambientCool);
        stunDuration = Mathf.Max(0.2f, stunSeconds);
    }

    /// <summary>When false, Traje HP never regenerates in Seguro (secret city).</summary>
    public void SetSuitRegenEnabled(bool enabled) => suitRegenEnabled = enabled;

    /// <summary>
    /// Level 1 distance ambient. Corridor ~20–30°C with drift.
    /// Peligro above 260°C; fatal if suit HP empties or °C stays/climbs toward ~340°C.
    /// </summary>
    public void ConfigureDistanceAmbient(float ambientLo = DefaultAmbientMin, float ambientHi = DefaultAmbientMax,
        float center = DefaultAmbientCenter, float risePerSec = 90f, float fallPerSec = 55f,
        bool permanentLose = true)
    {
        celsiusMode = true;
        permanentFatal = permanentLose;
        ambientMin = ambientLo;
        ambientMax = ambientHi;
        ambientCenter = Mathf.Clamp(center, ambientLo, ambientHi);
        lerpUpPerSec = Mathf.Max(10f, risePerSec);
        lerpDownPerSec = Mathf.Max(10f, fallPerSec);
        maxHeat = FatalStayCelsius;
        heat = ambientCenter;
        targetCelsius = heat;
        suitHp = suitHpMax;
        Failed = false;
        stunTimer = 0f;
        peligroHoldTimer = 0f;
        zone = Zone.Seguro;
    }

    /// <summary>Legacy Level 1 entry — redirects to distance ambient (ignores flat fatal °C).</summary>
    public void ConfigureCelsiusFatal(float baseline = DefaultAmbientCenter, float fatal = FatalStayCelsius,
        float coolPerSec = 4f, bool permanentLose = true)
    {
        ConfigureDistanceAmbient(DefaultAmbientMin, DefaultAmbientMax, baseline, 90f, Mathf.Max(40f, coolPerSec * 12f),
            permanentLose);
    }

    /// <summary>
    /// Greybox tick: ambientGain abstract units/s; fogCooling subtracts.
    /// </summary>
    public void Tick(float dt, float ambientGain, float fogCooling)
    {
        if (celsiusMode)
        {
            // Prefer TickDistanceAmbient from combat; keep this as mild fallback.
            float fallbackTarget = ambientCenter + ambientGain * 8f - fogCooling * 3f;
            TickDistanceAmbient(dt, fallbackTarget, fogCooling);
            return;
        }

        if (Failed && permanentFatal)
            return;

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
            if (!permanentFatal)
                stunTimer = stunDuration;
            OnHeatMax?.Invoke();
        }
    }

    /// <summary>
    /// Distance ambient: smooth lerp toward fireTargetCelsius (already distance-mapped).
    /// fogCoolCelsius: strong pull-down while spraying niebla (chorro should pass a small value).
    /// </summary>
    public void TickDistanceAmbient(float dt, float fireTargetCelsius, float fogCoolCelsius)
    {
        if (!celsiusMode)
        {
            Tick(dt, 0f, fogCoolCelsius);
            return;
        }

        if (Failed && permanentFatal)
            return;

        // Light natural variation in the clear corridor (20–30°C band).
        ambientNoiseTimer -= dt;
        if (ambientNoiseTimer <= 0f)
        {
            ambientNoiseTimer = UnityEngine.Random.Range(1.2f, 2.8f);
            ambientNoise = UnityEngine.Random.Range(-2.5f, 2.5f);
        }

        float ambientWobble = ambientCenter + ambientNoise;
        ambientWobble = Mathf.Clamp(ambientWobble, ambientMin, ambientMax);

        // Fog actively cools local air (subtract from fire-driven target).
        float cooledTarget = fireTargetCelsius - Mathf.Max(0f, fogCoolCelsius);
        if (cooledTarget < ambientWobble)
            cooledTarget = Mathf.Lerp(cooledTarget, ambientWobble, 0.35f);

        // When far from fire, fireTarget ≈ ambient — keep wobble.
        if (fireTargetCelsius <= ambientMax + 5f)
            cooledTarget = Mathf.Min(cooledTarget, ambientWobble + 1f);

        targetCelsius = cooledTarget;

        float speed = heat < targetCelsius ? lerpUpPerSec : lerpDownPerSec;
        // Fog also accelerates cooling of current reading.
        if (fogCoolCelsius > 1f && heat > targetCelsius)
            speed += fogCoolCelsius * 0.85f;

        heat = Mathf.MoveTowards(heat, targetCelsius, speed * dt);
        heat = Mathf.Clamp(heat, ambientMin - 1f, FatalStayCelsius + 40f);

        zone = ZoneFromCelsius(heat);
        TickSuitDamage(dt);

        if (!Failed && (suitHp <= 0.01f || heat >= FatalStayCelsius))
        {
            Failed = true;
            suitHp = 0f;
            OnHeatMax?.Invoke();
            OnSuitBroken?.Invoke();
        }
    }

    void TickSuitDamage(float dt)
    {
        if (zone < Zone.Alto)
        {
            // Slow recovery when out of danger: +5 HP/min (~0.083/s) in Seguro.
            // Secret city (RFR-57): no Traje regen.
            if (suitRegenEnabled && zone == Zone.Seguro)
                suitHp = Mathf.Min(suitHpMax, suitHp + (5f / 60f) * dt);
            peligroHoldTimer = 0f;
            return;
        }

        if (zone == Zone.Alto)
        {
            suitHp -= 3.5f * dt; // light burn warning
            peligroHoldTimer = 0f;
        }
        else // Peligro >260°C
        {
            peligroHoldTimer += dt;
            // Strong drain; worse the hotter; staying long is fatal even below FatalStay.
            float rate = Mathf.Lerp(18f, 55f, Mathf.InverseLerp(PeligroCelsius, FatalStayCelsius, heat));
            suitHp -= rate * dt;
            if (peligroHoldTimer >= 2.8f && heat >= PeligroCelsius)
                suitHp -= 25f * dt; // pressure to leave
        }

        suitHp = Mathf.Clamp(suitHp, 0f, suitHpMax);
    }

    public static Zone ZoneFromCelsius(float c)
    {
        // Graduated bands (Jorge):
        // Seguro < ~55 | Entrando 55–110 | Medio 110–180 | Alto 180–260 | Peligro >260
        if (c < 55f) return Zone.Seguro;
        if (c < 110f) return Zone.Entrando;
        if (c < 180f) return Zone.Medio;
        if (c < PeligroCelsius) return Zone.Alto;
        return Zone.Peligro;
    }

    public void ClearFailAfterStun()
    {
        if (permanentFatal || celsiusMode)
            return;

        if (Failed && stunTimer <= 0f)
        {
            Failed = false;
            heat = Mathf.Min(heat, maxHeat * 0.55f);
        }
    }

    /// <summary>Instant spark hit: suit damage + brief °C spike (Level 2 boss fire).</summary>
    public void ApplySparkHit(float suitDamage)
    {
        if (Failed) return;
        suitHp = Mathf.Max(0f, suitHp - Mathf.Abs(suitDamage));
        if (celsiusMode)
            heat = Mathf.Min(heat + Mathf.Abs(suitDamage) * 1.8f, FatalStayCelsius + 20f);
        else
            heat = Mathf.Min(maxHeat, heat + Mathf.Abs(suitDamage));

        if (suitHp <= 0.01f)
        {
            Failed = true;
            suitHp = 0f;
            OnHeatMax?.Invoke();
            OnSuitBroken?.Invoke();
        }
    }
}
