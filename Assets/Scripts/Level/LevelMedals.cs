using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// End-of-level medals: counters during play, Spanish names on the win screen.
/// Call <see cref="ResetForLevel"/> when a director starts; <see cref="Evaluate"/> on Success.
/// </summary>
public static class LevelMedals
{
    public const string NameLeñador = "Leñador";
    public const string NamePilarNiebla = "Pilar de la niebla";
    public const string NameLlévameLuna = "Llévame volando a la Luna";
    public const string NameMalDia = "Mal día...";
    public const string NamePulmones = "Pulmones a tope";
    public const string NameSinRasguño = "Sin ningún rasguño";
    public const string NameAlRojoVivo = "Al rojo vivo";
    public const string NameMaestroEquipo = "Maestro de equipo";
    public const string NameUltimaGota = "Hasta la última gota";
    public const string NameChispas = "Chispas";

    const int DressersForLeñador = 5;
    const int SparksForChispas = 10;

    static int dressersDestroyed;
    static int fogFiresExtinguished;
    static int sparksDestroyed;
    static bool usedHose;
    static bool usedExtA;
    static bool usedAxe;
    static bool usedExtB; // Class B extinguisher (ExtC in code)
    static bool usedOxygenPickup;
    static bool mezzanineCivilianDied;
    static readonly List<string> earnedCache = new List<string>(10);

    public static IReadOnlyList<string> Earned => earnedCache;

    public static void ResetForLevel()
    {
        dressersDestroyed = 0;
        fogFiresExtinguished = 0;
        sparksDestroyed = 0;
        usedHose = false;
        usedExtA = false;
        usedAxe = false;
        usedExtB = false;
        usedOxygenPickup = false;
        mezzanineCivilianDied = false;
        earnedCache.Clear();
    }

    public static void NotifyDresserDestroyed() => dressersDestroyed++;

    public static void NotifyFogExtinguishedFire() => fogFiresExtinguished++;

    public static void NotifySparkDestroyed() => sparksDestroyed++;

    public static void NotifyOxygenPickupUsed() => usedOxygenPickup = true;

    public static void NotifyMezzanineCivilianDied() => mezzanineCivilianDied = true;

    /// <summary>
    /// Mark a tool as used in combat. ExtB (axe slot) → axe; ExtC (Clase B) → Ext B medal.
    /// </summary>
    public static void NotifyToolUsed(ToolKind tool)
    {
        switch (tool)
        {
            case ToolKind.Hose: usedHose = true; break;
            case ToolKind.ExtA: usedExtA = true; break;
            case ToolKind.ExtB: usedAxe = true; break;
            case ToolKind.ExtC: usedExtB = true; break;
        }
    }

    /// <summary>
    /// Snapshot medals earned for this clear. Clears previous cache.
    /// </summary>
    public static IReadOnlyList<string> Evaluate(FirefighterCombatController combat)
    {
        earnedCache.Clear();

        if (dressersDestroyed >= DressersForLeñador)
            earnedCache.Add(NameLeñador);

        if (fogFiresExtinguished >= 1)
            earnedCache.Add(NamePilarNiebla);

        if (AllCiviliansRescuedThisLevel())
            earnedCache.Add(NameLlévameLuna);

        if (mezzanineCivilianDied || OptionalMezzanineDied())
            earnedCache.Add(NameMalDia);

        // L3 O2 tank: earn only when a pickup existed and was never taken.
        if (!usedOxygenPickup && LevelHasOxygenPickup())
            earnedCache.Add(NamePulmones);

        float suit01 = combat?.Heat != null ? combat.Heat.SuitHpNormalized : 1f;
        if (suit01 >= 0.999f)
            earnedCache.Add(NameSinRasguño);
        else if (suit01 <= 0.30f)
            earnedCache.Add(NameAlRojoVivo);

        if (usedHose && usedExtA && usedAxe && usedExtB)
            earnedCache.Add(NameMaestroEquipo);

        float water01 = combat?.Truck != null ? combat.Truck.Normalized : 1f;
        if (water01 <= 0.30f)
            earnedCache.Add(NameUltimaGota);

        if (sparksDestroyed >= SparksForChispas)
            earnedCache.Add(NameChispas);

        return earnedCache;
    }

    static bool LevelHasOxygenPickup()
    {
        // Unused pickup still in scene, or was taken earlier this run.
        if (usedOxygenPickup) return true;
        return Object.FindObjectOfType<OxygenPickup>() != null;
    }

    static bool OptionalMezzanineDied()
    {
        var civs = Object.FindObjectsOfType<CivilianRescue>();
        for (int i = 0; i < civs.Length; i++)
        {
            if (civs[i] != null && civs[i].IsOptional && civs[i].HasPerished)
                return true;
        }
        return false;
    }

    static bool AllCiviliansRescuedThisLevel()
    {
        var civs = Object.FindObjectsOfType<CivilianRescue>();
        if (civs == null || civs.Length == 0)
            return false;
        int total = 0;
        for (int i = 0; i < civs.Length; i++)
        {
            if (civs[i] == null) continue;
            total++;
            if (!civs[i].IsRescued)
                return false;
        }
        return total > 0;
    }

    /// <summary>
    /// Draw earned medal names under the win dialogue / above end buttons.
    /// </summary>
    public static void DrawWinMedals(float buttonsCenterY)
    {
        if (earnedCache.Count == 0) return;

        var titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        var nameStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };

        float w = Mathf.Min(480f, Screen.width - 80f);
        float lineH = 18f;
        float pad = 10f;
        float contentH = 22f + earnedCache.Count * lineH + pad;
        float h = contentH + pad;
        float y = buttonsCenterY - 20f - h - 16f;
        if (y < 80f) y = 80f;
        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, y, w, h);

        RedlineUiCards.DrawCard(rect, accentLeft: true);
        GUI.color = RedlineUiCards.CreamText;
        GUI.Label(new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, 20f), "Medallas", titleStyle);

        for (int i = 0; i < earnedCache.Count; i++)
        {
            GUI.Label(
                new Rect(rect.x + 8f, rect.y + 26f + i * lineH, rect.width - 16f, lineH),
                "★ " + earnedCache[i],
                nameStyle);
        }
        GUI.color = Color.white;
    }
}
