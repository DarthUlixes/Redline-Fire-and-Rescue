using UnityEngine;

/// <summary>
/// Level 1/2/3 gameplay SFX: footsteps, Beatriz radio, fire ambient, held spray tools,
/// axe, door, O2 pickup, civilian perish, game over.
/// Does not touch MainMenu BGM.
/// </summary>
public class GameplaySfx : MonoBehaviour
{
    const string ResFoot = "Audio/foot-step";
    const string ResRadio = "Audio/beatriz-radio";
    const string ResFire = "Audio/fire-ambient";
    const string ResChorro = "Audio/hose-chorro";
    const string ResNiebla = "Audio/hose-niebla";
    const string ResExt = "Audio/extinguisher";
    const string ResGameOver = "Audio/game-over";
    const string ResBossYawn = "Audio/boss-dialog-yawn";
    const string ResLevelClear = "Audio/level-clear-radio";
    const string ResO2Pickup = "Audio/o2-tank-pickup";
    const string ResDoorOpen = "Audio/door-open";
    const string ResCivilianPerish = "Audio/civilian-perish";
    const string ResAxeHit = "Audio/axe-hit";
    const string ResAxeSwing = "Audio/axe-swing";

    static GameplaySfx instance;

    FirefighterCombatController combat;
    FirefighterController movement;
    Camera cam;

    AudioSource footSrc;
    AudioSource fireSrc;
    AudioSource chorroSrc;
    AudioSource nieblaSrc;
    AudioSource extSrc;
    AudioSource oneshotSrc;
    AudioSource levelClearSrc;

    AudioClip footClip, radioClip, fireClip, chorroClip, nieblaClip, extClip, gameOverClip;
    AudioClip bossYawnClip, levelClearClip;
    AudioClip o2PickupClip, doorOpenClip, civilianPerishClip, axeHitClip, axeSwingClip;

    bool gameOverPlayed;
    bool beatrizRadioPlayed;
    bool bossYawnPlayed;
    bool levelClearPlayed;

