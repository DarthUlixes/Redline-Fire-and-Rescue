using UnityEngine;

/// <summary>
/// Combat HUD with segmented stat bars + existing Resources/HUD icons.
/// </summary>
public class CombatHUD : MonoBehaviour
{
    [SerializeField] FirefighterCombatController combat;
    [SerializeField] bool spanish;
    [SerializeField] Texture2D iconO2;
    [SerializeField] Texture2D iconTraje;
    [SerializeField] Texture2D iconAgua;
    [SerializeField] Texture2D iconPsi;
    [SerializeField] Texture2D iconCalor;
    [SerializeField] Texture2D iconManguera;
    [SerializeField] Texture2D iconExtintor;
    [SerializeField] Texture2D iconHacha;
    [SerializeField] Texture2D iconClaseB;
    [SerializeField] Texture2D iconIncendios;
    [SerializeField] Texture2D iconKey1;
    [SerializeField] Texture2D iconKey2;
    [SerializeField] Texture2D iconKey3;
    [SerializeField] Texture2D iconKey4;

    static readonly Color BlueUi = new Color(0.35f, 0.72f, 1f);
    static readonly Color GreenUi = new Color(0.35f, 0.9f, 0.4f);
    static readonly Color YellowUi = new Color(1f, 0.9f, 0.25f);
    static readonly Color OrangeUi = new Color(1f, 0.55f, 0.15f); // heat zone status only
    static readonly Color RedUi = RedlineUiCards.Accent;
    static readonly Color ActiveToolBg = RedlineUiCards.ActiveTool;
    static readonly Color IdleToolBg = RedlineUiCards.IdleTool;
    static readonly Color BarTrack = new Color(0.10f, 0.10f, 0.11f, 0.92f);
    static readonly Color BarBorder = new Color(0.35f, 0.35f, 0.38f, 0.9f);

    const float IconSize = 28f;
    const float RowH = 34f;
    const float TitleColW = 48f;   // compact — just clears the bar
    const float ValueColW = 100f;  // fits "420 / 500 L" / "30°C · Seguro"
    const float ToolIconSize = 40f;
    const int Segments = 12;

    /// <summary>Max tool slots to draw (1–4). -1 = all four. Level 1 uses 2 (hose + Ext A).</summary>
    int visibleToolSlotLimit = -1;

    public void Bind(FirefighterCombatController c, bool useSpanish = false)
    {
        combat = c;
        spanish = useSpanish;
        EnsureIcons();
    }

    /// <summary>Limit HUD tool strip to the first N slots (e.g. 2 on tutorial). -1 restores all.</summary>
    public void SetVisibleToolSlotLimit(int limit) => visibleToolSlotLimit = limit;

    void Awake() => EnsureIcons();

    void EnsureIcons()
    {
        if (iconO2 == null) iconO2 = Resources.Load<Texture2D>("HUD/icon-o2");
        if (iconTraje == null) iconTraje = Resources.Load<Texture2D>("HUD/icon-traje");
        if (iconAgua == null) iconAgua = Resources.Load<Texture2D>("HUD/icon-agua");
        if (iconPsi == null) iconPsi = Resources.Load<Texture2D>("HUD/icon-psi");
        if (iconCalor == null) iconCalor = Resources.Load<Texture2D>("HUD/icon-calor");
        if (iconManguera == null) iconManguera = Resources.Load<Texture2D>("HUD/icon-manguera");
        if (iconExtintor == null) iconExtintor = Resources.Load<Texture2D>("HUD/icon-extintor");
        if (iconHacha == null) iconHacha = Resources.Load<Texture2D>("HUD/icon-hacha");
        // Clase B reuses extinguisher art until a dedicated icon ships.
        if (iconClaseB == null) iconClaseB = Resources.Load<Texture2D>("HUD/icon-extintor");
        if (iconIncendios == null) iconIncendios = Resources.Load<Texture2D>("HUD/icon-incendios");
        if (iconKey1 == null) iconKey1 = Resources.Load<Texture2D>("HUD/icon-key-1");
        if (iconKey2 == null) iconKey2 = Resources.Load<Texture2D>("HUD/icon-key-2");
        if (iconKey3 == null) iconKey3 = Resources.Load<Texture2D>("HUD/icon-key-3");
        if (iconKey4 == null) iconKey4 = Resources.Load<Texture2D>("HUD/icon-key-4");
    }

