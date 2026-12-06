using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Boot splash → boot title → main menu → level select. Spanish UI. First scene in Build Settings.
/// Procedural pixel title logo; boot prompt on bottom grass with no dark card.
/// Gamepad: stick/D-pad focus; Cross/Options confirm (handled in Update, not OnGUI).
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

        // BootTitle: any keyboard key OR any pad button 0–19 (face/shoulder/Options/Share/D-pad).
        // Stick/trigger axes alone never advance (no drift auto-skip).
        if (phase == Phase.BootTitle &&
            (Input.anyKeyDown || RedlineGamepad.AnyJoystickButtonDown()))
        {
            phase = Phase.MainMenu;
            mainMenuFocus = 0;
            RedlineMenuFocus.ClearActivate();
            // Probe pad layout once we reach the menu (names may be empty at cold boot).
            RedlineGamepad.InvalidatePadLayoutCache();
            RedlineGamepad.UsesPsDirectInputLayout();
            SyncBackdropBlur();
            return;
        }

        if (BootSplashSequence.IsActive || CreditsSequence.IsActive)
        {
            SyncBackdropBlur();
            return;
        }

        // Main menu + level select: Esc/Circle = back; Options/Cross = confirm focused.
        // Handle back BEFORE confirm so Circle never double-fires as confirm on wrong layout.
        bool escBack = Input.GetKeyDown(KeyCode.Escape);
        bool padBack = RedlineGamepad.MenuBackDown();

        if (phase == Phase.MainMenu && (escBack || padBack))
        {
            if (padBack) Debug.Log("[Redline] MainMenu pad BACK (Circle) → BootTitle");
            phase = Phase.BootTitle;
            RedlineMenuFocus.Close();
            SyncBackdropBlur();
            return;
        }

        if (phase == Phase.LevelSelect && (escBack || padBack))
        {
            if (padBack) Debug.Log("[Redline] LevelSelect pad BACK (Circle) → MainMenu");
            phase = Phase.MainMenu;
            loggedLevelSelectUnlock = false;
            RedlineMenuFocus.Close();
            SyncBackdropBlur();
            return;
        }

        if (phase == Phase.MainMenu)
        {
            RedlineMenuFocus.Tick(3, ref mainMenuFocus);
            if (RedlineMenuFocus.TakeAnyActivate(out int idx))
            {
                Debug.Log("[Redline] MainMenu pad CONFIRM focus=" + idx);
                MenuUiSfx.PlaySelect();
                ActivateMainIndex(idx);
            }
        }
        else if (phase == Phase.LevelSelect)
        {
            int levelCount = SecretCityUnlock.IsUnlocked() ? 5 : 4;
            RedlineMenuFocus.Tick(levelCount, ref levelSelectFocus);
            if (RedlineMenuFocus.TakeAnyActivate(out int idx))
            {
                Debug.Log("[Redline] LevelSelect pad CONFIRM focus=" + idx);
                MenuUiSfx.PlaySelect();
                ActivateLevelIndex(idx);
            }
        }
        else
            RedlineMenuFocus.ClearActivate();

        SyncBackdropBlur();
    }

    void ActivateMainIndex(int idx)
    {
        switch (idx)
        {
            case 0:
                loggedLevelSelectUnlock = false;
                levelSelectTitleClicks = 0;
                secretClickFrame = -1;
                levelSelectFocus = 0;
                phase = Phase.LevelSelect;
                break;
            case 1:
                OpenCreditsFromMenu();
                break;
            case 2:
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
                break;
        }
    }

    void ActivateLevelIndex(int idx)
    {
        bool secret = SecretCityUnlock.IsUnlocked();
        // 0..2 = levels; optional Balada; last = Atrás
        if (idx == 0) { LoadLevel(Level1Scene); return; }
        if (idx == 1) { LoadLevel(Level2Scene); return; }
        if (idx == 2) { LoadLevel(Level3Scene); return; }
        if (secret)
        {
            if (idx == 3) { LoadLevel(Level4Scene); return; }
            if (idx == 4) { phase = Phase.MainMenu; return; }
        }
        else if (idx == 3)
            phase = Phase.MainMenu;
    }

    void SyncBackdropBlur()
    {
        bool blur = (phase == Phase.MainMenu || phase == Phase.LevelSelect) &&
                    !BootSplashSequence.IsActive &&
                    !CreditsSequence.IsActive;
        MenuBackdropBlur.SetActive(blur);
    }

    void OnGUI()
    {
        GUI.depth = -100;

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
        DrawTitleLogo(Screen.width * 0.5f, Screen.height * 0.08f, Screen.width * 0.7f);

        bool show = (Mathf.FloorToInt(blink * 2f) % 2) == 0;
        if (show)
        {
            var tip = TitleStyle(18);
            tip.alignment = TextAnchor.MiddleCenter;
            tip.normal.textColor = Color.white;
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

        if (MenuButton(new Rect(left, cy - 10f, 280f, 48f), "Jugar", 0))
        {
            loggedLevelSelectUnlock = false;
            levelSelectTitleClicks = 0;
            secretClickFrame = -1;
            levelSelectFocus = 0;
            phase = Phase.LevelSelect;
            RedlineMenuFocus.ClearActivate();
        }

        if (MenuButton(new Rect(left, cy + 50f, 280f, 44f), "Créditos", 1))
        {
            RedlineMenuFocus.ClearActivate();
            OpenCreditsFromMenu();
        }

        if (MenuButton(new Rect(left, cy + 106f, 280f, 44f), "Salir", 2))
        {
            RedlineMenuFocus.ClearActivate();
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
        bool secretCityUnlocked = SecretCityUnlock.IsUnlocked();

        if (!loggedLevelSelectUnlock)
        {
            loggedLevelSelectUnlock = true;
            Debug.Log("[Redline] LevelSelect open — " + SecretCityUnlock.DebugSnapshot());
        }

        const float levelBtnW = 320f;
        var titleRect = new Rect(left, cy - 140f, 420f, 36f);
        RedlineUiCards.DrawSectionHeader(titleRect, "Elegir nivel", 22);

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
        GUI.color = Color.white;
    }

    static void LoadLevel(string scene)
    {
        Time.timeScale = 1f;
        MainMenuBgm.StopNow();
        RedlineMenuFocus.Close();
        RedlineGamepad.ResetMoveGates("loadLevel");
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
        // Main menu: mouse LEFT-click confirms hovered button.
        // Pad Options/Cross confirm in Update; Esc/Circle = back.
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
