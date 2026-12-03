using UnityEngine;

/// <summary>
/// Shared orange translucent card look for main menu, level select, dialogues, pause.
/// </summary>
public static class RedlineUiCards
{
    public static readonly Color Fill = new Color(0.95f, 0.48f, 0.12f, 0.55f);
    public static readonly Color Accent = new Color(1f, 0.62f, 0.18f, 0.92f);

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
}
