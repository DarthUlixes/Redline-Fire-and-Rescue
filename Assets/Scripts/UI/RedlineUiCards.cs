using UnityEngine;

/// <summary>
/// Shared ROR-IT Bomberos UI: dark charcoal panels, bright red accents, white text,
/// // section headers, subtle rounded corners. Used by menu, dialogues, pause, HUD.
/// </summary>
public static class RedlineUiCards
{
    // ROR-IT palette (#1a1a1b / #252525 / #e63946)
    public static readonly Color PanelDark = new Color(0.102f, 0.102f, 0.106f, 0.94f); // #1a1a1b
    public static readonly Color Fill = new Color(0.145f, 0.145f, 0.145f, 0.94f);       // #252525
    public static readonly Color FillSolid = new Color(0.145f, 0.145f, 0.145f, 0.98f);
    public static readonly Color Accent = new Color(0.902f, 0.224f, 0.275f, 1f);         // #e63946
    /// <summary>Hover/button red pushed hotter for nozzle HUD labels (CHORRO/NIEBLA).</summary>
    public static readonly Color AccentHot = new Color(1f, 0.16f, 0.22f, 1f);
    public static readonly Color AccentSoft = new Color(0.902f, 0.224f, 0.275f, 0.55f);
    public static readonly Color IdleTool = new Color(0.145f, 0.145f, 0.145f, 0.92f);
    public static readonly Color ActiveTool = new Color(0.22f, 0.12f, 0.13f, 0.95f);
    public static readonly Color ActiveToolOutline = new Color(0.902f, 0.224f, 0.275f, 0.55f);
    public static readonly Color CreamText = Color.white; // kept name for call-site compat
    public static readonly Color MutedText = new Color(0.72f, 0.72f, 0.74f, 1f);
    public static readonly Color Border = new Color(0.28f, 0.28f, 0.30f, 0.9f);

    const float CornerRadius = 6f;
    const int RoundTexSize = 32;
    const int RoundTexRadius = 8;

    static Texture2D s_RoundWhite;

    static Texture2D RoundWhite
    {
        get
        {
            if (s_RoundWhite != null) return s_RoundWhite;
            s_RoundWhite = BuildRoundWhite(RoundTexSize, RoundTexRadius);
            return s_RoundWhite;
        }
    }

