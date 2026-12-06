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
    public const string Level4Scene = "Level4_SecretCity";
    public const string Level4DisplayName = Level4CityBuilder.DisplayName; // La Balada de Beatriz
    const int SecretTitleClicksNeeded = 10;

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
    int levelSelectTitleClicks;
    int secretClickFrame = -1;
    bool loggedLevelSelectUnlock;
    int mainMenuFocus;
    int levelSelectFocus;

    void Awake()
    {
        Time.timeScale = 1f;
        titleLogo = RedlineMenuTitleArt.Logo;
        // Do NOT clear / write unlock here — never wipe on boot.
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
        // Esc / Circle returns; Options = Enter; Cross confirms menus (in OnGUI focus).
        bool padBack = RedlineGamepad.PauseDown();

        // Esc / Circle returns from buttons to title gate — don't treat those as advance.
        if (phase == Phase.BootTitle &&
            ((Input.anyKeyDown && !Input.GetKeyDown(KeyCode.Escape)) ||
             RedlineGamepad.EnterDown() || RedlineGamepad.CrossDown()) &&
            !padBack)
            phase = Phase.MainMenu;
        else if (phase == Phase.MainMenu && (Input.GetKeyDown(KeyCode.Escape) || padBack))
            phase = Phase.BootTitle;
        else if (phase == Phase.LevelSelect && (Input.GetKeyDown(KeyCode.Escape) || padBack))
        {
            phase = Phase.MainMenu;
            loggedLevelSelectUnlock = false;
        }

        SyncBackdropBlur();
    }

    void SyncBackdropBlur()
    {
        // Real Gaussian blur of the station behind buttons — sharp on title gate / splash / credits.
        bool blur = (phase == Phase.MainMenu || phase == Phase.LevelSelect) &&
                    !BootSplashSequence.IsActive &&
                    !CreditsSequence.IsActive;
        MenuBackdropBlur.SetActive(blur);
    }

    void OnGUI()
    {
        GUI.depth = -100;

        // Boot splash / credits overlays own the screen.
        if (BootSplashSequence.IsActive || CreditsSequence.IsActive)
            return;

        if (phase == Phase.BootSplash)
            return;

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

        RedlineMenuFocus.BeginGroup(3, ref mainMenuFocus);
        if (MenuButton(new Rect(left, cy - 10f, 280f, 48f), "Jugar", 0))
        {
            loggedLevelSelectUnlock = false;
            levelSelectTitleClicks = 0;
            secretClickFrame = -1;
            levelSelectFocus = 0;
            phase = Phase.LevelSelect;
        }

        if (MenuButton(new Rect(left, cy + 50f, 280f, 44f), "Créditos", 1))
            OpenCreditsFromMenu();

        if (MenuButton(new Rect(left, cy + 106f, 280f, 44f), "Salir", 2))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        RedlineMenuFocus.EndGroup();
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
        // Session-only: hidden until exactly 10 header MouseUps; resets every Play/exe restart.
        bool secretCityUnlocked = SecretCityUnlock.IsUnlocked();

        if (!loggedLevelSelectUnlock)
        {
            loggedLevelSelectUnlock = true;
            Debug.Log("[Redline] LevelSelect open — " + SecretCityUnlock.DebugSnapshot());
        }

        const float levelBtnW = 320f;
        var titleRect = new Rect(left, cy - 140f, 420f, 36f);
        RedlineUiCards.DrawSectionHeader(titleRect, "Elegir nivel", 22);

        // Count only MouseUp on the header (not GUI.Button — avoids IMGUI false positives).
        if (!secretCityUnlocked &&
            Event.current.type == EventType.MouseUp &&
            Event.current.button == 0 &&
            titleRect.Contains(Event.current.mousePosition) &&
            Time.frameCount != secretClickFrame)
        {
            secretClickFrame = Time.frameCount;
            levelSelectTitleClicks++;
            Event.current.Use();
            Debug.Log($"[Redline] RFR-57 Elegir nivel click {levelSelectTitleClicks}/{SecretTitleClicksNeeded}");
            if (levelSelectTitleClicks >= SecretTitleClicksNeeded)
            {
                SecretCityUnlock.Unlock();
                secretCityUnlocked = true;
                levelSelectTitleClicks = 0;
                Debug.Log("[Redline] LevelSelect after Unlock — " + SecretCityUnlock.DebugSnapshot());
            }
        }

        int levelCount = secretCityUnlocked ? 5 : 4; // 3 levels + optional Balada + Atrás
        RedlineMenuFocus.BeginGroup(levelCount, ref levelSelectFocus);

        float y = cy - 80f;
        int idx = 0;
        if (MenuButton(new Rect(left, y, levelBtnW, 44f), "Nivel 1 — Tutorial", idx++))
            LoadLevel(Level1Scene);
        y += 54f;

        if (MenuButton(new Rect(left, y, levelBtnW, 44f), "Nivel 2 — Casa habitación", idx++))
            LoadLevel(Level2Scene);
        y += 54f;

        if (MenuButton(new Rect(left, y, levelBtnW, 44f), "Nivel 3 — Fábrica", idx++))
            LoadLevel(Level3Scene);
        y += 54f;

        if (secretCityUnlocked)
        {
            if (MenuButton(new Rect(left, y, levelBtnW, 44f), Level4DisplayName, idx++))
                LoadLevel(Level4Scene);
            y += 54f;
        }

        if (MenuButton(new Rect(left, y, levelBtnW, 40f), "Atrás", idx))
            phase = Phase.MainMenu;
        RedlineMenuFocus.EndGroup();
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

    bool MenuButton(Rect r, string label, int focusIndex = -1)
    {
        var style = new GUIStyle(GUI.skin.button)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        if (focusIndex >= 0 && RedlineMenuFocus.IsFocused(focusIndex))
            RedlineMenuFocus.DrawFocusFrame(r);
        bool mouse = RedlineUiCards.Button(r, label, style, accentLeft: true);
        bool pad = focusIndex >= 0 && RedlineMenuFocus.Activated(focusIndex);
        if (pad) MenuUiSfx.PlaySelect();
        return mouse || pad;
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
