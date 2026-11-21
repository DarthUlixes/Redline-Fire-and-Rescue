using UnityEngine;

/// <summary>
/// Combat HUD: O2 / Traje / Calor / Agua icons + colored text.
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

    static readonly Color BlueUi = new Color(0.35f, 0.7f, 1f);
    static readonly Color GreenUi = new Color(0.35f, 0.9f, 0.4f);
    static readonly Color YellowUi = new Color(1f, 0.9f, 0.25f);
    static readonly Color OrangeUi = new Color(1f, 0.55f, 0.15f);
    static readonly Color RedUi = new Color(1f, 0.28f, 0.22f);

    const float IconSize = 28f;
    const float RowH = 34f;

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

        GUILayout.BeginArea(new Rect(pad, Screen.height - 120f, 440f, 110f));
        GUILayout.BeginHorizontal();
        for (int i = 0; i < eq.Tools.Length; i++)
        {
            var tool = eq.Tools[i];
            string mark = i == eq.ActiveIndex ? ">" : " ";
            string charge = tool.infiniteWhileSupplied
                ? (truck != null ? $"{truck.Liters:0}L" : (spanish ? "mang." : "hose"))
                : $"{tool.charge:0}";
            GUILayout.Box($"{mark}[{i + 1}] {tool.displayName}\n{charge}", GUILayout.Width(95f), GUILayout.Height(54f));
        }
        GUILayout.EndHorizontal();
        if (eq.ActiveTool == ToolKind.Hose)
        {
            GUILayout.Label(spanish
                ? $"Boquilla: {nozzle.ModeLabel}  · Espacio  · Espacio+W/S  · Niebla enfría °C"
                : $"Nozzle: {nozzle.ModeLabel}  · Space  · Space+W/S  · Fog cools °C", labelStyle);
        }
        else if (spanish)
        {
            GUILayout.Label("Espacio = usar herramienta", labelStyle);
        }
        GUILayout.EndArea();

        int outCount = combat.CountExtinguished();
        int total = Mathf.Max(1, combat.CountFires());
        float pctOut = (1f - combat.TotalFireRemaining01()) * 100f;
        GUILayout.BeginArea(new Rect(Screen.width - 280f - pad, Screen.height - 90f, 280f, 80f));
        GUILayout.Box(spanish
            ? $"OBJETIVO\nFuegos {outCount}/{total} · {pctOut:0}%"
            : $"OBJECTIVE\nFires {outCount}/{total} · {pctOut:0}%");
        GUILayout.EndArea();

        if (combat.HasFeedback)
        {
            var style = new GUIStyle(GUI.skin.box) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
            GUI.Box(new Rect(Screen.width * 0.5f - 230f, Screen.height - 160f, 460f, 40f), combat.LastFeedback, style);
        }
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