    void OnGUI()
    {
        if (combat == null)
        {
            combat = FindObjectOfType<FirefighterCombatController>();
            if (combat == null) return;
        }
        EnsureIcons();

        var o2 = combat.Oxygen;
        var heat = combat.Heat;
        var truck = combat.Truck;
        var eq = combat.Equipment;
        var nozzle = combat.Nozzle;

        float pad = 10f;
        var labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };
        float y = pad;
        float leftW = 340f;
        const float rowGap = 3f;

        DrawStatRow(new Rect(pad, y, leftW, RowH), iconO2, "O2", o2.Normalized,
            $"{Mathf.RoundToInt(o2.Oxygen)}%", BlueUi);
        y += RowH + rowGap;
        if (o2.IsLow)
        {
            GUI.color = YellowUi;
            GUI.Label(new Rect(pad + IconSize + 4f, y - 1f, 100f, 16f), spanish ? "O2 BAJO" : "LOW O2", labelStyle);
            GUI.color = Color.white;
            y += 14f;
        }

        if (heat.IsCelsiusMode)
        {
            Color zc = ZoneColor(heat.CurrentZone);
            string zone = spanish ? heat.ZoneLabelSpanish : heat.CurrentZone.ToString();
            DrawStatRow(new Rect(pad, y, leftW, RowH), iconCalor, "°C", heat.Normalized,
                $"{heat.Celsius:0}°C · {zone}", zc);
            y += RowH + rowGap;
            DrawStatRow(new Rect(pad, y, leftW, RowH), iconTraje, spanish ? "Traje" : "Suit",
                heat.SuitHpNormalized, $"{Mathf.RoundToInt(heat.SuitHp)}%", Color.white);
            y += RowH + rowGap;
            if (heat.CurrentZone >= HeatSystem.Zone.Peligro)
            {
                GUI.color = RedUi;
                GUI.Label(new Rect(pad + IconSize + 4f, y, 260f, 18f),
                    spanish ? $"PELIGRO >{heat.PeligroThreshold:0}°C — RETIRA" : "DANGER — RETREAT", labelStyle);
                GUI.color = Color.white;
            }
        }
        else
        {
            DrawStatRow(new Rect(pad, y, leftW, RowH), iconCalor, spanish ? "CALOR" : "HEAT",
                heat.Normalized, $"{Mathf.RoundToInt(heat.Heat)}%", Color.white);
        }

        float rightW = 320f;
        float rightX = Screen.width - rightW - pad;
        float ry = pad;
        if (truck != null)
        {
            DrawStatRow(new Rect(rightX, ry, rightW, RowH), iconAgua, spanish ? "AGUA" : "WATER",
                truck.Normalized, $"{truck.Liters:0} / {truck.MaxLiters:0} L", BlueUi);
            ry += RowH + rowGap;
            float psiN = Mathf.InverseLerp(40f, 120f, truck.Psi);
            DrawStatRow(new Rect(rightX, ry, rightW, RowH), iconPsi, "PSI", psiN, $"{truck.Psi:0}", BlueUi);
            ry += RowH + rowGap;
            if (truck.IsSupplying)
            {
                DrawStatRow(new Rect(rightX, ry, rightW, RowH), iconAgua,
                    spanish ? "ABAST." : "SUPPLY", truck.SupplyProgress,
                    $"{Mathf.RoundToInt(truck.SupplyProgress * 100f)}%", BlueUi);
            }
        }

        DrawToolStrip(eq, nozzle, pad, labelStyle);
        DrawFireObjective(pad);
        DrawRescueObjective(pad);

