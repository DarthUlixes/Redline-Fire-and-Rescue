using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// End-of-level medals. On win: show Medallas overlay (name + reason) first;
/// Enter dismisses; then directors show Beatriz + Continuar/Reiniciar alone.
/// </summary>
public static class LevelMedals
{
    public struct EarnedMedal
    {
        public string Name;
        public string Reason;
    }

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
    const float OverlayInputDelay = 0.35f;

    static int dressersDestroyed;
    static int fogFiresExtinguished;
    static int sparksDestroyed;
    static bool usedHose;
    static bool usedExtA;
    static bool usedAxe;
    static bool usedExtB; // Class B extinguisher (ExtC in code)
    static bool usedOxygenPickup;
    static bool mezzanineCivilianDied;
    static readonly List<EarnedMedal> earnedCache = new List<EarnedMedal>(10);
    static bool overlayDismissed;
    static float overlayShownAt = -999f;
    static Texture2D iconKeyEnter;

    public static IReadOnlyList<EarnedMedal> Earned => earnedCache;
    public static int EarnedCount => earnedCache.Count;

    /// <summary>True while the Medallas card is up (blocks Beatriz / end buttons).</summary>
    public static bool OverlayActive => earnedCache.Count > 0 && !overlayDismissed;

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
        overlayDismissed = false;
        overlayShownAt = -999f;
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
    /// Snapshot medals for this clear. If any earned, opens the Medallas overlay.
    /// </summary>
    public static IReadOnlyList<EarnedMedal> Evaluate(FirefighterCombatController combat)
    {
        earnedCache.Clear();
        overlayDismissed = false;

        if (dressersDestroyed >= DressersForLeñador)
            Add(NameLeñador, $"Destruiste {dressersDestroyed} cómodas (mínimo {DressersForLeñador}).");

        if (fogFiresExtinguished >= 1)
            Add(NamePilarNiebla, "Apagaste al menos un fuego con la boquilla de niebla.");

        if (AllCiviliansRescuedThisLevel())
            Add(NameLlévameLuna, "Rescataste a todos los civiles de este nivel.");

        if (mezzanineCivilianDied || OptionalMezzanineDied())
            Add(NameMalDia, "El civil opcional del mezanine no sobrevivió.");

        if (!usedOxygenPickup && LevelHasOxygenPickup())
            Add(NamePulmones, "No usaste el tanque de O2 en este nivel.");

        float suit01 = combat?.Heat != null ? combat.Heat.SuitHpNormalized : 1f;
        int suitPct = Mathf.RoundToInt(suit01 * 100f);
        if (suit01 >= 0.999f)
            Add(NameSinRasguño, $"Terminaste con el traje al {suitPct}%.");
        else if (suit01 <= 0.30f)
            Add(NameAlRojoVivo, $"Terminaste con el traje al {suitPct}% (≤30%).");

        if (usedHose && usedExtA && usedAxe && usedExtB)
            Add(NameMaestroEquipo, "Usaste manguera, Ext A, hacha y Ext B en el mismo nivel.");

        float water01 = combat?.Truck != null ? combat.Truck.Normalized : 1f;
        int waterPct = Mathf.RoundToInt(water01 * 100f);
        if (water01 <= 0.30f)
            Add(NameUltimaGota, $"Terminaste con {waterPct}% de agua (≤30%).");

        if (sparksDestroyed >= SparksForChispas)
            Add(NameChispas, $"Destruiste {sparksDestroyed} chispas del jefe (mínimo {SparksForChispas}).");

        if (earnedCache.Count > 0)
            overlayShownAt = Time.unscaledTime;

        return earnedCache;
    }

    static void Add(string name, string reason) =>
        earnedCache.Add(new EarnedMedal { Name = name, Reason = reason });

    /// <summary>
    /// Call each frame while OverlayActive. Returns true the frame Enter dismisses it.
    /// </summary>
    public static bool TickOverlayInput()
    {
        if (!OverlayActive) return false;
        if (Time.unscaledTime - overlayShownAt < OverlayInputDelay)
            return false;
        if (!RedlineGamepad.DialogueConfirmDown())
            return false;
        overlayDismissed = true;
        return true;
    }

    static bool LevelHasOxygenPickup()
    {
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
    /// Centered Medallas card: title, name + reason per medal, Enter icon only at bottom.
    /// </summary>
    public static void DrawOverlay()
    {
        if (!OverlayActive) return;

        RedlinePromptIcons.Ensure();
        Texture2D continueIcon = RedlinePromptIcons.ContinueIcon;
        if (continueIcon == null)
            continueIcon = iconKeyEnter != null
                ? iconKeyEnter
                : Resources.Load<Texture2D>("HUD/icon-key-enter");

        var nameStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true
        };
        var reasonStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true
        };

        float w = Mathf.Min(520f, Screen.width - 48f);
        float pad = 14f;
        float titleH = 28f;
        float enterH = 28f;
        float gap = 10f;

        float listH = 0f;
        float textW = w - pad * 2f;
        for (int i = 0; i < earnedCache.Count; i++)
        {
            float nameH = nameStyle.CalcHeight(new GUIContent("★ " + earnedCache[i].Name), textW);
            float reasonH = reasonStyle.CalcHeight(new GUIContent(earnedCache[i].Reason), textW);
            listH += nameH + reasonH + 8f;
        }

        float h = pad + titleH + 8f + listH + gap + enterH + pad;
        h = Mathf.Min(h, Screen.height - 40f);
        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);

        RedlineUiCards.DrawCard(rect, accentLeft: true);
        RedlineUiCards.DrawSectionHeader(
            new Rect(rect.x + pad, rect.y + pad, rect.width - pad * 2f, titleH), "Medallas", 16);
        GUI.color = RedlineUiCards.CreamText;

        float y = rect.y + pad + titleH + 8f;
        float listBottom = rect.yMax - pad - enterH - gap;
        for (int i = 0; i < earnedCache.Count; i++)
        {
            if (y >= listBottom) break;
            float nameH = nameStyle.CalcHeight(new GUIContent("★ " + earnedCache[i].Name), textW);
            float reasonH = reasonStyle.CalcHeight(new GUIContent(earnedCache[i].Reason), textW);
            GUI.Label(new Rect(rect.x + pad, y, textW, nameH), "★ " + earnedCache[i].Name, nameStyle);
            y += nameH;
            GUI.color = new Color(0.95f, 0.92f, 0.86f, 0.95f);
            GUI.Label(new Rect(rect.x + pad, y, textW, reasonH), earnedCache[i].Reason, reasonStyle);
            GUI.color = RedlineUiCards.CreamText;
            y += reasonH + 8f;
        }

        // Enter / Cross icon only — no extra tip text clutter.
        float keyH = 24f;
        float keyY = rect.yMax - pad - keyH;
        if (continueIcon != null)
        {
            float aspect = continueIcon.width / (float)Mathf.Max(1, continueIcon.height);
            float keyW = keyH * Mathf.Clamp(aspect, 0.85f, 2.8f);
            GUI.color = Color.white;
            GUI.DrawTexture(
                new Rect(rect.x + (rect.width - keyW) * 0.5f, keyY, keyW, keyH),
                continueIcon,
                ScaleMode.ScaleToFit,
                true);
        }
        else
        {
            var tip = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            GUI.Label(new Rect(rect.x + pad, keyY, textW, keyH),
                RedlinePromptIcons.PreferPad ? "Cross" : "Enter", tip);
        }
        GUI.color = Color.white;
    }
}
