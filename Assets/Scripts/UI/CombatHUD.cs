using UnityEngine;

/// <summary>
/// Greybox HUD: O2, Heat, Water L, PSI, tool slots, objective, SUPPLYING.
/// </summary>
public class CombatHUD : MonoBehaviour
{
    [SerializeField] FirefighterCombatController combat;

    public void Bind(FirefighterCombatController c) => combat = c;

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

        // Top-left: O2 + Heat
        GUILayout.BeginArea(new Rect(pad, pad, 280f, 120f));
        GUILayout.Box($"O2  {Bar(o2.Normalized)}  {Mathf.RoundToInt(o2.Oxygen)}%");
        if (o2.IsLow) GUILayout.Label("<color=yellow>LOW O2</color>");
        GUILayout.Box($"HEAT {Bar(heat.Normalized)}  {Mathf.RoundToInt(heat.Heat)}%");
        if (heat.IsStunned) GUILayout.Label("STUNNED");
        GUILayout.EndArea();

        // Top-right: water + PSI
        GUILayout.BeginArea(new Rect(Screen.width - 300f - pad, pad, 300f, 110f));
        if (truck != null)
        {
            GUILayout.Box($"WATER  {truck.Liters:0} / {truck.MaxLiters:0} L");
            GUILayout.Box($"PSI  {truck.Psi:0}");
            if (truck.IsSupplying)
                GUILayout.Box($"SUPPLYING  {Mathf.RoundToInt(truck.SupplyProgress * 100f)}%");
        }
        GUILayout.EndArea();

        // Bottom-left: tools
        GUILayout.BeginArea(new Rect(pad, Screen.height - 130f, 420f, 120f));
        GUILayout.BeginHorizontal();
        for (int i = 0; i < eq.Tools.Length; i++)
        {
            var t = eq.Tools[i];
            string mark = i == eq.ActiveIndex ? ">" : " ";
            string charge = t.infiniteWhileSupplied
                ? (truck != null ? $"{truck.Liters:0}L" : "hose")
                : $"{t.charge:0}";
            string box = $"{mark}[{i + 1}] {t.displayName}\n{charge}";
            GUILayout.Box(box, GUILayout.Width(95f), GUILayout.Height(54f));
        }
        GUILayout.EndHorizontal();
        if (eq.ActiveTool == ToolKind.Hose)
            GUILayout.Label($"Nozzle: {nozzle.ModeLabel}  (Q/E or Wheel)");
        GUILayout.EndArea();

        // Bottom-right: objective
        int outCount = combat.CountExtinguished();
        int total = Mathf.Max(1, combat.CountFires());
        float pctOut = (1f - combat.TotalFireRemaining01()) * 100f;
        GUILayout.BeginArea(new Rect(Screen.width - 280f - pad, Screen.height - 100f, 280f, 90f));
        GUILayout.Box($"OBJECTIVE\nFires out {outCount}/{total}\nExtinguished {pctOut:0}%");
        GUILayout.EndArea();

        // Center feedback
        if (combat.HasFeedback)
        {
            var style = new GUIStyle(GUI.skin.box) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            GUI.Box(new Rect(Screen.width * 0.5f - 220f, 80f, 440f, 48f), combat.LastFeedback, style);
        }

        if (o2.Failed)
        {
            var style = new GUIStyle(GUI.skin.box) { fontSize = 28, alignment = TextAnchor.MiddleCenter };
            GUI.Box(new Rect(Screen.width * 0.5f - 200f, Screen.height * 0.4f, 400f, 60f), "O2 EMPTY — RETREAT", style);
        }
    }

    static string Bar(float n)
    {
        n = Mathf.Clamp01(n);
        int filled = Mathf.RoundToInt(n * 10f);
        return new string('|', filled) + new string('.', 10 - filled);
    }
}
