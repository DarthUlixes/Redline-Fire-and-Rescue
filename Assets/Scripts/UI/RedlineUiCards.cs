using UnityEngine;

/// <summary>
/// Shared orange translucent card look for main menu, level select, dialogues, pause, HUD.
/// </summary>
public static class RedlineUiCards
{
    public static readonly Color Fill = new Color(0.95f, 0.48f, 0.12f, 0.55f);
    public static readonly Color Accent = new Color(1f, 0.62f, 0.18f, 0.92f);
    public static readonly Color FillSolid = new Color(0.95f, 0.48f, 0.12f, 0.78f);
    public static readonly Color IdleTool = new Color(0.92f, 0.42f, 0.10f, 0.55f);
    /// <summary>Selected tool — soft amber wash (not a harsh white/red blast).</summary>
    public static readonly Color ActiveTool = new Color(1f, 0.58f, 0.22f, 0.70f);
    public static readonly Color ActiveToolOutline = new Color(1f, 0.78f, 0.45f, 0.45f);
    public static readonly Color CreamText = new Color(1f, 0.96f, 0.90f, 1f);

    /// <param name="accentLeft">True = left bar (dialogs/menu). False = top bar (pause).</param>
    public static void DrawCard(Rect rect, bool accentLeft = true)
    {
        Color prev = GUI.color;
        GUI.color = Fill;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Accent;
        if (accentLeft)
            GUI.DrawTexture(new Rect(rect.x, rect.y, 4f, rect.height), Texture2D.whiteTexture);
        else
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 4f), Texture2D.whiteTexture);
        GUI.color = prev;
    }

    /// <summary>Orange translucent panel without accent bar (HUD objective cards).</summary>
    public static void DrawPanel(Rect rect)
    {
        Color prev = GUI.color;
        GUI.color = Fill;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Accent;
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 3f), Texture2D.whiteTexture);
        GUI.color = prev;
    }

    /// <summary>Draw orange card then a transparent GUI button hit-target.</summary>
    public static bool Button(Rect rect, string label, GUIStyle style, bool accentLeft = true)
    {
        DrawCard(rect, accentLeft);
        Color prev = GUI.color;
        GUI.color = CreamText;
        // Unique hover id per label+slot so re-entering a different option taps again.
        object hoverId = label + "@" + rect.x.ToString("0") + "," + rect.y.ToString("0");
        bool hovered = rect.Contains(Event.current.mousePosition);
        MenuUiSfx.TickHover(hoverId, hovered);
        bool hit = GUI.Button(rect, label, style);
        GUI.color = prev;
        if (hit)
            MenuUiSfx.PlaySelect();
        return hit;
    }
}
