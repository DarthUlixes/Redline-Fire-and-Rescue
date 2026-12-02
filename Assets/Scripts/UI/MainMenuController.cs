using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Boot title → main menu → level select. Spanish UI. First scene in Build Settings.
/// Background: Resources/UI/title-screen-firefront (concept art).
/// </summary>
public class MainMenuController : MonoBehaviour
{
    public const string SceneName = "MainMenu";
    public const string Level1Scene = "Level1_Tutorial";
    public const string Level2Scene = "Level2_House";

    const string TitleBgResource = "UI/title-screen-firefront";
    const string FallbackBgResource = "UI/gameplay-truck-hydrant";

    enum Phase
    {
        BootTitle,
        MainMenu,
        LevelSelect
    }

    Phase phase = Phase.BootTitle;
    float blink;
    Texture2D whiteTex;
    Texture2D bgTex;

    static readonly Color SkyTop = new Color(0.12f, 0.14f, 0.18f, 1f);
    static readonly Color Ember = new Color(0.95f, 0.55f, 0.18f, 1f);
    static readonly Color Cream = new Color(0.94f, 0.91f, 0.86f, 1f);

    void Awake()
    {
        Time.timeScale = 1f;
        whiteTex = Texture2D.whiteTexture;
        bgTex = Resources.Load<Texture2D>(TitleBgResource);
        if (bgTex == null)
            bgTex = Resources.Load<Texture2D>(FallbackBgResource);

        var cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.backgroundColor = SkyTop;
            cam.clearFlags = CameraClearFlags.SolidColor;
        }
    }

    void Update()
    {
        blink += Time.unscaledDeltaTime;
        if (phase == Phase.BootTitle && Input.anyKeyDown)
            phase = Phase.MainMenu;
    }

    void OnGUI()
    {
        GUI.depth = -100;
        DrawAtmosphere();

        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;

        switch (phase)
        {
            case Phase.BootTitle:
                DrawBoot(cx, cy);
                break;
            case Phase.MainMenu:
                DrawMain(cx, cy);
                break;
            case Phase.LevelSelect:
                DrawLevelSelect(cx, cy);
                break;
        }
    }

    void DrawAtmosphere()
    {
        if (bgTex != null)
        {
            GUI.color = Color.white;
            DrawTextureCover(new Rect(0, 0, Screen.width, Screen.height), bgTex);
            // Soft vignette so brand/buttons stay readable over the firefront.
            GUI.color = new Color(0.02f, 0.03f, 0.05f, phase == Phase.BootTitle ? 0.35f : 0.48f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), whiteTex);
            GUI.color = Color.white;
            return;
        }

        // Fallback gradient if art missing.
        const int bands = 24;
        var skyBot = new Color(0.35f, 0.18f, 0.10f, 1f);
        for (int i = 0; i < bands; i++)
        {
            float t = i / (float)(bands - 1);
            GUI.color = Color.Lerp(SkyTop, skyBot, t);
            float y = Screen.height * (i / (float)bands);
            float h = Screen.height / (float)bands + 1f;
            GUI.DrawTexture(new Rect(0, y, Screen.width, h), whiteTex);
        }
        GUI.color = Color.white;
    }

    /// <summary>Full-bleed cover crop (edge-to-edge, no letterbox).</summary>
    static void DrawTextureCover(Rect dest, Texture2D tex)
    {
        if (tex == null) return;
        float screenAspect = dest.width / dest.height;
        float texAspect = (float)tex.width / tex.height;
        Rect uv;
        if (texAspect > screenAspect)
        {
            float w = screenAspect / texAspect;
            uv = new Rect((1f - w) * 0.5f, 0f, w, 1f);
        }
        else
        {
            float h = texAspect / screenAspect;
            uv = new Rect(0f, (1f - h) * 0.5f, 1f, h);
        }
        GUI.DrawTextureWithTexCoords(dest, tex, uv);
    }

    void DrawBoot(float cx, float cy)
    {
        var title = TitleStyle(42);
        var sub = TitleStyle(18);
        GUI.color = Ember;
        GUI.Label(new Rect(cx - 280f, cy - 90f, 560f, 50f), "REDLINE", title);
        GUI.color = Cream;
        GUI.Label(new Rect(cx - 280f, cy - 40f, 560f, 28f), "Fire & Rescue", sub);

        bool show = (Mathf.FloorToInt(blink * 2f) % 2) == 0;
        if (show)
        {
            var tip = TitleStyle(16);
            GUI.color = new Color(Cream.r, Cream.g, Cream.b, 0.95f);
            GUI.Label(new Rect(cx - 260f, cy + 50f, 520f, 28f), "Toca cualquier tecla para empezar", tip);
        }
        GUI.color = Color.white;
    }

    void DrawMain(float cx, float cy)
    {
        var title = TitleStyle(36);
        GUI.color = Ember;
        GUI.Label(new Rect(cx - 260f, cy - 140f, 520f, 44f), "REDLINE", title);
        GUI.color = Cream;
        GUI.Label(new Rect(cx - 260f, cy - 96f, 520f, 24f), "Fire & Rescue", TitleStyle(16));

        if (MenuButton(new Rect(cx - 140f, cy - 20f, 280f, 48f), "Jugar"))
            phase = Phase.LevelSelect;

        if (MenuButton(new Rect(cx - 140f, cy + 44f, 280f, 44f), "Salir"))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        GUI.color = Color.white;
    }

    void DrawLevelSelect(float cx, float cy)
    {
        GUI.color = Cream;
        GUI.Label(new Rect(cx - 260f, cy - 130f, 520f, 36f), "Elegir nivel", TitleStyle(28));

        if (MenuButton(new Rect(cx - 160f, cy - 50f, 320f, 48f), "Nivel 1 — Tutorial"))
            LoadLevel(Level1Scene);

        if (MenuButton(new Rect(cx - 160f, cy + 12f, 320f, 48f), "Nivel 2 — Casa (preliminar)"))
            LoadLevel(Level2Scene);

        if (MenuButton(new Rect(cx - 160f, cy + 80f, 320f, 40f), "Atrás"))
            phase = Phase.MainMenu;
        GUI.color = Color.white;
    }

    static void LoadLevel(string scene)
    {
        Time.timeScale = 1f;
        if (Application.CanStreamedLevelBeLoaded(scene))
            SceneManager.LoadScene(scene);
        else
            Debug.LogError($"[Redline] Scene not in Build Settings: {scene}");
    }

    bool MenuButton(Rect r, string label)
    {
        var style = new GUIStyle(GUI.skin.button)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        GUI.color = new Color(0.12f, 0.1f, 0.08f, 0.92f);
        GUI.DrawTexture(r, whiteTex);
        GUI.color = Ember;
        GUI.DrawTexture(new Rect(r.x, r.y, 4f, r.height), whiteTex);
        GUI.color = Cream;
        return GUI.Button(r, label, style);
    }

    static GUIStyle TitleStyle(int size) => new GUIStyle(GUI.skin.label)
    {
        fontSize = size,
        fontStyle = FontStyle.Bold,
        alignment = TextAnchor.MiddleCenter,
        wordWrap = true
    };

    /// <summary>Return to boot/main menu from pause or end screens.</summary>
    public static void GoToMainMenu()
    {
        Time.timeScale = 1f;
        if (Application.CanStreamedLevelBeLoaded(SceneName))
            SceneManager.LoadScene(SceneName);
        else
            Debug.LogError("[Redline] MainMenu scene missing from Build Settings.");
    }
}
