using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Three full-bleed credit screens (exactly 7s each). Used after Level 3 blackout
/// and from the main-menu Créditos button. BGM loops across slides when available.
/// Esc or click skips the current slide.
/// </summary>
public class CreditsSequence : MonoBehaviour
{
    public enum BgmTrack
    {
        /// <summary>Café jazz — menu credits and Level 3 with fewer than 3 rescues.</summary>
        Jazz,
        /// <summary>Fly Me to the Moon — only Level 3 with all 3 civilians rescued.</summary>
        PerfectClearMoon
    }

    public const float SlideSeconds = 7f;
    const float FadeInSeconds = 0.55f;
    const string JazzResource = "Audio/cafe-jazz-diner";
    const string MoonResource = "Audio/fly-me-to-the-moon";

    static CreditsSequence instance;

    Texture2D[] backgrounds;
    Texture2D logo;
    AudioSource bgmSource;
    int slideIndex;
    float slideEnter;
    bool returnToMainMenu;
    System.Action onComplete;
    bool finishing;
    BgmTrack bgmTrack;

    public static bool IsActive => instance != null && !instance.finishing;

    /// <param name="bgm">Jazz for menu / partial clear; PerfectClearMoon only for L3 all-3 rescue.</param>
    /// <param name="returnToMainMenu">Load MainMenu when done (Level 3 path).</param>
    /// <param name="onComplete">Optional callback (menu path returns to Jugar screen).</param>
    public static void Begin(BgmTrack bgm, bool returnToMainMenu, System.Action onComplete = null)
    {
        if (instance != null)
        {
            Destroy(instance.gameObject);
            instance = null;
        }

        var go = new GameObject("CreditsSequence");
        var seq = go.AddComponent<CreditsSequence>();
        seq.Setup(bgm, returnToMainMenu, onComplete);
    }

    /// <summary>Menu / default path: always café jazz.</summary>
    public static void BeginWithJazz(bool returnToMainMenu, System.Action onComplete = null) =>
        Begin(BgmTrack.Jazz, returnToMainMenu, onComplete);

    void Setup(BgmTrack bgm, bool toMenu, System.Action done)
    {
        instance = this;
        bgmTrack = bgm;
        returnToMainMenu = toMenu;
        onComplete = done;
        slideIndex = 0;
        slideEnter = Time.unscaledTime;
        finishing = false;

        backgrounds = new[]
        {
            Resources.Load<Texture2D>("UI/credits-firetruck-virgilios"),
            Resources.Load<Texture2D>("UI/dante-beatriz-diner-final"),
            Resources.Load<Texture2D>("UI/credits-virgilio-dante-cafeteria")
        };
        logo = Resources.Load<Texture2D>("UI/logo-bomberos-tlajomulco");

        StartBgm();
    }

    void OnDestroy()
    {
        StopBgm();
        if (instance == this)
            instance = null;
    }

    void Update()
    {
        if (finishing) return;

        bool skip =
            Input.GetKeyDown(KeyCode.Escape) ||
            Input.GetMouseButtonDown(0) ||
            Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter) ||
            Input.GetKeyDown(KeyCode.Space);

        if (skip && Time.unscaledTime - slideEnter > 0.2f)
        {
            AdvanceSlide();
            return;
        }