        if (combat.HasFeedback)
        {
            var fb = new Rect(Screen.width * 0.5f - 230f, Screen.height - 160f, 460f, 40f);
            RedlineUiCards.DrawPanel(fb);
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
            GUI.color = RedlineUiCards.CreamText;
            GUI.Label(fb, combat.LastFeedback, style);
            GUI.color = Color.white;
        }
    }

    void DrawStatRow(Rect row, Texture2D icon, string title, float normalized, string value, Color fill)
    {
        // Layout: [icon] [title] [bar] [value] — labels/values never draw on segments.
        if (icon != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(row.x, row.y + (row.height - IconSize) * 0.5f, IconSize, IconSize),
                icon, ScaleMode.ScaleToFit, true);
        }

        float titleX = row.x + IconSize + 4f;
        var titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            clipping = TextClipping.Clip
        };
        GUI.color = RedlineUiCards.CreamText;
        GUI.Label(new Rect(titleX, row.y, TitleColW, row.height), title, titleStyle);

        float barX = titleX + TitleColW + 2f;
        float barW = Mathf.Max(72f, row.width - (barX - row.x) - ValueColW - 4f);
        float barH = 14f;
        float barY = row.y + (row.height - barH) * 0.5f;
        var track = new Rect(barX, barY, barW, barH);

        GUI.color = BarBorder;
        GUI.DrawTexture(new Rect(track.x - 1f, track.y - 1f, track.width + 2f, track.height + 2f),
            Texture2D.whiteTexture);
        GUI.color = BarTrack;
        GUI.DrawTexture(track, Texture2D.whiteTexture);

        float n = Mathf.Clamp01(normalized);
        int lit = Mathf.Clamp(Mathf.RoundToInt(n * Segments), 0, Segments);
        float gap = 1.5f;
        float segW = (track.width - gap * (Segments - 1)) / Segments;
        for (int i = 0; i < lit; i++)
        {
            float t = Segments <= 1 ? 1f : i / (float)(Segments - 1);
            Color c = Color.Lerp(fill, Color.Lerp(fill, Color.white, 0.35f), t * 0.45f);
            GUI.color = c;
            GUI.DrawTexture(new Rect(track.x + i * (segW + gap), track.y + 1.5f, segW, track.height - 3f),
                Texture2D.whiteTexture);
        }

        GUI.color = Color.white;
        var valueStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            clipping = TextClipping.Overflow
        };
        GUI.Label(new Rect(track.xMax + 4f, row.y, ValueColW, row.height), value, valueStyle);
    }

    void DrawToolStrip(EquipmentSystem eq, NozzleSystem nozzle, float pad, GUIStyle labelStyle)
    {
        if (eq == null) return;

        RedlinePromptIcons.Ensure();
        Texture2D[] icons = { iconManguera, iconExtintor, iconHacha, iconClaseB };
        // Pad (last pad input): L1 on slot 1, R1 on slot 4 always. Keyboard: 1–4 key PNGs.
        bool preferPad = RedlinePromptIcons.PreferPad;
        Texture2D[] keyIcons = preferPad
            ? new[]
            {
                RedlinePromptIcons.ToolSlotIcon(0),
                RedlinePromptIcons.ToolSlotIcon(1),
                RedlinePromptIcons.ToolSlotIcon(2),
                RedlinePromptIcons.ToolSlotIcon(3)
            }
            : new[]
            {
                RedlinePromptIcons.ToolSlotIcon(0) ?? iconKey1,
                RedlinePromptIcons.ToolSlotIcon(1) ?? iconKey2,
                RedlinePromptIcons.ToolSlotIcon(2) ?? iconKey3,
                RedlinePromptIcons.ToolSlotIcon(3) ?? iconKey4
            };
        string[] keys = { "1", "2", "3", "4" };
        int slots = Mathf.Min(4, eq.Tools.Length);
        // Pad mode: always show 4 slots so R1 stays on slot 4 (even empty/locked Class B).
        if (preferPad)
            slots = Mathf.Min(4, eq.Tools.Length);
        else if (visibleToolSlotLimit > 0)
            slots = Mathf.Min(slots, visibleToolSlotLimit);
        // Hide key4 / Clase B until pickup — unless pad mode (keep empty slot 4 for R1).
        bool showClassB = eq.GetCharge(ToolKind.ExtC) > 0.01f;
        int visibleSlots = 0;
        for (int i = 0; i < slots; i++)
        {
            if (!preferPad && eq.Tools[i].kind == ToolKind.ExtC && !showClassB) continue;
            visibleSlots++;
        }

        float stripW = visibleSlots * 92f + 20f;
        GUILayout.BeginArea(new Rect(pad, Screen.height - 128f, stripW, 118f));
        GUILayout.BeginHorizontal();
        for (int i = 0; i < slots; i++)
        {
            var tool = eq.Tools[i];
            bool lockedClassB = tool.kind == ToolKind.ExtC && !showClassB;
            if (!preferPad && lockedClassB)
                continue;

            bool active = !lockedClassB && i == eq.ActiveIndex;
            string charge;
            if (lockedClassB)
                charge = "—";
            else if (tool.kind == ToolKind.ExtB)
                charge = "—";
            else if (tool.infiniteWhileSupplied)
                charge = combat.Truck != null ? $"{combat.Truck.Liters:0}L" : (spanish ? "mang." : "hose");
            else
                charge = $"{tool.charge:0}";

            Rect slot = GUILayoutUtility.GetRect(86f, 72f, GUILayout.Width(86f), GUILayout.Height(72f));
            Color prev = GUI.color;
            if (active)
            {
                GUI.color = RedlineUiCards.ActiveToolOutline;
                GUI.DrawTexture(new Rect(slot.x - 2f, slot.y - 2f, slot.width + 4f, slot.height + 4f),
                    Texture2D.whiteTexture);
            }
            RedlineUiCards.DrawRoundedRect(slot, active ? ActiveToolBg : IdleToolBg);
            GUI.color = lockedClassB
                ? new Color(0.45f, 0.45f, 0.48f, 0.55f)
                : (active ? RedlineUiCards.Accent : RedlineUiCards.AccentSoft);
            GUI.DrawTexture(new Rect(slot.x + 2f, slot.y + 4f, 3f, slot.height - 8f), Texture2D.whiteTexture);
            GUI.color = lockedClassB ? new Color(1f, 1f, 1f, 0.35f) : Color.white;

            if (icons[i] != null && !lockedClassB)
            {
                float ix = slot.x + (slot.width - ToolIconSize) * 0.5f;
                GUI.DrawTexture(new Rect(ix, slot.y + 6f, ToolIconSize, ToolIconSize), icons[i], ScaleMode.ScaleToFit, true);
            }

            // Keyboard: key PNG / digit. Pad: L1 on slot1, R1 on slot4 (always); slots 2/3 blank.
            Texture2D keyTex = i < keyIcons.Length ? keyIcons[i] : null;
            GUI.color = Color.white;
            if (keyTex != null)
            {
                const float keySz = 22f;
                GUI.DrawTexture(new Rect(slot.x + 4f, slot.y + 3f, keySz, keySz), keyTex, ScaleMode.ScaleToFit, true);
            }
            else if (!preferPad)
            {
                var keyStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.UpperLeft
                };
                GUI.Label(new Rect(slot.x + 6f, slot.y + 4f, 24f, 18f), keys[i], keyStyle);
            }

            var nameStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.LowerCenter,
                wordWrap = true
            };
            string name = lockedClassB
                ? (spanish ? "Bloq." : "Locked")
                : (!string.IsNullOrEmpty(tool.displayName) ? tool.displayName : keys[i]);
            GUI.color = lockedClassB ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            GUI.Label(new Rect(slot.x + 2f, slot.yMax - 28f, slot.width - 4f, 26f), $"{name}\n{charge}", nameStyle);
            GUI.color = prev;
        }
        GUILayout.EndHorizontal();

        if (eq.ActiveTool == ToolKind.Hose && nozzle != null)
        {
            // Only the mode word (CHORRO / NIEBLA) in hot red; rest stays white.
            var nozzleStyle = new GUIStyle(labelStyle) { richText = true };
            string mode = nozzle.ModeLabel;
            string hex = ColorUtility.ToHtmlStringRGB(RedlineUiCards.AccentHot);
            string line = spanish
                ? (preferPad
                    ? $"Boquilla: <color=#{hex}><b>{mode}</b></color>  · R2/Cross  · stick apunta"
                    : $"Boquilla: <color=#{hex}><b>{mode}</b></color>  · Espacio  · Espacio+W/S")
                : (preferPad
                    ? $"Nozzle: <color=#{hex}><b>{mode}</b></color>  · R2/Cross  · stick aim"
                    : $"Nozzle: <color=#{hex}><b>{mode}</b></color>  · Space  · Space+W/S");
            Color prevNozzle = GUI.color;
            GUI.color = Color.white;
            GUILayout.Label(line, nozzleStyle);
            GUI.color = prevNozzle;
        }
        else if (spanish)
        {
            GUILayout.Label(
                RedlinePromptIcons.PreferPad ? "R2/Cross = usar herramienta" : "Espacio = usar herramienta",
                labelStyle);
        }
        GUILayout.EndArea();
    }

    void DrawFireObjective(float pad)
    {
        int outCount = combat.CountExtinguished();
        int total = Mathf.Max(1, combat.CountFires());
        // Extinguished threshold leaves a tiny residual intensity — force 100% when all out.
        float rem = combat.TotalFireRemaining01();
        int pctOut = (outCount >= total || rem <= 0.005f)
            ? 100
            : Mathf.Clamp(Mathf.RoundToInt((1f - rem) * 100f), 0, 99);
        string text = spanish
            ? $"INCENDIOS  {outCount}/{total}  · {pctOut}%"
            : $"FIRES  {outCount}/{total}  · {pctOut}%";

        float w = 300f;
        // Keep tops inside the stone floor/wall band (not poking into sky).
        float y = HasCivilianTargets() ? Screen.height - 112f : Screen.height - 58f;
        var area = new Rect(Screen.width - w - pad, y, w, 52f);
        RedlineUiCards.DrawPanel(new Rect(area.x, area.y, w, 48f));
        GUI.BeginGroup(area);
        GUI.color = Color.white;
        if (iconIncendios != null)
            GUI.DrawTexture(new Rect(10f, 4f, 40f, 40f), iconIncendios, ScaleMode.ScaleToFit, true);
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        style.normal.textColor = RedlineUiCards.CreamText;
        GUI.Label(new Rect(58f, 4f, w - 70f, 40f), text, style);
        GUI.color = Color.white;
        GUI.EndGroup();
    }

    void DrawRescueObjective(float pad)
    {
        var civs = FindObjectsOfType<CivilianRescue>();
        if (civs == null || civs.Length == 0) return;

        int total = civs.Length;
        int rescued = 0;
        for (int i = 0; i < civs.Length; i++)
        {
            if (civs[i] != null && civs[i].IsRescued)
                rescued++;
        }

        string text = spanish
            ? $"RESCATES  {rescued}/{total}"
            : $"RESCUES  {rescued}/{total}";

        float w = 300f;
        var area = new Rect(Screen.width - w - pad, Screen.height - 56f, w, 48f);
        RedlineUiCards.DrawPanel(new Rect(area.x, area.y, w, 44f));
        GUI.BeginGroup(area);
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        style.normal.textColor = RedlineUiCards.CreamText;
        GUI.Label(new Rect(14f, 2f, w - 28f, 40f), text, style);
        GUI.color = Color.white;
        GUI.EndGroup();
    }

    static bool HasCivilianTargets()
    {
        var civs = FindObjectsOfType<CivilianRescue>();
        return civs != null && civs.Length > 0;
    }

    static Color ZoneColor(HeatSystem.Zone z)
    {
        switch (z)
        {
            case HeatSystem.Zone.Seguro: return BlueUi;
            case HeatSystem.Zone.Entrando: return GreenUi;
            case HeatSystem.Zone.Medio: return YellowUi;
            case HeatSystem.Zone.Alto: return OrangeUi;
            default: return RedUi;
        }
    }
}
