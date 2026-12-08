using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Four credit screens in ROR-IT style (charcoal, red accents, white text).
/// Used after Level 3 blackout and from main-menu Créditos.
/// PerfectClearMoon (Fly Me) seeks to MoonStartSeconds and StopBgm truncates
/// when the end-sequence timer finishes. Skip: Enter / Cross / Options (Esc also).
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
    /// <summary>PerfectClearMoon total runtime across all slides (~8s × 4).</summary>
    public const float MoonTotalSeconds = 32f;
    /// <summary>Offset into the definitive Fly Me clip (Resources Audio/fly-me-to-the-moon).</summary>
    public const float MoonStartSeconds = 24f;
    const int SlideCount = 4;
    const float FadeInSeconds = 0.55f;
    const string JazzResource = "Audio/cafe-jazz-diner";
    const string MoonResource = "Audio/fly-me-to-the-moon";

    /// <summary>
    /// Editable: no professor name found in repo/docs/splash/manual.
    /// Replace with the real name when known.
    /// </summary>
    public const string ProfessorCredit = "Docente del curso";

    /// <summary>Editable release label when PlayerSettings has no date field.</summary>
    public const string CreditsReleaseDate = "Diciembre 2026";

    const string CourseName = "Creación de Videojuegos";
    const string CampusName = "UTZMG";
    const string CareerName = "IDGS";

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
    string cachedVersion;
    int cachedCampaignLevels;
    int cachedSecretLevels;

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
        if (instance != null) return;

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

    /// <summary>Seek after Play() so the Windows player keeps the offset.</summary>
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
        cachedVersion = Application.version;
        CountBuildLevels(out cachedCampaignLevels, out cachedSecretLevels);

        backgrounds = new[]
        {
            Resources.Load<Texture2D>("UI/credits-firetruck-virgilios"),
            Resources.Load<Texture2D>("UI/dante-beatriz-diner-final"),
            Resources.Load<Texture2D>("UI/credits-virgilio-dante-cafeteria")
        };
        logo = Resources.Load<Texture2D>("UI/logo-bomberos-tlajomulco");

        StartBgm();
    }

    static void CountBuildLevels(out int campaign, out int secret)
    {
        campaign = 0;
        secret = 0;
        int total = SceneManager.sceneCountInBuildSettings;
        for (int i = 0; i < total; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            if (string.IsNullOrEmpty(path)) continue;
            string name = Path.GetFileNameWithoutExtension(path);
            if (name.StartsWith("Level4"))
                secret++;
            else if (name.StartsWith("Level"))
                campaign++;
        }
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

        // Enter / Cross / Options (and Esc). DialogueConfirmDown covers Enter, Space, Cross, Options.
        bool skip =
            Input.GetKeyDown(KeyCode.Escape) ||
            RedlineGamepad.DialogueConfirmDown();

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
        GameplaySfx.SilenceForCredits();
        AudioListener.pause = false;
        AudioListener.volume = 1f;
        EnsureCreditsAudioListener();

        bool moon = bgmTrack == BgmTrack.PerfectClearMoon;
        slideDuration = moon ? MoonTotalSeconds / SlideCount : SlideSeconds;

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
        bgmSource.loop = !moon;
        bgmSource.mute = false;
        bgmSource.spatialBlend = 0f;
        bgmSource.ignoreListenerPause = true;
        bgmSource.priority = 0;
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

        // Charcoal full-bleed (ROR-IT) — also while finishing so the level never flashes.
        Color panel = RedlineUiCards.PanelDark;
        GUI.color = new Color(panel.r, panel.g, panel.b, 1f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (finishing) return;

        float fade = Mathf.Clamp01((Time.unscaledTime - slideEnter) / FadeInSeconds);

        float pad = Mathf.Max(14f, Screen.width * 0.02f);
        float midGap = Mathf.Max(10f, Screen.width * 0.012f);
        float usable = Screen.width - pad * 2f - midGap;
        float panelH = Screen.height - pad * 2f - 28f;
        float panelY = pad;

        // Music slide is dense — full width. Others keep image column.
        bool fullText = slideIndex == 1;
        float textW = fullText ? usable + midGap : usable * 0.58f;
        float imageW = fullText ? 0f : usable - textW;
        bool textOnLeft = (slideIndex % 2) == 0 || fullText;
        float textX = textOnLeft ? pad : pad + imageW + midGap;
        float imageX = textOnLeft ? pad + textW + midGap : pad;
        var textRect = new Rect(textX, panelY, textW, panelH);
        var imageRect = new Rect(imageX, panelY, imageW, panelH);

        // Red accent bar under top edge.
        Color accent = RedlineUiCards.Accent;
        GUI.color = new Color(accent.r, accent.g, accent.b, 0.95f * fade);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, 3f), Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (!fullText)
            DrawContainedImage(slideIndex, imageRect, fade);
        DrawSlideText(slideIndex, textRect, fade);

        var tip = LabelStyle(13, FontStyle.Normal, TextAnchor.MiddleCenter);
        tip.normal.textColor = WithAlpha(RedlineUiCards.MutedText, 0.85f * fade);
        GUI.Label(
            new Rect(0f, Screen.height - 32f, Screen.width, 22f),
            "Enter / Cross / Options: siguiente",
            tip);
    }

    void DrawContainedImage(int index, Rect panel, float fade)
    {
        if (panel.width < 8f) return;
        Texture2D tex = null;
        if (backgrounds != null && backgrounds.Length > 0)
        {
            // 3 art assets for 4 slides — cycle; slide 2 (thanks) prefers logo area via image 1.
            int artIndex = index == 2 ? 1 : (index == 3 ? 2 : Mathf.Clamp(index, 0, backgrounds.Length - 1));
            if (artIndex >= 0 && artIndex < backgrounds.Length)
                tex = backgrounds[artIndex];
        }
        if (tex == null) return;

        float aspect = tex.width / (float)Mathf.Max(1, tex.height);
        float maxW = panel.width;
        float maxH = panel.height * 0.92f;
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
        Color white = WithAlpha(Color.white, fade);
        Color accent = WithAlpha(RedlineUiCards.Accent, fade);
        Color muted = WithAlpha(RedlineUiCards.MutedText, fade);

        var title = LabelStyle(28, FontStyle.Bold, TextAnchor.UpperLeft);
        title.normal.textColor = accent;
        var body = LabelStyle(15, FontStyle.Normal, TextAnchor.UpperLeft);
        body.normal.textColor = white;
        var bodyBold = LabelStyle(16, FontStyle.Bold, TextAnchor.UpperLeft);
        bodyBold.normal.textColor = white;
        var small = LabelStyle(12, FontStyle.Normal, TextAnchor.UpperLeft);
        small.normal.textColor = white;
        var smallMuted = LabelStyle(11, FontStyle.Normal, TextAnchor.UpperLeft);
        smallMuted.normal.textColor = muted;

        float inset = Mathf.Max(10f, panel.width * 0.03f);
        float x = panel.x + inset;
        float w = panel.width - inset * 2f;
        float y = panel.y + Mathf.Max(10f, panel.height * 0.06f);

        switch (index)
        {
            case 0: // Equipo y roles
            {
                ShadowLabel(new Rect(x, y, w, 36f), "EQUIPO Y ROLES", title);
                y += 42f;
                DrawRule(x, y, w, accent);
                y += 14f;

                ShadowLabel(new Rect(x, y, w, 26f), "Líder de desarrollo", bodyBold);
                y += 24f;
                ShadowLabel(new Rect(x, y, w, 24f), "Jesus Antonio Uribe Maravel", body);
                y += 30f;
                ShadowLabel(new Rect(x, y, w, 26f), "Programadores", bodyBold);
                y += 24f;
                ShadowLabel(new Rect(x, y, w, 44f), "Luis Geronimo Fernandez Alonso", body);
                y += 22f;
                ShadowLabel(new Rect(x, y, w, 44f), "Jorge Alonso Romo De Vivar Rosas", body);
                y += 34f;

                ShadowLabel(new Rect(x, y, w, 26f), "Hecho con", bodyBold);
                y += 24f;
                ShadowLabel(new Rect(x, y, w, 22f), "Unity 2022.3 LTS", body);
                y += 20f;
                ShadowLabel(new Rect(x, y, w, 22f), "C#", body);
                y += 20f;
                ShadowLabel(new Rect(x, y, w, 40f), "Control DualShock 4 opcional", body);
                break;
            }
            case 1: // Música y efectos
            {
                ShadowLabel(new Rect(x, y, w, 34f), "MÚSICA Y EFECTOS", title);
                y += 38f;
                DrawRule(x, y, w, accent);
                y += 10f;

                string[] lines =
                {
                    "Fly Me to the Moon — Bart Howard (composición) · grabación definitiva del proyecto (upload m4a → OGG)",
                    "Café jazz (créditos) — mfcc · Jazz Restaurant Cafe (616067)",
                    "Menú BGM — freesound_community · Small Town Garden (60521)",
                    "La Balada de Beatriz — businessstar · Hidden Reptile (408395)",
                    "Splash estudio — Dragon Studio · Alien Song (323613)",
                    "Ambiente menú (auto) — soundque · Car Passing Field Recording (442774)",
                    "Pasos — freesound_community · Pasos/Steps (40285)",
                    "Radio Beatriz — upload re4_radio.mp3 (autor de grabación no identificado)",
                    "Fuego ambiente — vanzetpictures · Fire (457848)",
                    "Manguera chorro — freesound_community · Watering (62546)",
                    "Manguera niebla — freesound_community · Garden Hose Spraying (71249)",
                    "Extintor — Pixabay u_g0akwz8ml1 · Estintor (194493)",
                    "Game Over — alphix · Game Over (417465)",
                    "Bostezo jefe — Dragon Studio · Male Yawn (376884)",
                    "Radio victoria — Pixabay u_wxn5lzrjy3 · Military Radio (222904)",
                    "Pickup O2 — freesound_community · Aspirar (102612)",
                    "Puerta — soundreality · Opening Door (411632)",
                    "Civil perdido — magiaz · Solo Harp Strum (535689)",
                    "Hacha golpe — yodguard · Giant Axe Strike (450249)",
                    "Hacha aire — freesound_community · Axe Slash 1 (106748)",
                    "UI hover — vadim_makes_sound · Soft App Button Tap (547872)",
                    "UI select — universfield · UI Interface 03 (277552)"
                };

                float maxH = panel.yMax - y - 8f;
                int fontSize = FitListFontSize(lines, w, maxH, 13, 9);
                var list = LabelStyle(fontSize, FontStyle.Normal, TextAnchor.UpperLeft);
                list.normal.textColor = white;
                float lineH = fontSize + 3f;
                for (int i = 0; i < lines.Length; i++)
                {
                    if (y + lineH > panel.yMax - 4f) break;
                    ShadowLabel(new Rect(x, y, w, lineH + 2f), "· " + lines[i], list);
                    y += lineH;
                }
                break;
            }
            case 2: // Agradecimientos
            {
                ShadowLabel(new Rect(x, y, w, 36f), "AGRADECIMIENTOS", title);
                y += 42f;
                DrawRule(x, y, w, accent);
                y += 18f;

                ShadowLabel(new Rect(x, y, w, 26f), "Materia", bodyBold);
                y += 24f;
                ShadowLabel(new Rect(x, y, w, 28f), CourseName, body);
                y += 28f;
                ShadowLabel(new Rect(x, y, w, 26f), "Carrera", bodyBold);
                y += 24f;
                ShadowLabel(new Rect(x, y, w, 28f), CareerName, body);
                y += 28f;
                ShadowLabel(new Rect(x, y, w, 26f), "Institución", bodyBold);
                y += 24f;
                ShadowLabel(new Rect(x, y, w, 40f), CampusName + " — Universidad Tecnológica de Zapopan", body);
                y += 34f;
                ShadowLabel(new Rect(x, y, w, 26f), "Docente", bodyBold);
                y += 24f;
                ShadowLabel(new Rect(x, y, w, 40f), ProfessorCredit, body);
                y += 20f;
                ShadowLabel(
                    new Rect(x, y, w, 40f),
                    "(Nombre pendiente de confirmar en el curso)",
                    smallMuted);

                if (logo != null)
                {
                    float logoH = Mathf.Clamp(panel.height * 0.14f, 48f, 88f);
                    float aspect = logo.width / (float)Mathf.Max(1, logo.height);
                    float logoW = Mathf.Min(logoH * aspect, w);
                    float ly = panel.yMax - logoH - inset;
                    GUI.color = new Color(1f, 1f, 1f, fade);
                    GUI.DrawTexture(new Rect(x, ly, logoW, logoH), logo, ScaleMode.ScaleToFit, true);
                    GUI.color = Color.white;
                }
                break;
            }
            default: // Datos del juego
            {
                ShadowLabel(new Rect(x, y, w, 36f), "DATOS DEL JUEGO", title);
                y += 42f;
                DrawRule(x, y, w, accent);
                y += 18f;

                ShadowLabel(new Rect(x, y, w, 26f), "Redline: Fire & Rescue", bodyBold);
                y += 28f;
                ShadowLabel(new Rect(x, y, w, 24f), "Versión " + (cachedVersion ?? Application.version), body);
                y += 22f;
                ShadowLabel(new Rect(x, y, w, 24f), CreditsReleaseDate, body);
                y += 28f;

                string levelsLine = cachedCampaignLevels > 0
                    ? cachedCampaignLevels + " niveles de campaña"
                    : "Niveles de campaña: ver build";
                if (cachedSecretLevels > 0)
                    levelsLine += " + " + cachedSecretLevels + " nivel secreto";
                ShadowLabel(new Rect(x, y, w, 40f), levelsLine, body);
                y += 48f;

                var thanks = LabelStyle(22, FontStyle.Bold, TextAnchor.UpperLeft);
                thanks.normal.textColor = accent;
                thanks.wordWrap = true;
                ShadowLabel(new Rect(x, y, w, 60f), "Gracias por jugar", thanks);
                break;
            }
        }
    }

    static void DrawRule(float x, float y, float w, Color accent)
    {
        GUI.color = accent;
        GUI.DrawTexture(new Rect(x, y, Mathf.Min(w, 160f), 2f), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

    static int FitListFontSize(string[] lines, float width, float maxHeight, int maxSize, int minSize)
    {
        for (int size = maxSize; size >= minSize; size--)
        {
            float lineH = size + 3f;
            if (lines.Length * lineH <= maxHeight)
                return size;
        }
        return minSize;
    }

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
        GUI.color = new Color(0f, 0f, 0f, c.a * 0.75f);
        GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, style);
        GUI.color = prev;
        var restore = style.normal.textColor;
        style.normal.textColor = c;
        GUI.Label(r, text, style);
        style.normal.textColor = restore;
    }
}
