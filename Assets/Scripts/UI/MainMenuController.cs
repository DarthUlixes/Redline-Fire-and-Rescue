using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Boot title → main menu → level select. Spanish UI. First scene in Build Settings.
/// Backdrop: quiet procedural fire-station diorama + pixel title logo.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    public const string SceneName = "MainMenu";
    public const string Level1Scene = "Level1_Tutorial";
    public const string Level2Scene = "Level2_House";

    enum Phase
    {
        BootTitle,
        MainMenu,
        LevelSelect
    }

    Phase phase = Phase.BootTitle;
    float blink;
    Texture2D whiteTex;
    Texture2D titleLogo;

    static readonly Color Ember = new Color(0.95f, 0.55f, 0.18f, 1f);
    static readonly Color Cream = new Color(0.94f, 0.91f, 0.86f, 1f);

    void Awake()
    {
        Time.timeScale = 1f;
        whiteTex = Texture2D.whiteTexture;
        titleLogo = Resources.Load<Texture2D>("UI/redline-title-logo");
        if (titleLogo != null)
            titleLogo.filterMode = FilterMode.Point;
        MainMenuStationBackdrop.Ensure();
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
        DrawUiShade();

        float left = Mathf.Max(36f, Screen.width * 0.06f);
        float cy = Screen.height * 0.5f;

        switch (phase)
        {
            case Phase.BootTitle:
                DrawBoot(left, cy);
                break;
            case Phase.MainMenu:
                DrawMain(left, cy);
                break;
            case Phase.LevelSelect:
                DrawLevelSelect(left, cy);
                break;
        }
    }

    void DrawUiShade()
    {
        // Soft left column so text stays readable over the living backdrop.
        float w = Mathf.Min(Screen.width * 0.42f, 460f);
        GUI.color = new Color(0.04f, 0.05f, 0.08f, phase == Phase.BootTitle ? 0.22f : 0.36f);
        GUI.DrawTexture(new Rect(0, 0, w, Screen.height), whiteTex);
        GUI.color = Color.white;
    }

    void DrawTitleLogo(float left, float top, float maxWidth)
    {
        if (titleLogo != null)
        {
            float aspect = titleLogo.height / (float)Mathf.Max(1, titleLogo.width);
            float w = Mathf.Min(maxWidth, Screen.width * 0.42f);
            float h = w * aspect;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(left, top, w, h), titleLogo, ScaleMode.ScaleToFit, true);
            return;
        }

        // Fallback text if logo asset missing.
        var title = TitleStyle(38);
        title.alignment = TextAnchor.MiddleLeft;
        var sub = TitleStyle(16);
        sub.alignment = TextAnchor.MiddleLeft;
        GUI.color = Ember;
        GUI.Label(new Rect(left, top, 420f, 44f), "REDLINE", title);
        GUI.color = Cream;
        GUI.Label(new Rect(left, top + 44f, 420f, 24f), "Fire & Rescue", sub);
        GUI.color = Color.white;
    }

    void DrawBoot(float left, float cy)
    {
        DrawTitleLogo(left, cy - 150f, 420f);

        bool show = (Mathf.FloorToInt(blink * 2f) % 2) == 0;
        if (show)
        {
            var tip = TitleStyle(16);
            tip.alignment = TextAnchor.MiddleLeft;
            GUI.color = new Color(Cream.r, Cream.g, Cream.b, 0.95f);
            GUI.Label(new Rect(left, cy + 60f, 420f, 28f), "Toca cualquier tecla para empezar", tip);
        }
        GUI.color = Color.white;
    }

    void DrawMain(float left, float cy)
    {
        DrawTitleLogo(left, cy - 190f, 400f);

        if (MenuButton(new Rect(left, cy - 10f, 280f, 48f), "Jugar"))
            phase = Phase.LevelSelect;

        if (MenuButton(new Rect(left, cy + 54f, 280f, 44f), "Salir"))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        GUI.color = Color.white;
    }

    void DrawLevelSelect(float left, float cy)
    {
        var head = TitleStyle(28);
        head.alignment = TextAnchor.MiddleLeft;
        GUI.color = Cream;
        GUI.Label(new Rect(left, cy - 140f, 420f, 36f), "Elegir nivel", head);

        if (MenuButton(new Rect(left, cy - 60f, 320f, 48f), "Nivel 1 — Tutorial"))
            LoadLevel(Level1Scene);

        if (MenuButton(new Rect(left, cy + 2f, 320f, 48f), "Nivel 2 — Casa (preliminar)"))
            LoadLevel(Level2Scene);

        if (MenuButton(new Rect(left, cy + 70f, 320f, 40f), "Atrás"))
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
        GUI.color = new Color(0.10f, 0.12f, 0.22f, 0.92f);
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

    public static void GoToMainMenu()
    {
        Time.timeScale = 1f;
        if (Application.CanStreamedLevelBeLoaded(SceneName))
            SceneManager.LoadScene(SceneName);
        else
            Debug.LogError("[Redline] MainMenu scene missing from Build Settings.");
    }
}
