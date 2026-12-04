using UnityEngine;

/// <summary>
/// Class A/B/C fire source. Correct agent reduces intensity; wrong agent fails or worsens.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class FireSource : MonoBehaviour
{
    [SerializeField] FireClass fireClass = FireClass.A;
    [SerializeField] float maxIntensity = 100f;
    [SerializeField] float intensity = 100f;
    [SerializeField] float heatRadius = 4.0f;
    [SerializeField] float smokeRadius = 3.2f;
    [SerializeField] float heatIntensity = 48f;
    [SerializeField] string labelText = "CLASS A";
    [SerializeField] float regenPerSec = 0f;
    [SerializeField] float regenDelay = 0.9f;

    SpriteRenderer spriteRenderer;
    Transform flameVisual;
    SpriteRenderer flameRenderer;
    TextMesh label;
    float flashTimer;
    float lastAgentHitTime = -999f;
    Color baseColor;
    Vector3 baseScale;
    Vector3 flameBaseScale = Vector3.one;

    public FireClass Class => fireClass;
    public float Intensity => intensity;
    public float MaxIntensity => maxIntensity;
    public float NormalizedIntensity => maxIntensity <= 0f ? 0f : intensity / maxIntensity;
    public bool IsExtinguished => intensity <= 0.5f;
    public float HeatRadius => heatRadius;
    public float SmokeRadius => smokeRadius;
    public float HeatOutput => heatIntensity * NormalizedIntensity;

    public void Configure(FireClass cls, float max, string labelOverride, Color color)
    {
        fireClass = cls;
        maxIntensity = max;
        intensity = max;
        labelText = labelOverride;
        baseColor = color;
        if (flameRenderer != null)
            flameRenderer.color = color;
        else if (spriteRenderer != null)
            spriteRenderer.color = color;
        RefreshLabel();
    }

    /// <summary>
    /// Bind a flame child so intensity pulse scales the flame only (barrel/object stays put).
    /// </summary>
    public void BindFlameVisual(Transform flame, SpriteRenderer flameSr)
    {
        flameVisual = flame;
        flameRenderer = flameSr;
        if (flame != null)
            flameBaseScale = flame.localScale;
        if (flameSr != null)
            baseColor = flameSr.color;
    }

    /// <summary>Tune hazard radii / heat output (soft for tutorials).</summary>
    public void ConfigureHazard(float heatR, float smokeR, float heatOut)
    {
        heatRadius = Mathf.Max(0.5f, heatR);
        smokeRadius = Mathf.Max(0.5f, smokeR);
        heatIntensity = Mathf.Max(0f, heatOut);
    }

    /// <summary>
    /// If not fully extinguished, intensity grows back after a short pause without agent hits.
    /// </summary>
    public void ConfigureRegen(float perSec, float delaySeconds = 0.9f)
    {
        regenPerSec = Mathf.Max(0f, perSec);
        regenDelay = Mathf.Max(0.1f, delaySeconds);
    }

    public void SetIntensity(float value)
    {
        intensity = Mathf.Clamp(value, 0f, maxIntensity * 1.35f);
    }

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (flameRenderer == null)
            flameRenderer = spriteRenderer;
        if (flameRenderer != null)
            baseColor = flameRenderer.color;
        baseScale = transform.localScale;

        if (flameVisual == null)
            flameVisual = transform;
        if (flameVisual == transform)
            flameBaseScale = baseScale;
        EnsureLabel();
    }

    void Update()
    {
        // Regrow unless fully out — teaches sustained attack (stop early → fire returns).
        if (!IsExtinguished && regenPerSec > 0f && Time.time - lastAgentHitTime >= regenDelay)
            intensity = Mathf.Min(maxIntensity, intensity + regenPerSec * Time.deltaTime);

        float n = maxIntensity <= 0f ? 0f : intensity / maxIntensity; // may exceed 1 when overburning
        float nVis = Mathf.Clamp(n, 0f, 1.35f);
        float pulse = 1f + Mathf.Sin(Time.time * (4f + nVis * 6f)) * 0.06f * Mathf.Clamp01(nVis);
        float scaleMul = Mathf.Lerp(0.15f, 1f, Mathf.Clamp01(nVis)) * pulse * Mathf.Max(1f, nVis);

        if (flameVisual != null && flameVisual != transform)
        {
            // Barrel/root stays; only flame breathes with intensity.
            flameVisual.localScale = flameBaseScale * scaleMul;
            if (IsExtinguished)
                flameVisual.gameObject.SetActive(false);
            else if (!flameVisual.gameObject.activeSelf)
                flameVisual.gameObject.SetActive(true);
        }
        else
        {
            transform.localScale = baseScale * scaleMul;
        }

        Color c = baseColor;
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            c = Color.Lerp(baseColor, Color.white, flashTimer);
        }

        if (IsExtinguished)
            c = new Color(0.25f, 0.25f, 0.28f, 0.85f);

        if (flameRenderer != null)
            flameRenderer.color = c;
        else if (spriteRenderer != null)
            spriteRenderer.color = c;

        if (label != null)
            label.color = IsExtinguished ? new Color(0.6f, 0.9f, 0.6f) : Color.white;
    }

    /// <summary>
    /// Apply extinguishing agent. Returns true if the agent was correct and did work.
    /// </summary>
    public AgentResult ApplyAgent(ToolKind tool, NozzleMode nozzle, float strength, Vector2 fromWorld, float reachOverride = -1f)
    {
        if (IsExtinguished)
            return AgentResult.AlreadyOut;

        float dist = Vector2.Distance(fromWorld, transform.position);
        // Prefer caller reach (NozzleSystem.Range). Hardcoded 5.5 was capping Chorro after visual/hit extended.
        float reach = reachOverride > 0f
            ? reachOverride
            : tool == ToolKind.Hose
                ? (nozzle == NozzleMode.Straight ? 38f : 3.2f)
                : 4.4f;

        if (dist > reach)
            return AgentResult.OutOfRange;

        bool correct = IsCorrectAgent(tool);
        if (!correct)
        {
            flashTimer = 0.35f;
            switch (fireClass)
            {
                case FireClass.B when tool == ToolKind.Hose:
                    // Water spreads flammable liquid fire — allow overburn past nominal max
                    intensity = Mathf.Min(maxIntensity * 1.35f, intensity + Mathf.Max(8f, strength * 2.2f));
                    baseScale *= 1.04f; // grow visual cue each hit
                    return AgentResult.Worsened;
                case FireClass.C when tool == ToolKind.Hose:
                    return AgentResult.ShockHazard;
                default:
                    return AgentResult.WrongAgent;
            }
        }

        float effectiveness = strength;
        if (tool == ToolKind.Hose)
        {
            // Class-aware nozzle: A accepts both; straight penetrates, fog cools (cooling applied on player).
            // B/C never reach here with hose (wrong agent / worsen / shock above).
            effectiveness *= HoseNozzleMultiplier(fireClass, nozzle);
        }

        lastAgentHitTime = Time.time;
        intensity = Mathf.Max(0f, intensity - effectiveness);
        flashTimer = 0.12f;
        return IsExtinguished ? AgentResult.Extinguished : AgentResult.Effective;
    }

    /// <summary>
    /// How hard a hose nozzle mode hits this class. Cooling is handled by HeatSystem separately.
    /// Class A: chorro = reach/penetration; niebla = still works, a bit slower (trade for cooling).
    /// </summary>
    public static float HoseNozzleMultiplier(FireClass cls, NozzleMode nozzle)
    {
        switch (cls)
        {
            case FireClass.A:
                return nozzle == NozzleMode.Straight ? 1.2f : 0.9f;
            case FireClass.B:
            case FireClass.C:
                // Hose should not land here as "correct"; keep 0 for safety.
                return 0f;
            default:
                return 1f;
        }
    }

    public bool IsInsideHeat(Vector2 worldPos)
    {
        if (IsExtinguished) return false;
        return Vector2.Distance(worldPos, transform.position) <= heatRadius * Mathf.Lerp(0.4f, 1f, NormalizedIntensity);
    }

    public bool IsInsideSmoke(Vector2 worldPos)
    {
        if (IsExtinguished) return false;
        return Vector2.Distance(worldPos, transform.position) <= smokeRadius * Mathf.Lerp(0.5f, 1f, NormalizedIntensity);
    }

    public float HeatAt(Vector2 worldPos)
    {
        if (!IsInsideHeat(worldPos)) return 0f;
        float dist = Vector2.Distance(worldPos, transform.position);
        float r = heatRadius * Mathf.Lerp(0.4f, 1f, NormalizedIntensity);
        float falloff = 1f - Mathf.Clamp01(dist / Mathf.Max(0.01f, r));
        return HeatOutput * falloff;
    }

    /// <summary>
    /// Distance → ambient °C target for Level 1 (smooth bands, not teleports).
    /// Spawn corridor ~20–30°C; mid hose → Entrando/Medio; near barrel → Alto;
    /// on/inside flames → Peligro (&gt;260°C). Intensity scales the peak.
    /// </summary>
    public float AmbientCelsiusAt(Vector2 worldPos, float baselineCelsius = 24f)
    {
        if (IsExtinguished)
            return baselineCelsius;

        Vector2 core = (Vector2)transform.position + new Vector2(0f, 0.7f);
        float dist = Vector2.Distance(worldPos, core);
        float n = Mathf.Clamp01(NormalizedIntensity);

        // Outside this fire's heat radius → baseline only (plume/reach must not invent heat).
        float heatR = heatRadius * Mathf.Lerp(0.55f, 1f, n);
        if (dist > heatR)
            return baselineCelsius;

        // Level1: spawn≈21u Seguro; ~8–12 Entrando; ~4–7 Medio; ~2.5–3.5 Alto; ≤2 Peligro (&gt;260).
        float cFull = DistanceToCelsiusCurve(dist);
        return Mathf.Lerp(baselineCelsius, cFull, Mathf.Lerp(0.35f, 1f, n));
    }

    static float DistanceToCelsiusCurve(float dist)
    {
        // Piecewise lerp (distance → °C). Peligro &gt;260 near flames; peak ~320–340 at core.
        float[] d = { 0f, 1.0f, 2.0f, 3.2f, 5.0f, 8.0f, 12.0f, 18.0f, 22.0f };
        float[] c = { 340f, 300f, 270f, 220f, 160f, 100f, 55f, 32f, 24f };
        if (dist <= d[0]) return c[0];
        for (int i = 1; i < d.Length; i++)
        {
            if (dist <= d[i])
            {
                float t = Mathf.InverseLerp(d[i - 1], d[i], dist);
                return Mathf.Lerp(c[i - 1], c[i], t);
            }
        }
        return c[c.Length - 1];
    }

    bool IsCorrectAgent(ToolKind tool)
    {
        switch (fireClass)
        {
            case FireClass.A:
                return tool == ToolKind.Hose || tool == ToolKind.ExtA;
            case FireClass.B:
                // Greybox uses ExtB foam; Level 2 keeps ExtB as axe and puts Clase B foam on ExtC [4].
                return tool == ToolKind.ExtB || tool == ToolKind.ExtC;
            case FireClass.C:
                return tool == ToolKind.ExtC;
            default:
                return false;
        }
    }

    void EnsureLabel()
    {
        if (label != null) return;
        var go = new GameObject("Label");
        go.transform.SetParent(transform, false);
        // Above barrel+flame stack (or simple flame root in greybox).
        go.transform.localPosition = new Vector3(0f, 2.05f, 0f);
        go.transform.localScale = new Vector3(
            1f / Mathf.Max(0.01f, transform.localScale.x),
            1f / Mathf.Max(0.01f, transform.localScale.y),
            1f);
        label = go.AddComponent<TextMesh>();
        label.anchor = TextAnchor.LowerCenter;
        label.alignment = TextAlignment.Center;
        label.characterSize = 0.12f;
        label.fontSize = 48;
        label.color = Color.white;
        RefreshLabel();
    }

    void RefreshLabel()
    {
        if (label == null) return;
        label.text = string.IsNullOrEmpty(labelText) ? ("CLASS " + fireClass) : labelText;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, heatRadius);
        Gizmos.color = new Color(0.4f, 0.4f, 0.5f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, smokeRadius);
    }
}

public enum AgentResult
{
    Effective,
    Extinguished,
    AlreadyOut,
    OutOfRange,
    WrongAgent,
    Worsened,
    ShockHazard
}
