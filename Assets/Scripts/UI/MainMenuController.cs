using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Boot splash → boot title → main menu → level select. Spanish UI. First scene in Build Settings.
/// Procedural pixel title logo; boot prompt on bottom grass with no dark card.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    public const string SceneName = "MainMenu";
    public const string Level1Scene = "Level1_Tutorial";
    public const string Level2Scene = "Level2_House";
    public const string Level3Scene = "Level3_Factory";

    enum Phase
    {
        BootSplash,
        BootTitle,
        MainMenu,
        LevelSelect
    }

    Phase phase = Phase.BootSplash;
    float blink;
    Texture2D titleLogo;
    Texture2D whiteTex;

    void Awake()
    {
        Time.timeScale = 1f;
        whiteTex = Texture2D.whiteTexture;
        titleLogo = RedlineMenuTitleArt.Logo;
        // Backdrop, garden BGM, and menu UI wait until splash A+B finishes.
        BootSplashSequence.Begin(OnBootSplashFinished);
    }

    void OnBootSplashFinished()
    {
        if (this == null) return;
        phase = Phase.BootTitle;
        MainMenuStationBackdrop.Ensure().ArmAmbientEvents();
        MainMenuBgm.Ensure();
    }

    void OnDestroy()
    {
        MainMenuBgm.StopNow();
    }

    void Update()
    {
        blink += Time.unscaledDeltaTime;
        // Esc returns from buttons to title gate — don't treat Esc as "any key" advance.
        if (phase == Phase.BootTitle && Input.anyKeyDown && !Input.GetKeyDown(KeyCode.Escape))
            phase = Phase.MainMenu;
        else if (phase == Phase.MainMenu && Input.GetKeyDown(KeyCode.Escape))
            phase = Phase.BootTitle;
        else if (phase == Phase.LevelSelect && Input.GetKeyDown(KeyCode.Escape))
            phase = Phase.MainMenu;
    }

    void OnGUI()
    {
        GUI.depth = -100;

        // Boot splash / credits overlays own the screen.
        if (BootSplashSequence.IsActive || CreditsSequence.IsActive)
            return;

        if (phase == Phase.BootSplash)
            return;

        // Slight full-screen frost behind button screens only (not boot title).
        if (phase == Phase.MainMenu || phase == Phase.LevelSelect)
            DrawMenuFrost();

        float left = Mathf.Max(36f, Screen.width * 0.06f);
        float cy = Screen.height * 0.5f;

        switch (phase)
        {
            case Phase.BootTitle:
                DrawBoot();
                break;
            case Phase.MainMenu:
                DrawMain(left, cy);
                break;
            case Phase.LevelSelect:
                DrawLevelSelect(left, cy);
                break;
        }
    }

    /// <summary>Almost-imperceptible full-screen frost so station art stays readable.</summary>
    void DrawMenuFrost()
    {
        // Muted cool-gray veil (not bright white); ~10% stronger diffusion than prior wash.
        var full = new Rect(0, 0, Screen.width, Screen.height);
        GUI.color = new Color(0.38f, 0.41f, 0.46f, 0.062f); // soft blur body
        GUI.DrawTexture(full, whiteTex);
        GUI.color = new Color(0.52f, 0.55f, 0.60f, 0.044f); // mid frost
        GUI.DrawTexture(full, whiteTex);
        GUI.color = new Color(0.62f, 0.65f, 0.70f, 0.028f); // light haze edge
        GUI.DrawTexture(full, whiteTex);
        GUI.color = Color.white;
    }

    void DrawTitleLogo(float centerX, float top, float maxWidth)
    {
        if (titleLogo == null) return;
        float aspect = titleLogo.height / (float)Mathf.Max(1, titleLogo.width);
        float w = Mathf.Min(maxWidth, Screen.width * 0.72f);
        float h = w * aspect;
        float x = centerX - w * 0.5f;
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(x, top, w, h), titleLogo, ScaleMode.ScaleToFit, true);
    }

    void DrawBoot()
    {
        // Logo near upper-center over the station sky.
        DrawTitleLogo(Screen.width * 0.5f, Screen.height * 0.08f, Screen.width * 0.7f);

        // Prompt on bottom grass — no dark card / overlay behind it.
        bool show = (Mathf.FloorToInt(blink * 2f) % 2) == 0;
        if (show)
        {
            var tip = TitleStyle(18);
            tip.alignment = TextAnchor.MiddleCenter;
            tip.normal.textColor = Color.white;
            // Soft outline via offset draws so it reads on green césped.
            string msg = "Pulsa cualquier botón";
            float y = Screen.height - Mathf.Max(48f, Screen.height * 0.09f);
            var r = new Rect(0f, y, Screen.width, 32f);
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), msg, tip);
            GUI.Label(new Rect(r.x - 1f, r.y + 1f, r.width, r.height), msg, tip);
            GUI.color = Color.white;
            GUI.Label(r, msg, tip);
        }
        GUI.color = Color.white;
    }

    void DrawMain(float left, float cy)
    {
        DrawTitleLogo(left + 140f, cy - 200f, 320f);

        if (MenuButton(new Rect(left, cy - 10f, 280f, 48f), "Jugar"))
            phase = Phase.LevelSelect;

        if (MenuButton(new Rect(left, cy + 50f, 280f, 44f), "Créditos"))
            OpenCreditsFromMenu();

        if (MenuButton(new Rect(left, cy + 106f, 280f, 44f), "Salir"))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        GUI.color = Color.white;
    }

    void OpenCreditsFromMenu()
    {
        MainMenuBgm.StopNow();
        // Menu path always uses café jazz — never Fly Me to the Moon.
        CreditsSequence.BeginWithJazz(
            returnToMainMenu: false,
            onComplete: () =>
            {
                phase = Phase.MainMenu;
                MainMenuBgm.Ensure();
            });
    }

    void DrawLevelSelect(float left, float cy)
    {
        RedlineUiCards.DrawSectionHeader(new Rect(left, cy - 140f, 420f, 36f), "Elegir nivel", 22);

        if (MenuButton(new Rect(left, cy - 80f, 320f, 44f), "Nivel 1 — Tutorial"))
            LoadLevel(Level1Scene);

        if (MenuButton(new Rect(left, cy - 26f, 320f, 44f), "Nivel 2 — Casa habitación"))
            LoadLevel(Level2Scene);

        if (MenuButton(new Rect(left, cy + 28f, 320f, 44f), "Nivel 3 — Fábrica"))
            LoadLevel(Level3Scene);

        if (MenuButton(new Rect(left, cy + 90f, 320f, 40f), "Atrás"))
            phase = Phase.MainMenu;
        GUI.color = Color.white;
    }

    static void LoadLevel(string scene)
    {
        Time.timeScale = 1f;
        MainMenuBgm.StopNow();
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
        return RedlineUiCards.Button(r, label, style, accentLeft: true);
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
