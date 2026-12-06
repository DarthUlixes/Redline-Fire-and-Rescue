using UnityEngine;

/// <summary>
/// Early boot splash before the title prompt:
/// Screen A — partner logos (7s, no text) → Screen B — Ulixea Astralis + studio song (song length).
/// Enter skips the current screen (no on-screen hint). Plays once per app session.
/// </summary>
public class BootSplashSequence : MonoBehaviour
{
    public const float ScreenASeconds = 7f;
    const float FadeInSeconds = 0.4f;
    const float FallbackScreenBSeconds = 8f;
    /// <summary>Bomberos + UTZMG draw smaller; ROR-IT stays at full column size.</summary>
    const float PartnerLogoScale = 0.55f;

    const string LogoBomberos = "UI/bomberos-tlajomulco";
    const string LogoRorIt = "UI/ror-it";
    const string LogoUtzmg = "UI/utzmg";
    const string UlixeaArt = "UI/ulixea-astralis";
    const string StudioSong = "Audio/dragon-studio-alien-song";

    static BootSplashSequence instance;
    static bool playedThisSession;

    Texture2D logoBomberos;
    Texture2D logoRorIt;
    Texture2D logoUtzmg;
    Texture2D ulixea;
    AudioSource songSource;
    AudioClip songClip;
    System.Action onComplete;
    int screenIndex;
    float screenEnter;
    float screenBDuration;
    bool finishing;

    public static bool IsActive => instance != null && !instance.finishing;

    /// <summary>
    /// Start splash if not yet shown this session. Invokes <paramref name="onComplete"/> when done
    /// (or immediately if already played).
    /// </summary>
    public static void Begin(System.Action onComplete)
    {
        if (playedThisSession)
        {
            onComplete?.Invoke();
            return;
        }

        if (instance != null)
        {
            Destroy(instance.gameObject);
            instance = null;
        }

        var go = new GameObject("BootSplashSequence");
        var seq = go.AddComponent<BootSplashSequence>();
        seq.Setup(onComplete);
    }

    void Setup(System.Action done)
    {
        instance = this;
        onComplete = done;
        screenIndex = 0;
        screenEnter = Time.unscaledTime;
        finishing = false;

        logoBomberos = Resources.Load<Texture2D>(LogoBomberos);
        logoRorIt = Resources.Load<Texture2D>(LogoRorIt);
        logoUtzmg = Resources.Load<Texture2D>(LogoUtzmg);
        ulixea = Resources.Load<Texture2D>(UlixeaArt);
        songClip = Resources.Load<AudioClip>(StudioSong);
        screenBDuration = songClip != null && songClip.length > 0.1f
            ? songClip.length
            : FallbackScreenBSeconds;

        if (logoBomberos == null)
            Debug.LogWarning("[Redline] Missing Resources/" + LogoBomberos);
        if (logoRorIt == null)
            Debug.LogWarning("[Redline] Missing Resources/" + LogoRorIt);
        if (logoUtzmg == null)
            Debug.LogWarning("[Redline] Missing Resources/" + LogoUtzmg);
        if (ulixea == null)
            Debug.LogWarning("[Redline] Missing Resources/" + UlixeaArt);
        if (songClip == null)
            Debug.LogWarning("[Redline] Missing Resources/" + StudioSong);
    }

    void OnDestroy()
    {
        StopSong();
        if (instance == this)
            instance = null;
    }

    void Update()
    {
        if (finishing) return;

        // Skip only: keyboard Enter, DualShock Cross, or Options. No other keys/axes.
        // Auto timer below still advances for everyone.
        bool skip =
            Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter) ||
            RedlineGamepad.CrossDown() ||
            RedlineGamepad.EnterDown();
        if (skip && Time.unscaledTime - screenEnter > 0.15f)
        {
            AdvanceScreen();
            return;
        }

        float limit = screenIndex == 0 ? ScreenASeconds : screenBDuration;
        if (Time.unscaledTime - screenEnter >= limit)
            AdvanceScreen();
    }

    void AdvanceScreen()
    {
        if (screenIndex == 0)
        {
            StopSong();
            screenIndex = 1;
            screenEnter = Time.unscaledTime;
            StartSong();
            return;
        }

        Finish();
    }

    void Finish()
    {
        if (finishing) return;
        finishing = true;
        playedThisSession = true;
        StopSong();

        var cb = onComplete;
        instance = null;
        Destroy(gameObject);
        cb?.Invoke();
    }

    void StartSong()
    {
        if (songClip == null) return;
        songSource = gameObject.AddComponent<AudioSource>();
        songSource.playOnAwake = false;
        songSource.loop = false;
        songSource.spatialBlend = 0f;
        songSource.volume = 0.85f;
        songSource.clip = songClip;
        songSource.Play();
    }

    void StopSong()
    {
        if (songSource != null && songSource.isPlaying)
            songSource.Stop();
    }

    void OnGUI()
    {
        if (finishing) return;
        GUI.depth = -250;

        float fade = Mathf.Clamp01((Time.unscaledTime - screenEnter) / FadeInSeconds);

        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (screenIndex == 0)
            DrawPartnerLogos(fade);
        else
            DrawUlixea(fade);
    }

    void DrawPartnerLogos(float fade)
    {
        // Order: Bomberos (small), ROR-IT (full), UTZMG (small).
        var logos = new[] { logoBomberos, logoRorIt, logoUtzmg };
        var scales = new[] { PartnerLogoScale, 1f, PartnerLogoScale };
        int count = 0;
        for (int i = 0; i < logos.Length; i++)
            if (logos[i] != null) count++;
        if (count == 0) return;

        float padX = Mathf.Max(24f, Screen.width * 0.04f);
        float padY = Mathf.Max(24f, Screen.height * 0.08f);
        float gap = Mathf.Max(18f, Screen.width * 0.03f);
        float usableW = Screen.width - padX * 2f - gap * (count - 1);
        float colW = usableW / count;
        float colH = Screen.height - padY * 2f;

        int drawn = 0;
        for (int i = 0; i < logos.Length; i++)
        {
            var tex = logos[i];
            if (tex == null) continue;
            float x = padX + drawn * (colW + gap);
            float scale = scales[i];
            float w = colW * scale;
            float h = colH * scale;
            float cx = x + (colW - w) * 0.5f;
            float cy = padY + (colH - h) * 0.5f;
            DrawContained(tex, new Rect(cx, cy, w, h), fade);
            drawn++;
        }
    }

    void DrawUlixea(float fade)
    {
        if (ulixea == null) return;
        float pad = Mathf.Max(16f, Mathf.Min(Screen.width, Screen.height) * 0.04f);
        DrawContained(ulixea, new Rect(pad, pad, Screen.width - pad * 2f, Screen.height - pad * 2f), fade);
    }

    static void DrawContained(Texture2D tex, Rect panel, float fade)
    {
        if (tex == null) return;
        float aspect = tex.width / (float)Mathf.Max(1, tex.height);
        float w = panel.width;
        float h = w / aspect;
        if (h > panel.height)
        {
            h = panel.height;
            w = h * aspect;
        }
        float x = panel.x + (panel.width - w) * 0.5f;
        float y = panel.y + (panel.height - h) * 0.5f;
        GUI.color = new Color(1f, 1f, 1f, fade);
        GUI.DrawTexture(new Rect(x, y, w, h), tex, ScaleMode.ScaleToFit, true);
        GUI.color = Color.white;
    }
}
