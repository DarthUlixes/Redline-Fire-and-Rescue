using UnityEngine;

/// <summary>
/// Combat HUD: O2, heat (°C on Level 1), water, tools, objective.
/// Tutorial dialogue lives in TutorialDirector — keep this bar-only.
/// </summary>
public class CombatHUD : MonoBehaviour
{
    [SerializeField] FirefighterCombatController combat;
    [SerializeField] bool spanish;

    public void Bind(FirefighterCombatController c, bool useSpanish = false)
    {
        combat = c;
        spanish = useSpanish;
    }

    void OnGUI()
    {
        if (combat == null)
        {
            combat = FindObjectOfType<FirefighterCombatController>();
            if (combat == null) return;
        }

        var o2 = combat.Oxygen;
        var heat = combat.Heat;
        var truck = combat.Truck;
        var eq = combat.Equipment;
        var nozzle = combat.Nozzle;

        float pad = 12f;
        GUI.skin.label.fontSize = 16;
        GUI.skin.box.fontSize = 14;

        GUILayout.BeginArea(new Rect(pad, pad, 300f, 120f));
        GUILayout.Box($"O2  {Bar(o2.Normalized)}  {Mathf.RoundToInt(o2.Oxygen)}%");
        if (o2.IsLow) GUILayout.Label(spanish ? "O2 BAJO" : "LOW O2");

        if (heat.IsCelsiusMode)
        {
            float t = heat.Celsius;
            GUILayout.Box($"°C  {Bar(heat.Normalized)}  {t:0.0}°C  (máx {heat.FatalCelsius:0}°C)");
            if (heat.Failed) GUILayout.Label(spanish ? "CALOR FATAL" : "HEAT FATAL");
        }
        else
        {
            GUILayout.Box(spanish
                ? $"CALOR {Bar(heat.Normalized)}  {Mathf.RoundToInt(heat.Heat)}%"
                : $"HEAT {Bar(heat.Normalized)}  {Mathf.RoundToInt(heat.Heat)}%");
            if (heat.IsStunned) GUILayout.Label(spanish ? "ATURDIDO" : "STUNNED");
        }
        GUILayout.EndArea();

        GUILayout.BeginArea(new Rect(Screen.width - 300f - pad, pad, 300f, 110f));
        if (truck != null)
        {
            GUILayout.Box(spanish
                ? $"AGUA  {truck.Liters:0} / {truck.MaxLiters:0} L"
                : $"WATER  {truck.Liters:0} / {truck.MaxLiters:0} L");
            GUILayout.Box($"PSI  {truck.Psi:0}");
            if (truck.IsSupplying)
                GUILayout.Box(spanish
                    ? $"ABASTECIENDO  {Mathf.RoundToInt(truck.SupplyProgress * 100f)}%"
                    : $"SUPPLYING  {Mathf.RoundToInt(truck.SupplyProgress * 100f)}%");
        }
        GUILayout.EndArea();

        GUILayout.BeginArea(new Rect(pad, Screen.height - 120f, 440f, 110f));
        GUILayout.BeginHorizontal();
        for (int i = 0; i < eq.Tools.Length; i++)
        {
            var t = eq.Tools[i];
            string mark = i == eq.ActiveIndex ? ">" : " ";
            string charge = t.infiniteWhileSupplied
                ? (truck != null ? $"{truck.Liters:0}L" : (spanish ? "mang." : "hose"))
                : $"{t.charge:0}";
            GUILayout.Box($"{mark}[{i + 1}] {t.displayName}\n{charge}", GUILayout.Width(95f), GUILayout.Height(54f));
        }
        GUILayout.EndHorizontal();
        if (eq.ActiveTool == ToolKind.Hose)
        {
            GUILayout.Label(spanish
                ? $"Boquilla: {nozzle.ModeLabel}  · Espacio=chorro  · Espacio+W/S=apuntar"
                : $"Nozzle: {nozzle.ModeLabel}  · Space  · Space+W/S aim");
        }
        else if (spanish)
        {
            GUILayout.Label("Espacio = usar herramienta");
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

    static string Bar(float n)
    {
        n = Mathf.Clamp01(n);
        int filled = Mathf.RoundToInt(n * 10f);
        return new string('|', filled) + new string('.', 10 - filled);
    }
}