    public static GameplaySfx Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject("GameplaySfx");
        instance = go.AddComponent<GameplaySfx>();
        return instance;
    }

    public void Bind(FirefighterCombatController combatController)
    {
        combat = combatController;
        if (combat != null)
            movement = combat.GetComponent<FirefighterController>();
        cam = Camera.main;
    }

    /// <summary>Play Beatriz radio sting once when her dialogue first appears this level.</summary>
    public static void NotifyBeatrizRadio(string lineKey = null)
    {
        var sfx = Ensure();
        sfx.PlayBeatrizRadioOnce();
    }

    /// <summary>One-shot game-over sting (idempotent per bind session).</summary>
    public static void NotifyGameOver()
    {
        var sfx = Ensure();
        sfx.PlayGameOver();
    }

    /// <summary>Male yawn at boss-door / Dante dialog start (once per level).</summary>
    public static void NotifyBossDialogStart()
    {
        var sfx = Ensure();
        sfx.PlayBossDialogYawnOnce();
    }

    /// <summary>Military radio sting on level clear / mission success (once).</summary>
    public static void NotifyLevelClear()
    {
        var sfx = Ensure();
        sfx.PlayLevelClearOnce();
    }

    /// <summary>Stop level-clear radio early (e.g. L3 Continuar into blackout/credits).</summary>
    public static void StopLevelClearRadio()
    {
        var sfx = Ensure();
        sfx.StopLevelClear();
    }

    /// <summary>
    /// Hard-mute gameplay loops/one-shots before credits BGM so radio/fire cannot drown Fly Me / jazz.
    /// </summary>
    public static void SilenceForCredits()
    {
        var sfx = Ensure();
        sfx.StopAllGameplayAudio();
    }

    public static void NotifyO2Pickup()
    {
        var sfx = Ensure();
        sfx.PlayOneShotClip(sfx.o2PickupClip, 0.9f);
    }

    public static void NotifyDoorOpen()
    {
        var sfx = Ensure();
        sfx.PlayOneShotClip(sfx.doorOpenClip, 0.85f);
    }

    public static void NotifyCivilianPerish()
    {
        var sfx = Ensure();
        sfx.PlayOneShotClip(sfx.civilianPerishClip, 0.8f);
    }

    public static void NotifyAxeHit()
    {
        var sfx = Ensure();
        sfx.PlayOneShotClip(sfx.axeHitClip, 0.9f);
    }

    public static void NotifyAxeMiss()
    {
        var sfx = Ensure();
        sfx.PlayOneShotClip(sfx.axeSwingClip, 0.75f);
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        footClip = Resources.Load<AudioClip>(ResFoot);
        radioClip = Resources.Load<AudioClip>(ResRadio);
        fireClip = Resources.Load<AudioClip>(ResFire);
        chorroClip = Resources.Load<AudioClip>(ResChorro);
        nieblaClip = Resources.Load<AudioClip>(ResNiebla);
        extClip = Resources.Load<AudioClip>(ResExt);
        gameOverClip = Resources.Load<AudioClip>(ResGameOver);
        bossYawnClip = Resources.Load<AudioClip>(ResBossYawn);
        levelClearClip = Resources.Load<AudioClip>(ResLevelClear);
        o2PickupClip = Resources.Load<AudioClip>(ResO2Pickup);
        doorOpenClip = Resources.Load<AudioClip>(ResDoorOpen);
        civilianPerishClip = Resources.Load<AudioClip>(ResCivilianPerish);
        axeHitClip = Resources.Load<AudioClip>(ResAxeHit);
        axeSwingClip = Resources.Load<AudioClip>(ResAxeSwing);

        footSrc = MakeLoopSource("Footsteps", 0.45f);
        fireSrc = MakeLoopSource("FireAmbient", 0.35f);
        chorroSrc = MakeLoopSource("HoseChorro", 0.55f);
        nieblaSrc = MakeLoopSource("HoseNiebla", 0.55f);
        extSrc = MakeLoopSource("Extinguisher", 0.6f);
        oneshotSrc = gameObject.AddComponent<AudioSource>();
        oneshotSrc.playOnAwake = false;
        oneshotSrc.loop = false;
        oneshotSrc.spatialBlend = 0f;
        oneshotSrc.volume = 0.75f;

        // Dedicated source so StopLevelClear can halt reliably (PlayOneShot + isPlaying is flaky).
        levelClearSrc = gameObject.AddComponent<AudioSource>();
        levelClearSrc.playOnAwake = false;
        levelClearSrc.loop = false;
        levelClearSrc.spatialBlend = 0f;
        levelClearSrc.volume = 0.9f;

        if (footClip != null) footSrc.clip = footClip;
        if (fireClip != null) fireSrc.clip = fireClip;
        if (chorroClip != null) chorroSrc.clip = chorroClip;
        if (nieblaClip != null) nieblaSrc.clip = nieblaClip;
        if (extClip != null) extSrc.clip = extClip;
    }

    AudioSource MakeLoopSource(string name, float volume)
    {
        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = true;
        src.spatialBlend = 0f;
        src.volume = volume;
        return src;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Update()
    {
        if (gameOverPlayed)
        {
            StopLoop(footSrc);
            StopLoop(fireSrc);
            StopLoop(chorroSrc);
            StopLoop(nieblaSrc);
            StopLoop(extSrc);
            return;
        }

        if (combat == null)
            combat = FindObjectOfType<FirefighterCombatController>();
        if (combat != null && movement == null)
            movement = combat.GetComponent<FirefighterController>();
        if (cam == null) cam = Camera.main;

        UpdateFootsteps();
        UpdateFireAmbient();
        UpdateToolLoops();
    }

    void UpdateFootsteps()
    {
        bool walking = false;
        if (movement != null && movement.Body != null && !movement.MovementLocked)
        {
            float vx = Mathf.Abs(movement.Body.velocity.x);
            float vy = Mathf.Abs(movement.Body.velocity.y);
            walking = (movement.IsGrounded && vx > 0.2f) || (movement.IsClimbing && (vx > 0.15f || vy > 0.15f));
        }
        SetLooping(footSrc, walking);
    }

    void UpdateFireAmbient()
    {
        bool anyVisibleLit = false;
        if (cam != null)
        {
            float halfH = cam.orthographicSize;
            float halfW = halfH * Mathf.Max(0.5f, cam.aspect);
            Vector3 c = cam.transform.position;
            var fires = FindObjectsOfType<FireSource>();
            for (int i = 0; i < fires.Length; i++)
            {
                var f = fires[i];
                if (f == null || f.IsExtinguished) continue;
                Vector3 p = f.transform.position;
                if (Mathf.Abs(p.x - c.x) <= halfW + 1.5f && Mathf.Abs(p.y - c.y) <= halfH + 1.5f)
                {
                    anyVisibleLit = true;
                    break;
                }
            }
        }
        SetLooping(fireSrc, anyVisibleLit);
    }

    void UpdateToolLoops()
    {
        bool chorro = false, niebla = false, ext = false;
        if (combat != null && combat.IsSpraying && combat.Equipment != null)
        {
            var tool = combat.Equipment.ActiveTool;
            if (tool == ToolKind.Hose && combat.Nozzle != null)
            {
                if (combat.Nozzle.IsFog) niebla = true;
                else chorro = true;
            }
            else if (tool == ToolKind.ExtA || tool == ToolKind.ExtC)
            {
                // ExtB is the Level 2 axe (melee) — no spray loop.
                ext = true;
            }
        }
        SetLooping(chorroSrc, chorro);
        SetLooping(nieblaSrc, niebla);
        SetLooping(extSrc, ext);
    }

    void SetLooping(AudioSource src, bool want)
    {
        if (src == null || src.clip == null) return;
        if (want)
        {
            if (!src.isPlaying) src.Play();
        }
        else
        {
            if (src.isPlaying) src.Stop();
        }
    }

    static void StopLoop(AudioSource src)
    {
        if (src != null && src.isPlaying) src.Stop();
    }

    void PlayOneShotClip(AudioClip clip, float volume)
    {
        if (clip == null || oneshotSrc == null) return;
        oneshotSrc.PlayOneShot(clip, volume);
    }

    void PlayBeatrizRadioOnce()
    {
        if (beatrizRadioPlayed) return;
        beatrizRadioPlayed = true;
        if (radioClip == null || oneshotSrc == null) return;
        oneshotSrc.PlayOneShot(radioClip, 0.85f);
    }

    void PlayGameOver()
    {
        if (gameOverPlayed) return;
        gameOverPlayed = true;
        StopLoop(footSrc);
        StopLoop(fireSrc);
        StopLoop(chorroSrc);
        StopLoop(nieblaSrc);
        StopLoop(extSrc);
        if (gameOverClip != null && oneshotSrc != null)
            oneshotSrc.PlayOneShot(gameOverClip, 1f);
    }

    void PlayBossDialogYawnOnce()
    {
        if (bossYawnPlayed) return;
        bossYawnPlayed = true;
        if (bossYawnClip == null || oneshotSrc == null) return;
        oneshotSrc.PlayOneShot(bossYawnClip, 0.95f);
    }

    void PlayLevelClearOnce()
    {
        if (levelClearPlayed) return;
        levelClearPlayed = true;
        StopLoop(footSrc);
        StopLoop(fireSrc);
        StopLoop(chorroSrc);
        StopLoop(nieblaSrc);
        StopLoop(extSrc);
        if (levelClearClip == null || levelClearSrc == null) return;
        levelClearSrc.Stop();
        levelClearSrc.clip = levelClearClip;
        levelClearSrc.volume = 0.9f;
        levelClearSrc.Play();
    }

    void StopLevelClear()
    {
        if (levelClearSrc != null)
        {
            levelClearSrc.Stop();
            levelClearSrc.clip = null;
        }
        // Also clear oneshot in case an older build queued radio there.
        if (oneshotSrc != null)
            oneshotSrc.Stop();
    }

    void StopAllGameplayAudio()
    {
        StopLoop(footSrc);
        StopLoop(fireSrc);
        StopLoop(chorroSrc);
        StopLoop(nieblaSrc);
        StopLoop(extSrc);
        StopLevelClear();
        if (oneshotSrc != null)
            oneshotSrc.Stop();

        var heatFx = FindObjectOfType<HeatAmbientFx>();
        if (heatFx != null)
            heatFx.enabled = false;
    }
}
