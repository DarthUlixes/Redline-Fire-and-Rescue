using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Four credit screens: black background, white text, split photo layout
/// (no panels/red accents). Photos from prior credits + Bomberos logo on vista 4.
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

    /// <summary>Docente del curso (créditos / agradecimientos).</summary>
    public const string ProfessorCredit = "Ricardo Ortiz Ponce";

    /// <summary>Editable release label when PlayerSettings has no date field.</summary>
    public const string CreditsReleaseDate = "Diciembre 2026";

    const string CourseName = "Creación de Videojuegos";
    const string CampusName = "UTZMG";
    const string CampusFullName = "Universidad Tecnológica de la Zona Metropolitana de Guadalajara";
    const string CareerName = "IDGS";

    static CreditsSequence instance;
    /// <summary>Optional early Fly Me AudioSource started during L3 blackout (1s before slides).</summary>
    static AudioSource earlyBgmSource;
    static BgmTrack earlyBgmTrack;

    /// <summary>Prior credits photos (3) — assigned to vistas 0–2.</summary>
    Texture2D[] backgrounds;
    /// <summary>Bomberos logo — prior credits asset; used as vista 4 photo (+ optional on thanks).</summary>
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

        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (finishing) return;

        float fade = Mathf.Clamp01((Time.unscaledTime - slideEnter) / FadeInSeconds);

        float pad = Mathf.Max(14f, Screen.width * 0.02f);
        float midGap = Mathf.Max(10f, Screen.width * 0.012f);
        float usable = Screen.width - pad * 2f - midGap;
        float panelH = Screen.height - pad * 2f - 28f;
        float panelY = pad;

        // Music slide keeps a photo but gives text a bit more width.
        bool musicSlide = slideIndex == 1;
        float textW = musicSlide ? usable * 0.62f : usable * 0.56f;
        float imageW = usable - textW;
        bool textOnLeft = (slideIndex % 2) == 0;
        float textX = textOnLeft ? pad : pad + imageW + midGap;
        float imageX = textOnLeft ? pad + textW + midGap : pad;
        var textRect = new Rect(textX, panelY, textW, panelH);
        var imageRect = new Rect(imageX, panelY, imageW, panelH);

        DrawSlideImage(slideIndex, imageRect, fade);
        DrawSlideText(slideIndex, textRect, fade);

        var tip = LabelStyle(13, FontStyle.Normal, TextAnchor.MiddleCenter);
        tip.normal.textColor = new Color(1f, 1f, 1f, 0.65f * fade);
        GUI.Label(
            new Rect(0f, Screen.height - 32f, Screen.width, 22f),
            "Enter / Cross / Options: siguiente",
            tip);
    }

    /// <summary>
    /// Vista 0–2: prior credit photos. Vista 3: Bomberos logo (also used in older credits).
    /// </summary>
    void DrawSlideImage(int index, Rect panel, float fade)
    {
        if (panel.width < 8f) return;

        Texture2D tex = null;
        if (index >= 0 && index <= 2 && backgrounds != null && index < backgrounds.Length)
            tex = backgrounds[index];
        else if (index == 3)
            tex = logo;

        if (tex == null) return;

        float aspect = tex.width / (float)Mathf.Max(1, tex.height);
        // Final slide: Bomberos logo smaller so it does not dominate "Datos del juego".
        float sizeScale = index == 3 ? 0.42f : 1f;
        float maxW = panel.width * sizeScale;
        float maxH = panel.height * 0.92f * sizeScale;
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
        Color white = new Color(1f, 1f, 1f, fade);

        var title = LabelStyle(26, FontStyle.Bold, TextAnchor.UpperLeft);
        title.normal.textColor = white;
        var body = LabelStyle(15, FontStyle.Normal, TextAnchor.UpperLeft);
        body.normal.textColor = white;
        var bodyBold = LabelStyle(16, FontStyle.Bold, TextAnchor.UpperLeft);
        bodyBold.normal.textColor = white;

        float inset = Mathf.Max(8f, panel.width * 0.03f);
        float x = panel.x + inset;
        float w = panel.width - inset * 2f;
        float y = panel.y + Mathf.Max(8f, panel.height * 0.04f);

        switch (index)
        {
            case 0: // Equipo y roles
            {
                PlainLabel(new Rect(x, y, w, 34f), "EQUIPO Y ROLES", title);
                y += 44f;

                PlainLabel(new Rect(x, y, w, 24f), "Líder de desarrollo", bodyBold);
                y += 24f;
                PlainLabel(new Rect(x, y, w, 24f), "Jesus Antonio Uribe Maravel", body);
                y += 30f;
                PlainLabel(new Rect(x, y, w, 24f), "Programadores", bodyBold);
                y += 24f;
                PlainLabel(new Rect(x, y, w, 22f), "Luis Geronimo Fernandez Alonso", body);
                y += 22f;
                PlainLabel(new Rect(x, y, w, 22f), "Jorge Alonso Romo De Vivar Rosas", body);
                y += 34f;

                PlainLabel(new Rect(x, y, w, 24f), "Hecho con", bodyBold);
                y += 24f;
                PlainLabel(new Rect(x, y, w, 22f), "Unity 2022.3 LTS", body);
                y += 20f;
                PlainLabel(new Rect(x, y, w, 22f), "C#", body);
                break;
            }
            case 1: // Música y efectos
            {
                PlainLabel(new Rect(x, y, w, 32f), "MÚSICA Y EFECTOS", title);
                y += 40f;

                string[] lines =
                {
                    "Fly Me to the Moon — Bart Howard (composición)",
                    "Café jazz (créditos) — mfcc · Jazz Restaurant Cafe (616067)",
                    "Menú BGM — freesound_community · Small Town Garden (60521)",
                    "La Balada de Beatriz — businessstar · Hidden Reptile (408395)",
                    "Splash estudio — Dragon Studio · Alien Song (323613)",
                    "Ambiente menú (auto) — soundque · Car Passing Field Recording (442774)",
                    "Pasos — freesound_community · Pasos/Steps (40285)",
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
                int fontSize = FitListFontSize(lines, maxH, 13, 9);
                var list = LabelStyle(fontSize, FontStyle.Normal, TextAnchor.UpperLeft);
                list.normal.textColor = white;
                float lineH = fontSize + 3f;
                for (int i = 0; i < lines.Length; i++)
                {
                    if (y + lineH > panel.yMax - 4f) break;
                    PlainLabel(new Rect(x, y, w, lineH + 2f), lines[i], list);
                    y += lineH;
                }
                break;
            }
            case 2: // Agradecimientos
            {
                PlainLabel(new Rect(x, y, w, 34f), "AGRADECIMIENTOS", title);
                y += 44f;

                PlainLabel(new Rect(x, y, w, 24f), "Materia", bodyBold);
                y += 24f;
                PlainLabel(new Rect(x, y, w, 26f), CourseName, body);
                y += 28f;
                PlainLabel(new Rect(x, y, w, 24f), "Carrera", bodyBold);
                y += 24f;
                PlainLabel(new Rect(x, y, w, 26f), CareerName, body);
                y += 28f;
                PlainLabel(new Rect(x, y, w, 24f), "Institución", bodyBold);
                y += 24f;
                PlainLabel(new Rect(x, y, w, 56f), CampusName + " — " + CampusFullName, body);
                y += 34f;
                PlainLabel(new Rect(x, y, w, 24f), "Docente", bodyBold);
                y += 24f;
                PlainLabel(new Rect(x, y, w, 40f), ProfessorCredit, body);

                // Same Bomberos logo placement as older credits (also side image on vista 4).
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
                PlainLabel(new Rect(x, y, w, 34f), "DATOS DEL JUEGO", title);
                y += 44f;

                PlainLabel(new Rect(x, y, w, 26f), "Redline: Fire & Rescue", bodyBold);
                y += 28f;
                PlainLabel(new Rect(x, y, w, 24f), "Versión " + (cachedVersion ?? Application.version), body);
                y += 22f;
                PlainLabel(new Rect(x, y, w, 24f), CreditsReleaseDate, body);
                y += 48f;

                var thanks = LabelStyle(22, FontStyle.Bold, TextAnchor.UpperLeft);
                thanks.normal.textColor = white;
                thanks.wordWrap = true;
                PlainLabel(new Rect(x, y, w, 60f), "Gracias por jugar", thanks);
                break;
            }
        }
    }

    static int FitListFontSize(string[] lines, float maxHeight, int maxSize, int minSize)
    {
        for (int size = maxSize; size >= minSize; size--)
        {
            float lineH = size + 3f;
            if (lines.Length * lineH <= maxHeight)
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

    static void PlainLabel(Rect r, string text, GUIStyle style)
    {
        GUI.Label(r, text, style);
    }
}