    static Texture2D BuildRoundWhite(int size, int radius)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            name = "RorItRoundWhite"
        };
        var px = new Color[size * size];
        float r = radius;
        float max = size - 1;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float ax = x < radius ? radius - x : (x > max - radius ? x - (max - radius) : 0f);
                float ay = y < radius ? radius - y : (y > max - radius ? y - (max - radius) : 0f);
                float a = 1f;
                if (ax > 0f && ay > 0f)
                {
                    float d = Mathf.Sqrt(ax * ax + ay * ay);
                    a = Mathf.Clamp01(r + 0.5f - d);
                }
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply(false, true);
        return tex;
    }

    /// <summary>Filled rounded rect (subtle ROR-IT corner radius).</summary>
    public static void DrawRoundedRect(Rect rect, Color color)
    {
        Color prev = GUI.color;
        GUI.color = color;
        var tex = RoundWhite;
        float rad = Mathf.Min(CornerRadius, rect.width * 0.5f, rect.height * 0.5f);
        // 9-slice via border insets matching generated radius ratio.
        float u = RoundTexRadius / (float)RoundTexSize;
        float bw = rad;
        float bh = rad;
        // Corners
        GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.y, bw, bh), tex, new Rect(0f, 1f - u, u, u));
        GUI.DrawTextureWithTexCoords(new Rect(rect.xMax - bw, rect.y, bw, bh), tex, new Rect(1f - u, 1f - u, u, u));
        GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.yMax - bh, bw, bh), tex, new Rect(0f, 0f, u, u));
        GUI.DrawTextureWithTexCoords(new Rect(rect.xMax - bw, rect.yMax - bh, bw, bh), tex, new Rect(1f - u, 0f, u, u));
        // Edges
        GUI.DrawTextureWithTexCoords(new Rect(rect.x + bw, rect.y, rect.width - 2f * bw, bh), tex, new Rect(u, 1f - u, 1f - 2f * u, u));
        GUI.DrawTextureWithTexCoords(new Rect(rect.x + bw, rect.yMax - bh, rect.width - 2f * bw, bh), tex, new Rect(u, 0f, 1f - 2f * u, u));
        GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.y + bh, bw, rect.height - 2f * bh), tex, new Rect(0f, u, u, 1f - 2f * u));
        GUI.DrawTextureWithTexCoords(new Rect(rect.xMax - bw, rect.y + bh, bw, rect.height - 2f * bh), tex, new Rect(1f - u, u, u, 1f - 2f * u));
        // Center
        GUI.DrawTexture(new Rect(rect.x + bw, rect.y + bh, rect.width - 2f * bw, rect.height - 2f * bh), Texture2D.whiteTexture);
        GUI.color = prev;
    }

    /// <param name="accentLeft">True = left bar (dialogs/menu). False = top bar (pause).</param>
    public static void DrawCard(Rect rect, bool accentLeft = true)
    {
        DrawRoundedRect(rect, Fill);
        // Thin border
        DrawRoundedBorder(rect, Border, 1f);
        Color prev = GUI.color;
        GUI.color = Accent;
        if (accentLeft)
            GUI.DrawTexture(new Rect(rect.x + 2f, rect.y + 6f, 3f, rect.height - 12f), Texture2D.whiteTexture);
        else
            GUI.DrawTexture(new Rect(rect.x + 8f, rect.y + 2f, rect.width - 16f, 3f), Texture2D.whiteTexture);
        GUI.color = prev;
    }

    /// <summary>Dark panel with thin red top accent (HUD objective cards).</summary>
    public static void DrawPanel(Rect rect)
    {
        DrawRoundedRect(rect, Fill);
        DrawRoundedBorder(rect, Border, 1f);
        Color prev = GUI.color;
        GUI.color = Accent;
        GUI.DrawTexture(new Rect(rect.x + 6f, rect.y + 2f, rect.width - 12f, 2f), Texture2D.whiteTexture);
        GUI.color = prev;
    }

    static void DrawRoundedBorder(Rect rect, Color color, float thickness)
    {
        // Lightweight edge lines (corners stay soft via fill).
        Color prev = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(new Rect(rect.x + CornerRadius, rect.y, rect.width - 2f * CornerRadius, thickness), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x + CornerRadius, rect.yMax - thickness, rect.width - 2f * CornerRadius, thickness), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x, rect.y + CornerRadius, thickness, rect.height - 2f * CornerRadius), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.xMax - thickness, rect.y + CornerRadius, thickness, rect.height - 2f * CornerRadius), Texture2D.whiteTexture);
        GUI.color = prev;
    }

    /// <summary>ROR-IT section header in accent red (uppercase, no // prefix).</summary>
    public static string SectionLabel(string title)
    {
        if (string.IsNullOrEmpty(title)) return "";
        string t = title.Trim();
        while (t.StartsWith("//"))
            t = t.Substring(2).TrimStart();
        return t.ToUpperInvariant();
    }

    public static void DrawSectionHeader(Rect rect, string title, int fontSize = 14)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = fontSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperLeft,
            clipping = TextClipping.Clip
        };
        style.normal.textColor = Accent;
        GUI.Label(rect, SectionLabel(title), style);
    }

    /// <summary>Dark card + white label button (menu / pause / end-of-level). Left-click.</summary>
    public static bool Button(Rect rect, string label, GUIStyle style, bool accentLeft = true)
    {
        DrawCard(rect, accentLeft);
        Color prev = GUI.color;
        GUI.color = CreamText;
        object hoverId = label + "@" + rect.x.ToString("0") + "," + rect.y.ToString("0");
        bool hovered = rect.Contains(Event.current.mousePosition);
        if (hovered)
        {
            // Soft red wash on hover (ROR-IT active feel).
            GUI.color = AccentSoft;
            GUI.DrawTexture(new Rect(rect.x + 4f, rect.y + 4f, rect.width - 8f, rect.height - 8f), Texture2D.whiteTexture);
            GUI.color = CreamText;
        }
        MenuUiSfx.TickHover(hoverId, hovered);
        bool hit = GUI.Button(rect, label, style);
        GUI.color = prev;
        if (hit)
            MenuUiSfx.PlaySelect();
        return hit;
    }

    /// <summary>
    /// Main-menu cards: confirm with mouse <b>right-click</b> on hover only.
    /// Left-click does nothing. Pad confirm is handled separately in Update.
    /// </summary>
    public static bool ButtonRightClick(Rect rect, string label, GUIStyle style, bool accentLeft = true)
    {
        DrawCard(rect, accentLeft);
        Color prev = GUI.color;
        GUI.color = CreamText;
        object hoverId = "rmb:" + label + "@" + rect.x.ToString("0") + "," + rect.y.ToString("0");
        bool hovered = Event.current != null && rect.Contains(Event.current.mousePosition);
        if (hovered)
        {
            GUI.color = AccentSoft;
            GUI.DrawTexture(new Rect(rect.x + 4f, rect.y + 4f, rect.width - 8f, rect.height - 8f), Texture2D.whiteTexture);
            GUI.color = CreamText;
        }
        MenuUiSfx.TickHover(hoverId, hovered);

        // Label only — avoid GUI.Button left-click activation.
        var labelStyle = new GUIStyle(style);
        labelStyle.normal.textColor = CreamText;
        labelStyle.normal.background = null;
        labelStyle.hover.textColor = CreamText;
        labelStyle.hover.background = null;
        labelStyle.active.textColor = CreamText;
        labelStyle.active.background = null;
        GUI.Label(rect, label, labelStyle);
        GUI.color = prev;

        if (Event.current == null) return false;
        if (Event.current.type == EventType.MouseUp &&
            Event.current.button == 1 &&
            hovered)
        {
            Event.current.Use();
            MenuUiSfx.PlaySelect();
            return true;
        }
        return false;
    }

    /// <summary>Solid red primary CTA (ROR-IT button).</summary>
    public static bool PrimaryButton(Rect rect, string label, GUIStyle style)
    {
        DrawRoundedRect(rect, Accent);
        Color prev = GUI.color;
        GUI.color = CreamText;
        object hoverId = "pri:" + label + "@" + rect.x.ToString("0") + "," + rect.y.ToString("0");
        bool hovered = rect.Contains(Event.current.mousePosition);
        MenuUiSfx.TickHover(hoverId, hovered);
        bool hit = GUI.Button(rect, label, style);
        GUI.color = prev;
        if (hit)
            MenuUiSfx.PlaySelect();
        return hit;
    }
}