        if (Time.unscaledTime - slideEnter >= SlideSeconds)
            AdvanceSlide();
    }

    void AdvanceSlide()
    {
        slideIndex++;
        if (slideIndex >= 3)
        {
            Finish();
            return;
        }
        slideEnter = Time.unscaledTime;
    }

    void Finish()
    {
        if (finishing) return;
        finishing = true;
        StopBgm();

        var cb = onComplete;
        bool toMenu = returnToMainMenu;
        instance = null;
        Destroy(gameObject);

        if (toMenu)
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(MainMenuController.SceneName))
                SceneManager.LoadScene(MainMenuController.SceneName);
            else
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        else
        {
            cb?.Invoke();
        }
    }

    void StartBgm()
    {
        string path = bgmTrack == BgmTrack.PerfectClearMoon ? MoonResource : JazzResource;
        var clip = Resources.Load<AudioClip>(path);
        if (clip == null && bgmTrack == BgmTrack.PerfectClearMoon)
        {
            Debug.LogWarning("[Redline] Missing " + MoonResource + " — falling back to jazz.");
            clip = Resources.Load<AudioClip>(JazzResource);
        }
        if (clip == null) return;

        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.playOnAwake = false;
        bgmSource.loop = true;
        bgmSource.spatialBlend = 0f;
        bgmSource.volume = bgmTrack == BgmTrack.PerfectClearMoon ? 0.78f : 0.72f;
        bgmSource.clip = clip;
        bgmSource.Play();
    }

    void StopBgm()
    {
        if (bgmSource != null && bgmSource.isPlaying)
            bgmSource.Stop();
    }

    void OnGUI()
    {
        if (finishing) return;
        GUI.depth = -200;

        float fade = Mathf.Clamp01((Time.unscaledTime - slideEnter) / FadeInSeconds);
        DrawFullBleed(slideIndex, fade);
        DrawSlideText(slideIndex, fade);

        var tip = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            alignment = TextAnchor.MiddleCenter
        };
        tip.normal.textColor = new Color(0.92f, 0.9f, 0.84f, 0.75f * fade);
        ShadowLabel(new Rect(0f, Screen.height - 40f, Screen.width, 28f),
            "Esc o clic: siguiente · Continúa sola a los 7 s", tip);
    }

    void DrawFullBleed(int index, float fade)
    {
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        var tex = backgrounds != null && index >= 0 && index < backgrounds.Length
            ? backgrounds[index]
            : null;
        if (tex == null) return;

        GUI.color = new Color(1f, 1f, 1f, fade);
        // Cover: crop to fill, keep subject readable
        float screenAspect = Screen.width / (float)Mathf.Max(1, Screen.height);
        float texAspect = tex.width / (float)Mathf.Max(1, tex.height);
        float w = Screen.width;
        float h = Screen.height;
        float x = 0f;
        float y = 0f;
        if (texAspect > screenAspect)
        {
            w = Screen.height * texAspect;
            x = (Screen.width - w) * 0.5f;
        }
        else
        {
            h = Screen.width / texAspect;
            y = (Screen.height - h) * 0.5f;
        }
        GUI.DrawTexture(new Rect(x, y, w, h), tex, ScaleMode.StretchToFill, true);
        GUI.color = Color.white;

        // Soft bottom/top vignette so cream text stays readable
        GUI.color = new Color(0f, 0f, 0f, 0.42f * fade);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height * 0.22f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0, Screen.height * 0.72f, Screen.width, Screen.height * 0.28f), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void DrawSlideText(int index, float fade)
    {
        var cream = new Color(0.96f, 0.93f, 0.86f, fade);
        var title = LabelStyle(34, FontStyle.Bold, TextAnchor.UpperCenter);
        title.normal.textColor = cream;
        var body = LabelStyle(20, FontStyle.Normal, TextAnchor.UpperCenter);
        body.normal.textColor = cream;
        var bodyBold = LabelStyle(22, FontStyle.Bold, TextAnchor.UpperCenter);
        bodyBold.normal.textColor = cream;

        float cx = Screen.width * 0.5f;
        float midY = Screen.height * 0.38f;

        switch (index)
        {
            case 0:
            {
                ShadowLabel(new Rect(0, Screen.height * 0.08f, Screen.width, 44f), "CRÉDITOS", title);
                float y = Screen.height * 0.18f;
                ShadowLabel(new Rect(40f, y, Screen.width - 80f, 32f),
                    "Materia: Creación de Videojuegos", bodyBold);
                y += 36f;
                ShadowLabel(new Rect(40f, y, Screen.width - 80f, 32f),
                    "Carrera: IDGS", bodyBold);
                y += 40f;
                ShadowLabel(new Rect(40f, y, Screen.width - 80f, 32f),
                    "Colaboración con Bomberos Tlajomulco", body);

                if (logo != null)
                {
                    float logoH = Mathf.Clamp(Screen.height * 0.14f, 64f, 110f);
                    float aspect = logo.width / (float)Mathf.Max(1, logo.height);
                    float logoW = logoH * aspect;
                    // Bottom-left — keep truck / neon on the right clear
                    float lx = Mathf.Max(24f, Screen.width * 0.04f);
                    float ly = Screen.height - logoH - Mathf.Max(48f, Screen.height * 0.08f);
                    GUI.color = new Color(1f, 1f, 1f, fade);
                    GUI.DrawTexture(new Rect(lx, ly, logoW, logoH), logo, ScaleMode.ScaleToFit, true);
                    GUI.color = Color.white;
                }
                break;
            }
            case 1:
            {
                ShadowLabel(new Rect(40f, midY - 28f, Screen.width - 80f, 36f),
                    "Líder de desarrollo: Dead Line Jesus", bodyBold);
                ShadowLabel(new Rect(40f, midY + 24f, Screen.width - 80f, 36f),
                    "Programadores: Gero y Jorge", bodyBold);
                break;
            }
            default:
            {
                var thanks = LabelStyle(26, FontStyle.Bold, TextAnchor.MiddleCenter);
                thanks.normal.textColor = cream;
                thanks.wordWrap = true;
                ShadowLabel(new Rect(48f, midY - 20f, Screen.width - 96f, 80f),
                    "Y gracias a ti, jugador, por jugar", thanks);
                break;
            }
        }
    }

    static GUIStyle LabelStyle(int size, FontStyle style, TextAnchor align) =>
        new GUIStyle(GUI.skin.label)
        {
            fontSize = size,
            fontStyle = style,
            alignment = align,
            wordWrap = true
        };

    static void ShadowLabel(Rect r, string text, GUIStyle style)
    {
        Color prev = GUI.color;
        Color c = style.normal.textColor;
        GUI.color = new Color(0f, 0f, 0f, c.a * 0.85f);
        GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, style);
        GUI.Label(new Rect(r.x - 1f, r.y + 1f, r.width, r.height), text, style);
        GUI.color = prev;
        var restore = style.normal.textColor;
        style.normal.textColor = c;
        GUI.Label(r, text, style);
        style.normal.textColor = restore;
    }
}
