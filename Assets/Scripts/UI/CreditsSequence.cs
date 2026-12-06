using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Three credit screens (default 7s each), black split layout: text one side, image the other
/// (sides alternate each slide). Used after Level 3 blackout and from main-menu Créditos.
/// PerfectClearMoon (Fly Me) runs a fixed 25s total (~8.33s × 3). BGM seeks to
/// MoonStartSeconds and StopBgm truncates when the end-sequence timer finishes.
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
    /// <summary>PerfectClearMoon total runtime across all slides.</summary>
    public const float MoonTotalSeconds = 25f;
    /// <summary>Offset into the definitive Fly Me clip (Resources Audio/fly-me-to-the-moon).</summary>
    public const float MoonStartSeconds = 24f;
    const int SlideCount = 3;
    const float FadeInSeconds = 0.55f;
    const string JazzResource = "Audio/cafe-jazz-diner";
    const string MoonResource = "Audio/fly-me-to-the-moon";

    static CreditsSequence instance;
    /// <summary>Optional early Fly Me AudioSource started during L3 blackout (1s before slides).</summary>
    static AudioSource earlyBgmSource;
    static BgmTrack earlyBgmTrack;

    Texture2D[] backgrounds;
    Texture2D logo;
    AudioSource bgmSource;
    int slideIndex;
    float slideEnter;
    float slideDuration = SlideSeconds;
    bool returnToMainMenu;
    System.Action onComplete;
    bool finishing;
    BgmTrack bgmTrack;

    public static bool IsActive => instance != null && !instance.finishing;

    /// <summary>
    /// Start PerfectClearMoon BGM before credit slides (e.g. last second of L3 blackout).
    /// Begin() adopts this source without restarting from 0.
    /// </summary>
    public static void PrestartBgm(BgmTrack bgm)
    {
        if (bgm != BgmTrack.PerfectClearMoon) return;
        if (earlyBgmSource != null && earlyBgmSource.isPlaying && earlyBgmTrack == bgm)
            return;
        if (instance != null) return; // full sequence already owns playback

        StopEarlyBgm();
        EnsureCreditsAudioListener();

        var clip = Resources.Load<AudioClip>(MoonResource);
        if (clip == null)
        {
            Debug.LogWarning("[Redline] PrestartBgm missing " + MoonResource);
            return;
        }

        var go = new GameObject("CreditsBgmEarly");
        Object.DontDestroyOnLoad(go);
        earlyBgmSource = go.AddComponent<AudioSource>();
        earlyBgmTrack = bgm;
        earlyBgmSource.playOnAwake = false;
        // No loop: play from MoonStartSeconds until StopBgm (end-sequence timer / Finish).
        earlyBgmSource.loop = false;
        earlyBgmSource.mute = false;
        earlyBgmSource.spatialBlend = 0f;
        earlyBgmSource.ignoreListenerPause = true;
        earlyBgmSource.priority = 0;
        earlyBgmSource.volume = 1f;
        earlyBgmSource.clip = clip;
        earlyBgmSource.Play();
        SeekMoonStart(earlyBgmSource, clip);
        Debug.Log(
            "[Redline] Credits BGM early start → PerfectClearMoon @ " +
            earlyBgmSource.time.ToString("0.00") + "s");
    }

    /// <summary>Seek after Play() so the Windows player keeps the offset (set-before-Play can reset).</summary>
    static void SeekMoonStart(AudioSource source, AudioClip clip)
    {
        if (source == null || clip == null) return;
        float t = MoonStartSeconds;
        if (clip.length > 0.05f)
            t = Mathf.Clamp(t, 0f, Mathf.Max(0f, clip.length - 0.05f));
        source.time = t;
    }

    static void StopEarlyBgm()
    {
        if (earlyBgmSource == null) return;
        var go = earlyBgmSource.gameObject;
        earlyBgmSource.Stop();
        earlyBgmSource = null;
        if (go != null)
            Object.Destroy(go);
    }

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
        slideDuration = SlideSeconds;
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

        if (Time.unscaledTime - slideEnter >= slideDuration)
            AdvanceSlide();
    }

    void AdvanceSlide()
    {
        slideIndex++;
        if (slideIndex >= SlideCount)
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

        if (returnToMainMenu)
        {
            // Keep opaque black through scene unload — never let Level 3 peek before MainMenu.
            Time.timeScale = 1f;
            DontDestroyOnLoad(gameObject);
            StartCoroutine(LoadMenuUnderBlackCover());
            return;
        }

        var cb = onComplete;
        instance = null;
        Destroy(gameObject);
        cb?.Invoke();
    }

    IEnumerator LoadMenuUnderBlackCover()
    {
        // Paint one black frame before unload starts.
        yield return null;

        string scene = Application.CanStreamedLevelBeLoaded(MainMenuController.SceneName)
            ? MainMenuController.SceneName
            : SceneManager.GetActiveScene().name;

        var op = SceneManager.LoadSceneAsync(scene);
        if (op != null)
        {
            while (!op.isDone)
                yield return null;
        }
        else
        {
            SceneManager.LoadScene(scene);
            yield return null;
        }

        instance = null;
        Destroy(gameObject);
    }

    void StartBgm()
    {
        // Clear radio / fire loops must not sit on top of credits music.
        GameplaySfx.SilenceForCredits();
        AudioListener.pause = false;
        AudioListener.volume = 1f;
        EnsureCreditsAudioListener();

        bool moon = bgmTrack == BgmTrack.PerfectClearMoon;
        slideDuration = moon ? MoonTotalSeconds / SlideCount : SlideSeconds;

        // Adopt early Fly Me start (1s before slides) without restarting from 0.
        if (moon && earlyBgmSource != null && earlyBgmTrack == BgmTrack.PerfectClearMoon)
        {
            bgmSource = earlyBgmSource;
            earlyBgmSource = null;
            bgmSource.transform.SetParent(transform, false);
            bgmSource.gameObject.name = "CreditsBgm";
            Debug.Log(
                "[Redline] Credits BGM → PerfectClearMoon (adopted early) " +
                "time=" + bgmSource.time.ToString("0.00") + "s" +
                " slide=" + slideDuration.ToString("0.00") + "s×" + SlideCount);
            return;
        }
        StopEarlyBgm();

        string path = moon ? MoonResource : JazzResource;
        var clip = Resources.Load<AudioClip>(path);
        if (clip == null && moon)
        {
            Debug.LogWarning("[Redline] Missing " + MoonResource + " — falling back to jazz.");
            clip = Resources.Load<AudioClip>(JazzResource);
            if (clip != null)
            {
                bgmTrack = BgmTrack.Jazz;
                moon = false;
                slideDuration = SlideSeconds;
            }
        }
        if (clip == null)
        {
            Debug.LogError("[Redline] Credits BGM missing for track " + bgmTrack + " at Resources/" + path);
            return;
        }

        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.playOnAwake = false;
        // Jazz loops for the 7s×3 trio. Fly Me: seek to 24s, no loop; StopBgm cuts on timer.
        bgmSource.loop = !moon;
        bgmSource.mute = false;
        bgmSource.spatialBlend = 0f;
        bgmSource.ignoreListenerPause = true;
        bgmSource.priority = 0;
        // Perfect clear (Fly Me) needs to cut through; jazz slightly quieter.
        bgmSource.volume = moon ? 1f : 0.72f;
        bgmSource.clip = clip;
        bgmSource.Play();
        if (moon)
            SeekMoonStart(bgmSource, clip);
        Debug.Log(
            "[Redline] Credits BGM → " + bgmTrack +
            " clip=" + clip.name +
            " len=" + clip.length.ToString("0.00") + "s" +
            (moon ? " start@" + bgmSource.time.ToString("0.00") + "s" : "") +
            " slide=" + slideDuration.ToString("0.00") + "s×" + SlideCount +
            " total=" + (slideDuration * SlideCount).ToString("0.00") + "s" +
            " playing=" + bgmSource.isPlaying);
    }

    static void EnsureCreditsAudioListener()
    {
        if (Object.FindObjectOfType<AudioListener>() != null) return;
        var cam = Camera.main;
        if (cam != null)
            cam.gameObject.AddComponent<AudioListener>();
        else
        {
            var go = new GameObject("CreditsAudioListener");
            go.AddComponent<AudioListener>();
        }
    }

    void StopBgm()
    {
        StopEarlyBgm();
        if (bgmSource != null)
            bgmSource.Stop();
    }

    void OnGUI()
    {
        GUI.depth = -200;

        // Full black canvas — also while finishing so the level never flashes under the load.
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (finishing) return;

        float fade = Mathf.Clamp01((Time.unscaledTime - slideEnter) / FadeInSeconds);

        float pad = Mathf.Max(12f, Screen.width * 0.015f);
        float midGap = Mathf.Max(10f, Screen.width * 0.012f);
        // Text column slightly wider so long legal names wrap cleanly.
        float usable = Screen.width - pad * 2f - midGap;
        float textW = usable * 0.56f;
        float imageW = usable - textW;
        float panelH = Screen.height - pad * 2f;
        float panelY = pad;

        // Slide 0,2: text left / image right. Slide 1: swapped.
        bool textOnLeft = (slideIndex % 2) == 0;
        float textX = textOnLeft ? pad : pad + imageW + midGap;
        float imageX = textOnLeft ? pad + textW + midGap : pad;
        var textRect = new Rect(textX, panelY, textW, panelH);
        var imageRect = new Rect(imageX, panelY, imageW, panelH);

        DrawContainedImage(slideIndex, imageRect, fade);
        DrawSlideText(slideIndex, textRect, fade);

        var tip = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            alignment = TextAnchor.MiddleCenter
        };
        tip.normal.textColor = new Color(0.75f, 0.78f, 0.82f, 0.7f * fade);
        GUI.Label(new Rect(0f, Screen.height - 36f, Screen.width, 24f), "Esc o clic: siguiente", tip);
    }

    void DrawContainedImage(int index, Rect panel, float fade)
    {
        var tex = backgrounds != null && index >= 0 && index < backgrounds.Length
            ? backgrounds[index]
            : null;
        if (tex == null) return;

        float aspect = tex.width / (float)Mathf.Max(1, tex.height);
        float maxW = panel.width;
        float maxH = panel.height;
        float w = maxW;
        float h = w / aspect;
        if (h > maxH)
        {
            h = maxH;
            w = h * aspect;
        }
        float x = panel.x + (panel.width - w) * 0.5f;
        float y = panel.y + (panel.height - h) * 0.5f;

        GUI.color = new Color(1f, 1f, 1f, fade);
        GUI.DrawTexture(new Rect(x, y, w, h), tex, ScaleMode.ScaleToFit, true);
        GUI.color = Color.white;
    }

    void DrawSlideText(int index, Rect panel, float fade)
    {
        var cream = new Color(0.96f, 0.93f, 0.86f, fade);
        var title = LabelStyle(32, FontStyle.Bold, TextAnchor.UpperLeft);
        title.normal.textColor = cream;
        var body = LabelStyle(18, FontStyle.Normal, TextAnchor.UpperLeft);
        body.normal.textColor = cream;
        var bodyBold = LabelStyle(20, FontStyle.Bold, TextAnchor.UpperLeft);
        bodyBold.normal.textColor = cream;

        float inset = Mathf.Max(8f, panel.width * 0.03f);
        float x = panel.x + inset;
        float w = panel.width - inset * 2f;
        float y = panel.y + panel.height * 0.18f;

        switch (index)
        {
            case 0:
            {
                ShadowLabel(new Rect(x, y, w, 40f), "CRÉDITOS", title);
                y += 52f;
                ShadowLabel(new Rect(x, y, w, 30f), "Materia: Creación de Videojuegos", bodyBold);
                y += 34f;
                ShadowLabel(new Rect(x, y, w, 30f), "Carrera: IDGS", bodyBold);
                y += 38f;
                ShadowLabel(new Rect(x, y, w, 48f), "Colaboración con Bomberos Tlajomulco", body);

                if (logo != null)
                {
                    float logoH = Mathf.Clamp(panel.height * 0.16f, 56f, 100f);
                    float aspect = logo.width / (float)Mathf.Max(1, logo.height);
                    float logoW = Mathf.Min(logoH * aspect, w);
                    float lx = x;
                    float ly = panel.yMax - logoH - inset - 28f;
                    GUI.color = new Color(1f, 1f, 1f, fade);
                    GUI.DrawTexture(new Rect(lx, ly, logoW, logoH), logo, ScaleMode.ScaleToFit, true);
                    GUI.color = Color.white;
                }
                break;
            }
            case 1:
            {
                const string LineLeader =
                    "Líder de desarrollo: Jesus Antonio Uribe Maravel";
                const string LineProgrammers =
                    "Programadores: Luis Geronimo Fernandez Alonso y Jorge Alonso Romo De Vivar Rosas";

                // Fit font so both wrapped lines fully fit in the text panel.
                float maxBlock = panel.height * 0.7f;
                int fontSize = FitWrappedFontSize(
                    new[] { LineLeader, LineProgrammers }, w, maxBlock, 20, 12, FontStyle.Bold);

                var teamStyle = LabelStyle(fontSize, FontStyle.Bold, TextAnchor.UpperLeft);
                teamStyle.normal.textColor = cream;
                teamStyle.wordWrap = true;
                teamStyle.clipping = TextClipping.Overflow;

                float h1 = teamStyle.CalcHeight(new GUIContent(LineLeader), w);
                float h2 = teamStyle.CalcHeight(new GUIContent(LineProgrammers), w);
                float gap = Mathf.Max(14f, fontSize * 0.7f);
                float blockH = h1 + gap + h2;
                y = panel.y + Mathf.Max(panel.height * 0.12f, (panel.height - blockH) * 0.35f);

                ShadowLabel(new Rect(x, y, w, h1 + 4f), LineLeader, teamStyle);
                y += h1 + gap;
                ShadowLabel(new Rect(x, y, w, h2 + 4f), LineProgrammers, teamStyle);
                break;
            }
            default:
            {
                var thanks = LabelStyle(24, FontStyle.Bold, TextAnchor.MiddleLeft);
                thanks.normal.textColor = cream;
                thanks.wordWrap = true;
                float ty = panel.y + panel.height * 0.35f;
                ShadowLabel(new Rect(x, ty, w, 90f), "Y gracias a ti, jugador, por jugar", thanks);
                break;
            }
        }
    }

    /// <summary>
    /// Shrink font until all wrapped lines fit inside maxHeight (OnGUI stand-in for UI bestFit).
    /// </summary>
    static int FitWrappedFontSize(
        string[] lines, float width, float maxHeight, int maxSize, int minSize, FontStyle style)
    {
        for (int size = maxSize; size >= minSize; size--)
        {
            var s = LabelStyle(size, style, TextAnchor.UpperLeft);
            float total = 0f;
            for (int i = 0; i < lines.Length; i++)
            {
                total += s.CalcHeight(new GUIContent(lines[i]), width);
                if (i + 1 < lines.Length)
                    total += Mathf.Max(12f, size * 0.65f);
            }
            if (total <= maxHeight)
                return size;
        }
        return minSize;
    }

    static GUIStyle LabelStyle(int size, FontStyle style, TextAnchor align) =>
        new GUIStyle(GUI.skin.label)
        {
            fontSize = size,
            fontStyle = style,
            alignment = align,
            wordWrap = true,
            clipping = TextClipping.Overflow,
            richText = false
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
