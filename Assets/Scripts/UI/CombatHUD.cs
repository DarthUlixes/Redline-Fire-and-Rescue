using UnityEngine;

/// <summary>
/// Combat HUD: O2 / Traje / Calor / Agua / PSI / tool slots 1–3 / incendios.
/// Icons: Resources/HUD (also Assets/Art/UI).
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
    [SerializeField] Texture2D iconIncendios;

    static readonly Color BlueUi = new Color(0.35f, 0.7f, 1f);
    static readonly Color GreenUi = new Color(0.35f, 0.9f, 0.4f);
    static readonly Color YellowUi = new Color(1f, 0.9f, 0.25f);
    static readonly Color OrangeUi = new Color(1f, 0.55f, 0.15f);
    static readonly Color RedUi = new Color(1f, 0.28f, 0.22f);
    static readonly Color ActiveToolBg = new Color(0.95f, 0.78f, 0.2f, 0.95f);
    static readonly Color IdleToolBg = new Color(0.12f, 0.14f, 0.18f, 0.88f);

    const float IconSize = 28f;
    const float RowH = 34f;
    const float ToolIconSize = 40f;

    public void Bind(FirefighterCombatController c, bool useSpanish = false)
    {
        combat = c;
        spanish = useSpanish;
        EnsureIcons();
    }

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
        if (iconIncendios == null) iconIncendios = Resources.Load<Texture2D>("HUD/icon-incendios");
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

        float pad = 12f;
        var labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, richText = true };
        var boxStyle = new GUIStyle(GUI.skin.box) { fontSize = 14, richText = true, alignment = TextAnchor.MiddleLeft };

        GUILayout.BeginArea(new Rect(pad, pad, 380f, 220f));

        Color prev = GUI.color;
        GUI.color = BlueUi;
        DrawIconRow(iconO2, $"O2  {Bar(o2.Normalized)}  {Mathf.RoundToInt(o2.Oxygen)}%", boxStyle, BlueUi);
        GUI.color = prev;
        if (o2.IsLow)
        {
            GUI.color = YellowUi;
            GUILayout.Label(spanish ? "O2 BAJO" : "LOW O2", labelStyle);
            GUI.color = prev;
        }

        if (heat.IsCelsiusMode)
        {
            Color zc = ZoneColor(heat.CurrentZone);
            string zone = spanish ? heat.ZoneLabelSpanish : heat.CurrentZone.ToString();
            DrawIconRow(iconCalor, $"°C  {Bar(heat.Normalized)}  {heat.Celsius:0}°C  · {zone}", boxStyle, zc);

            string suitLabel = spanish
                ? $"Traje  {Bar(heat.SuitHpNormalized)}  {Mathf.RoundToInt(heat.SuitHp)}%"
                : $"Suit  {Bar(heat.SuitHpNormalized)}  {Mathf.RoundToInt(heat.SuitHp)}%";
            DrawIconRow(iconTraje, suitLabel, boxStyle, Color.white);

            if (heat.CurrentZone >= HeatSystem.Zone.Peligro)
            {
                GUI.color = RedUi;
                GUILayout.Label(spanish ? $"PELIGRO >{heat.PeligroThreshold:0}°C — RETIRA" : "DANGER — RETREAT", labelStyle);
                GUI.color = prev;
            }
        }
        else
        {
            DrawIconRow(iconCalor, spanish
                ? $"CALOR {Bar(heat.Normalized)}  {Mathf.RoundToInt(heat.Heat)}%"
                : $"HEAT {Bar(heat.Normalized)}  {Mathf.RoundToInt(heat.Heat)}%", boxStyle, Color.white);
            if (heat.IsStunned) GUILayout.Label(spanish ? "ATURDIDO" : "STUNNED", labelStyle);
        }
        GUILayout.EndArea();

        GUILayout.BeginArea(new Rect(Screen.width - 340f - pad, pad, 340f, 140f));
        if (truck != null)
        {
            DrawIconRow(iconAgua, spanish
                ? $"AGUA  {truck.Liters:0} / {truck.MaxLiters:0} L"
                : $"WATER  {truck.Liters:0} / {truck.MaxLiters:0} L", boxStyle, BlueUi);
            DrawIconRow(iconPsi, $"PSI  {truck.Psi:0}", boxStyle, BlueUi);
            if (truck.IsSupplying)
            {
                DrawIconRow(iconAgua, spanish
                    ? $"ABASTECIENDO  {Mathf.RoundToInt(truck.SupplyProgress * 100f)}%"
                    : $"SUPPLYING  {Mathf.RoundToInt(truck.SupplyProgress * 100f)}%", boxStyle, BlueUi);
            }
        }
        GUILayout.EndArea();

        DrawToolStrip(eq, nozzle, pad, labelStyle);
        DrawFireObjective(pad, boxStyle);

        if (combat.HasFeedback)
        {
            var style = new GUIStyle(GUI.skin.box) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
            GUI.Box(new Rect(Screen.width * 0.5f - 230f, Screen.height - 160f, 460f, 40f), combat.LastFeedback, style);
        }
    }

    void DrawToolStrip(EquipmentSystem eq, NozzleSystem nozzle, float pad, GUIStyle labelStyle)
    {
        if (eq == null) return;

        Texture2D[] icons = { iconManguera, iconExtintor, iconHacha };
        string[] keys = { "1", "2", "3" };
        int slots = Mathf.Min(3, eq.Tools.Length);

        float stripW = slots * 92f + 20f;
        GUILayout.BeginArea(new Rect(pad, Screen.height - 128f, stripW, 118f));
        GUILayout.BeginHorizontal();
        for (int i = 0; i < slots; i++)
        {
            bool active = i == eq.ActiveIndex;
            var tool = eq.Tools[i];
            string charge = tool.infiniteWhileSupplied
                ? (combat.Truck != null ? $"{combat.Truck.Liters:0}L" : (spanish ? "mang." : "hose"))
                : $"{tool.charge:0}";

            Rect slot = GUILayoutUtility.GetRect(86f, 72f, GUILayout.Width(86f), GUILayout.Height(72f));
            Color prev = GUI.color;
            GUI.color = active ? ActiveToolBg : IdleToolBg;
            GUI.Box(slot, GUIContent.none);
            GUI.color = Color.white;

            if (icons[i] != null)
            {
                float ix = slot.x + (slot.width - ToolIconSize) * 0.5f;
                GUI.DrawTexture(new Rect(ix, slot.y + 6f, ToolIconSize, ToolIconSize), icons[i], ScaleMode.ScaleToFit, true);
            }

            var keyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperLeft
            };
            GUI.Label(new Rect(slot.x + 6f, slot.y + 4f, 24f, 18f), keys[i], keyStyle);

            var nameStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.LowerCenter,
                wordWrap = true
            };
            string name = !string.IsNullOrEmpty(tool.displayName) ? tool.displayName : keys[i];
            GUI.Label(new Rect(slot.x + 2f, slot.yMax - 28f, slot.width - 4f, 26f), $"{name}\n{charge}", nameStyle);
            GUI.color = prev;
        }
        GUILayout.EndHorizontal();

        if (eq.ActiveTool == ToolKind.Hose && nozzle != null)
        {
            GUILayout.Label(spanish
                ? $"Boquilla: {nozzle.ModeLabel}  · Espacio  · Espacio+W/S"
                : $"Nozzle: {nozzle.ModeLabel}  · Space  · Space+W/S", labelStyle);
        }
        else if (spanish)
        {
            GUILayout.Label("Espacio = usar herramienta", labelStyle);
        }
        GUILayout.EndArea();
    }

    void DrawFireObjective(float pad, GUIStyle boxStyle)
    {
        int outCount = combat.CountExtinguished();
        int total = Mathf.Max(1, combat.CountFires());
        float pctOut = (1f - combat.TotalFireRemaining01()) * 100f;
        string text = spanish
            ? $"INCENDIOS  {outCount}/{total}  · {pctOut:0}%"
            : $"FIRES  {outCount}/{total}  · {pctOut:0}%";

        float w = 300f;
        var area = new Rect(Screen.width - w - pad, Screen.height - 90f, w, 70f);
        GUI.BeginGroup(area);
        GUI.color = new Color(0.1f, 0.12f, 0.15f, 0.9f);
        GUI.Box(new Rect(0, 0, w, 64f), GUIContent.none);
        GUI.color = Color.white;
        if (iconIncendios != null)
            GUI.DrawTexture(new Rect(10f, 12f, 40f, 40f), iconIncendios, ScaleMode.ScaleToFit, true);
        var style = new GUIStyle(boxStyle) { fontSize = 15, alignment = TextAnchor.MiddleLeft };
        GUI.Label(new Rect(58f, 12f, w - 70f, 40f), text, style);
        GUI.EndGroup();
    }

    static void DrawIconRow(Texture2D icon, string text, GUIStyle boxStyle, Color tint)
    {
        GUILayout.BeginHorizontal(GUILayout.Height(RowH));
        Rect r = GUILayoutUtility.GetRect(IconSize + 6f, RowH, GUILayout.Width(IconSize + 6f));
        if (icon != null)
        {
            Color prev = GUI.color;
            GUI.color = Color.white;
            float padY = (r.height - IconSize) * 0.5f;
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + padY, IconSize, IconSize), icon, ScaleMode.ScaleToFit, true);
            GUI.color = prev;
        }
        GUI.color = tint;
        GUILayout.Box(text, boxStyle, GUILayout.ExpandWidth(true), GUILayout.Height(RowH));
        GUILayout.EndHorizontal();
    }

    static Color ZoneColor(HeatSystem.Zone z)
    {
        switch (z)
        {
            case HeatSystem.Zone.Seguro: return BlueUi;
            case HeatSystem.Zone.Entrando: return GreenUi;
            case HeatSystem.Zone.Medio: return YellowUi;
            case HeatSystem.Zone.Alto: return OrangeUi;
            default: return RedUi; // Peligro
        }
    }

    static string Bar(float n)
    {
        n = Mathf.Clamp01(n);
        int filled = Mathf.RoundToInt(n * 10f);
        return new string('|', filled) + new string('.', 10 - filled);
    }
}
