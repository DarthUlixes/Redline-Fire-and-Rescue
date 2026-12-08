using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 3 — fábrica. Beatriz dialogue; Enter hides mid-mission lines.
/// Win: Beatriz result lines + café append → Continuar (stops clear radio) → 5s black → 3 credit screens.
/// </summary>
[DefaultExecutionOrder(-100)]
public class Level3Director : MonoBehaviour
{
    enum Phase
    {
        Intro,
        ClearGround,
        DoorOpen,
        RescueAndClear,
        BossDoor,
        BossIntro,
        ClearBoss,
        Success,
        Blackout,
        Credits,
        Defeat
    }

    const float BlackoutSeconds = 5f;
    /// <summary>Start Fly Me this many seconds before credit slides during blackout.</summary>
    const float MoonBgmLeadSeconds = 1f;
    const string LineWinCoffee = "Qué guardia tan pesada… ¿café para relajarnos?";

    [SerializeField] FirefighterCombatController combat;
    [SerializeField] FireSource fireA1;
    [SerializeField] FireSource fireB1;
    [SerializeField] FireSource fireA2;
    [SerializeField] FireSource fireB2;
    [SerializeField] FireSource upstairsFire;
    [SerializeField] FireSource bossFire;
    [SerializeField] FireGateDoor door;
    [SerializeField] FireGateDoor bossDoor;
    [SerializeField] CivilianRescue civ1;
    [SerializeField] CivilianRescue civ2;
    [SerializeField] CivilianRescue civUpstairs;
    [SerializeField] Texture2D beatrizPortrait;
    [SerializeField] Texture2D dantePortrait;
    [SerializeField] Texture2D iconKeyEnter;

    Phase phase = Phase.Intro;
    string title = "Beatriz";
    string body = "";
    bool showDialogue;
    bool showContinuePrompt;
    bool showClimbPrompt;
    bool enterFinishesLine;
    float phaseEnter;
    int endButtonFocus;
    bool endLogged;
    bool upstairsPerishAnnounced;
    bool creditsStarted;
    bool moonBgmPrestarted;
    /// <summary>Locked at Success so Continuar→blackout→credits cannot flip Jazz over Fly Me.</summary>
    CreditsSequence.BgmTrack creditsBgm = CreditsSequence.BgmTrack.Jazz;

    public void Bind(
        FirefighterCombatController c,
        FireSource a1, FireSource b1, FireSource a2, FireSource b2,
        FireSource upstairs, FireSource boss,
        FireGateDoor gate, FireGateDoor bossGate,
        CivilianRescue ground1, CivilianRescue ground2, CivilianRescue optionalUp)
    {
        combat = c;
        fireA1 = a1;
        fireB1 = b1;
        fireA2 = a2;
        fireB2 = b2;
        upstairsFire = upstairs;
        bossFire = boss;
        door = gate;
        bossDoor = bossGate;
        civ1 = ground1;
        civ2 = ground2;
        civUpstairs = optionalUp;
    }

    void Awake()
    {
        if (beatrizPortrait == null)
            beatrizPortrait = Resources.Load<Texture2D>("UI/BeatrizPortrait");
        if (dantePortrait == null)
            dantePortrait = Resources.Load<Texture2D>("UI/DantePortrait");
        RedlinePromptIcons.Ensure();
        if (iconKeyEnter == null)
            iconKeyEnter = RedlinePromptIcons.KeyEnter;
    }

    bool PressContinue() =>
        RedlineGamepad.DialogueConfirmDown();

    bool GroundFiresOut() =>
        IsOut(fireA1) && IsOut(fireB1) && IsOut(fireA2) && IsOut(fireB2);

    static bool IsOut(FireSource f) => f == null || f.IsExtinguished;

    bool RequiredCivsRescued() =>
        (civ1 == null || civ1.IsRescued) && (civ2 == null || civ2.IsRescued);

    bool PlayerCrossedBossDoor()
    {
        if (combat == null || bossDoor == null) return true;
        return bossDoor.IsOpen && combat.transform.position.x > bossDoor.GateX + 0.55f;
    }

    void Start()
    {
        LevelMedals.ResetForLevel();
        if (combat == null) combat = FindObjectOfType<FirefighterCombatController>();
        Enter(Phase.Intro);
    }

    void Update()
    {
        if (combat == null && phase != Phase.Blackout && phase != Phase.Credits) return;

        // Before equipment Update: Cross confirm must not count as tool while dialogue/medals open.
        RedlineGamepad.SetDialogueBlocksCrossTool(showDialogue || LevelMedals.OverlayActive);

        if (phase != Phase.Success && phase != Phase.Defeat &&
            phase != Phase.Blackout && phase != Phase.Credits)
        {
            if (combat.Oxygen != null && combat.Oxygen.Failed) { Enter(Phase.Defeat); return; }
            if (combat.Heat != null && combat.Heat.Failed) { Enter(Phase.Defeat); return; }
            MaybeAnnounceUpstairsPerish();
        }

        if (showDialogue && enterFinishesLine && PressContinue() && Time.time - phaseEnter > 0.25f)
        {
            FinishCurrentLine();
            // Closing frame: keep Cross latched (SetDialogueBlocksCrossTool sees open→closed next line).
            RedlineGamepad.SetDialogueBlocksCrossTool(false);
            return;
        }

        switch (phase)
        {
            case Phase.Intro:
                break;
            case Phase.ClearGround:
                if (IsOut(fireA1) && IsOut(fireB1))
                    Enter(Phase.DoorOpen);
                break;
            case Phase.DoorOpen:
                if (door == null || door.IsOpen)
                    Enter(Phase.RescueAndClear);
                break;
            case Phase.RescueAndClear:
                if (GroundFiresOut() && RequiredCivsRescued())
                    Enter(Phase.BossDoor);
                break;
            case Phase.BossDoor:
                if (PlayerCrossedBossDoor())
                    Enter(Phase.BossIntro);
                break;
            case Phase.BossIntro:
                break;
            case Phase.ClearBoss:
                if (bossFire != null && bossFire.IsExtinguished && RequiredCivsRescued())
                    Enter(Phase.Success);
                break;
            case Phase.Success:
                if (combat != null && combat.Equipment != null) combat.Equipment.AllowUse = false;
                if (LevelMedals.OverlayActive)
                {
                    if (LevelMedals.TickOverlayInput())
                        GameplaySfx.NotifyBeatrizRadio(body);
                    break;
                }
                RedlineMenuFocus.TickHorizontal(2, ref endButtonFocus);
                if (RedlineMenuFocus.TakeAnyActivate(out int sIdx))
                {
                    MenuUiSfx.PlaySelect();
                    Time.timeScale = 1f;
                    if (sIdx == 0)
                    {
                        AudioListener.pause = false;
                        GameplaySfx.StopLevelClearRadio();
                        GameplaySfx.SilenceForCredits();
                        Enter(Phase.Blackout);
                    }
                    else
                        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }
                break;
            case Phase.Defeat:
                if (combat != null && combat.Equipment != null) combat.Equipment.AllowUse = false;
                RedlineMenuFocus.Tick(1, ref endButtonFocus);
                if (RedlineMenuFocus.TakeAnyActivate(out _))
                {
                    MenuUiSfx.PlaySelect();
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }
                break;
            case Phase.Blackout:
            {
                float elapsed = Time.time - phaseEnter;
                // Fly Me starts 1s before credit slides (still on black).
                if (!moonBgmPrestarted &&
                    creditsBgm == CreditsSequence.BgmTrack.PerfectClearMoon &&
                    elapsed >= BlackoutSeconds - MoonBgmLeadSeconds)
                {
                    moonBgmPrestarted = true;
                    CreditsSequence.PrestartBgm(CreditsSequence.BgmTrack.PerfectClearMoon);
                }
                if (elapsed >= BlackoutSeconds)
                    Enter(Phase.Credits);
                break;
            }
            case Phase.Credits:
                // CreditsSequence owns drawing / timing / return to menu.
                break;
        }
    }

    void FinishCurrentLine()
    {
        showDialogue = false;
        showContinuePrompt = false;
        enterFinishesLine = false;
        body = "";

        if (phase == Phase.Intro)
            Enter(Phase.ClearGround);
        else if (phase == Phase.BossIntro)
            Enter(Phase.ClearBoss);
        else
            UnlockFullCombat();
    }

    void MaybeAnnounceUpstairsPerish()
    {
        if (upstairsPerishAnnounced || civUpstairs == null || !civUpstairs.HasPerished)
            return;
        upstairsPerishAnnounced = true;
        LevelMedals.NotifyMezzanineCivilianDied();
        ShowBeatrizLine(
            "¡El civil del mezanine no resistió el fuego! Puedes seguir la misión en el piso, pero ya no alcanzamos a salvarlo.");
    }

    void ShowBeatrizLine(string line)
    {
        title = "Beatriz";
        body = line;
        showDialogue = true;
        showContinuePrompt = true;
        enterFinishesLine = true;
        phaseEnter = Time.time;
        GameplaySfx.NotifyBeatrizRadio(line);
    }

    void UnlockFullCombat()
    {
        if (combat != null) combat.DialogueFrozen = false;
        if (combat?.Equipment == null) return;
        combat.Equipment.AllowUse = true;
        combat.Equipment.AllowHotkeys = true;
        combat.Equipment.AllowedSelectMask = -1;
        combat.SetHoseAimEnabled(true);
        if (combat.Nozzle != null) combat.Nozzle.AllowModeToggle = true;
    }

    void FreezeCombatForDialogue()
    {
        if (combat != null) combat.DialogueFrozen = true;
        if (combat?.Equipment == null) return;
        combat.Equipment.AllowUse = false;
        combat.Equipment.AllowHotkeys = false;
        combat.SetHoseAimEnabled(false);
        if (combat.Nozzle != null) combat.Nozzle.AllowModeToggle = false;
    }

    void Enter(Phase next)
    {
        phase = next;
        phaseEnter = Time.time;
        showDialogue = false;
        showContinuePrompt = false;
        showClimbPrompt = false;
        enterFinishesLine = false;
        title = "Beatriz";
        body = "";

        switch (next)
        {
            case Phase.Intro:
                FreezeCombatForDialogue();
                showClimbPrompt = true;
                ShowBeatrizLine(RedlinePromptIcons.PreferPad
                    ? "Nivel 3 — Fábrica. Traes Extintor Clase B. Alterna Clase A/B, rescata 2 civiles en el piso y el incendio grande es Clase A. Escaleras: stick arriba/abajo — arriba hay un civil en peligro; intenta salvarlo a tiempo."
                    : "Nivel 3 — Fábrica. Traes Extintor Clase B cargado [4]. Alterna Clase A/B, rescata 2 civiles en el piso y el incendio grande es Clase A. Escaleras [W/S]: arriba hay un civil en peligro — intenta salvarlo antes de que sea tarde.");
                break;
            case Phase.ClearGround:
                UnlockFullCombat();
                ShowBeatrizLine(
                    "Apaga los focos de la entrada (A y B). Usa manguera/extintor en A; Clase B [4] en B. Rompe cajas con el hacha [3].");
                break;
            case Phase.DoorOpen:
                UnlockFullCombat();
                showClimbPrompt = true;
                ShowBeatrizLine(RedlinePromptIcons.PreferPad
                    ? "¡Puerta libre! Adentro hay más focos, obstáculos y dos civiles. Hay escaleras al mezanine: intenta salvar al civil de arriba a tiempo. Tanque O2 +50 antes de subir."
                    : "¡Puerta libre! Adentro hay más focos, obstáculos y dos civiles. Hay escaleras al mezanine: intenta salvar al civil de arriba antes de que sea tarde. Tanque O2 +50 antes de subir.");
                break;
            case Phase.RescueAndClear:
                UnlockFullCombat();
                ShowBeatrizLine(
                    "Rescata a los dos civiles del piso y extingue todos los focos del suelo. Arriba en el mezanine hay otro: intenta salvarlo antes de que sea tarde — también cuenta en RESCATES.");
                break;
            case Phase.BossDoor:
                UnlockFullCombat();
                ShowBeatrizLine("¡Puerta libre a la causa del incendio! Cruza a la sala del incendio grande…");
                break;
            case Phase.BossIntro:
                FreezeCombatForDialogue();
                title = "Dante";
                body = "Fuego estructural Clase A — el agua y el Extintor [2] sirven. ¡Cuidado con las chispas! Niebla para enfriar.";
                showDialogue = true;
                showContinuePrompt = true;
                enterFinishesLine = true;
                GameplaySfx.NotifyBossDialogStart();
                break;
            case Phase.ClearBoss:
                UnlockFullCombat();
                ShowBeatrizLine("¡Apaga el incendio grande Clase A! Cuando caiga, misión cumplida.");
                break;
            case Phase.Success:
                FreezeCombatForDialogue();
                title = "Beatriz";
                // Keep mission-result lines; append café invite (do not replace).
                body = SuccessCopy() + "\n\n" + LineWinCoffee;
                showDialogue = true;
                showContinuePrompt = false; // Continuar button finishes the beat
                enterFinishesLine = false;
                // Lock credits track now (all-3 → Fly Me Rei; else jazz).
                creditsBgm = AllThreeCiviliansRescued()
                    ? CreditsSequence.BgmTrack.PerfectClearMoon
                    : CreditsSequence.BgmTrack.Jazz;
                LevelMedals.Evaluate(combat);
                GameplaySfx.NotifyLevelClear();
                // Beatriz café line after medals overlay (or immediately if none).
                if (!LevelMedals.OverlayActive)
                    GameplaySfx.NotifyBeatrizRadio(body);
                if (!endLogged)
                {
                    endLogged = true;
                    Debug.Log(
                        "[Redline] Level 3 SUCCESS creditsBgm=" + creditsBgm +
                        " rescues=" + CountRescuedCivilians() + "/3 medals=" + LevelMedals.EarnedCount);
                }
                break;
            case Phase.Blackout:
                showDialogue = false;
                body = "";
                GameplaySfx.StopLevelClearRadio();
                GameplaySfx.SilenceForCredits();
                break;
            case Phase.Credits:
                showDialogue = false;
                body = "";
                if (!creditsStarted)
                {
                    creditsStarted = true;
                    GameplaySfx.SilenceForCredits();
                    // Use track locked at Success (Fly Me Rei on perfect clear).
                    CreditsSequence.Begin(creditsBgm, returnToMainMenu: true);
                }
                break;
            case Phase.Defeat:
                title = "Derrota";
                body = "Misión fallida. Reinicia el nivel para intentarlo de nuevo.";
                showDialogue = true;
                showContinuePrompt = false;
                enterFinishesLine = false;
                GameplaySfx.NotifyGameOver();
                if (!endLogged) { endLogged = true; Debug.Log("[Redline] Level 3 DEFEAT"); }
                break;
        }
    }

    bool AllThreeCiviliansRescued() => CountRescuedCivilians() >= 3;

    int CountRescuedCivilians()
    {
        int n = 0;
        if (civ1 != null && civ1.IsRescued) n++;
        if (civ2 != null && civ2.IsRescued) n++;
        if (civUpstairs != null && civUpstairs.IsRescued) n++;
        // Fallback matches CombatHUD if Bind refs were lost.
        if (n == 0)
        {
            var civs = FindObjectsOfType<CivilianRescue>();
            for (int i = 0; i < civs.Length; i++)
                if (civs[i] != null && civs[i].IsRescued)
                    n++;
        }
        return n;
    }

    string SuccessCopy()
    {
        bool upSaved = civUpstairs != null && civUpstairs.IsRescued;
        bool upLost = civUpstairs != null && civUpstairs.HasPerished;
        if (upSaved)
            return "Misión cumplida — piso despejado, incendio grande Clase A apagado y el civil del mezanine a salvo. Excelente trabajo, Dante.";
        if (upLost)
            return "Misión cumplida en el piso, pero el civil del mezanine no sobrevivió. Aprende de ello para la próxima.";
        return "Misión cumplida — civiles del piso a salvo e incendio grande controlado. El rescate del mezanine quedó pendiente.";
    }

    Texture2D ActivePortrait()
    {
        if (title == "Beatriz") return beatrizPortrait;
        if (title == "Dante") return dantePortrait;
        return null;
    }

    void OnGUI()
    {
        GUI.depth = -80;

        if (phase == Phase.Blackout)
        {
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            return;
        }

        if (phase == Phase.Credits || CreditsSequence.IsActive)
            return;

        if (phase == Phase.Success)
        {
            if (LevelMedals.OverlayActive)
            {
                LevelMedals.DrawOverlay();
                return;
            }
            if (showDialogue && !string.IsNullOrEmpty(body))
                DrawPanel();
            DrawEndButtons();
            return;
        }

        if (phase == Phase.Defeat)
        {
            if (showDialogue && !string.IsNullOrEmpty(body))
                DrawPanel();
            DrawEndButtons();
            return;
        }

        if (showDialogue && !string.IsNullOrEmpty(body))
            DrawPanel();
    }

    void DrawPanel()
    {
        float w = Mathf.Min(560f, Screen.width - 240f);
        float pad = 10f;
        var portrait = ActivePortrait();
        bool hasPortrait = portrait != null && (title == "Beatriz" || title == "Dante");
        float textW = w - pad * 2f - (hasPortrait ? 66f : 0f);
        var bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
        float bodyH = Mathf.Max(48f, bodyStyle.CalcHeight(new GUIContent(body), textW) + 4f);
        float climbH = showClimbPrompt ? 28f : 0f;
        float contH = showContinuePrompt ? 28f : 0f;
        float promptH = climbH + contH;
        float h = pad + 22f + bodyH + promptH + pad;
        if (hasPortrait) h = Mathf.Max(h, 56f + pad * 2f + promptH);
        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, 12f, w, h);
        RedlineUiCards.DrawCard(rect, accentLeft: true);

        float textLeft = rect.x + pad;
        if (hasPortrait)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(rect.x + 10f, rect.y + 12f, 56f, 56f), portrait, ScaleMode.ScaleToFit, true);
            textLeft = rect.x + 76f;
        }

        float textWTitle = rect.width - (textLeft - rect.x) - 12f;
        RedlineUiCards.DrawSectionHeader(new Rect(textLeft, rect.y + 8f, textWTitle, 20f), title, 14);
        bodyStyle.normal.textColor = RedlineUiCards.CreamText;
        GUI.Label(new Rect(textLeft, rect.y + 30f, textWTitle, bodyH), body, bodyStyle);

        float promptY = rect.yMax - pad - promptH;
        if (showClimbPrompt)
        {
            DrawClimbOprime(textLeft, promptY);
            promptY += climbH;
        }
        if (showContinuePrompt)
            DrawEnterOprime(textLeft, promptY);
    }

    /// <summary>Stairs teach: keyboard [W]↑, or DualShock L-stick icon + ↑.</summary>
    void DrawClimbOprime(float x, float y)
    {
        const float keyH = 24f;
        var labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        float cursor = x;
        GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
        const string prefix = "Subir:";
        float prefixW = labelStyle.CalcSize(new GUIContent(prefix)).x + 4f;
        GUI.Label(new Rect(cursor, y, prefixW, keyH), prefix, labelStyle);
        cursor += prefixW;
        GUI.color = Color.white;

        if (RedlinePromptIcons.PreferPad)
        {
            cursor = RedlinePromptIcons.Draw(cursor, y, keyH, RedlinePromptIcons.StickL);
            GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
            GUI.Label(new Rect(cursor, y, 80f, keyH), "↑  escaleras", labelStyle);
        }
        else
        {
            GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
            GUI.Label(new Rect(cursor, y, 120f, keyH), "[W]↑  escaleras", labelStyle);
        }
        GUI.color = Color.white;
    }

    void DrawEnterOprime(float x, float y)
    {
        const float keyH = 24f;
        var labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        const string prefix = "Oprime:";
        const string suffix = "para continuar";
        float prefixW = labelStyle.CalcSize(new GUIContent(prefix)).x + 4f;
        float suffixW = labelStyle.CalcSize(new GUIContent(suffix)).x + 4f;
        float cursor = x;
        GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
        GUI.Label(new Rect(cursor, y, prefixW, keyH), prefix, labelStyle);
        cursor += prefixW;
        GUI.color = Color.white;
        cursor = RedlinePromptIcons.Draw(cursor, y, keyH, RedlinePromptIcons.ContinueIcon);
        GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
        GUI.Label(new Rect(cursor, y, suffixW, keyH), suffix, labelStyle);
        GUI.color = Color.white;
    }

    void DrawEndButtons()
    {
        var btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold
        };
        float cy = Screen.height * 0.5f;
        float bw = 220f;
        float gap = 14f;
        if (phase == Phase.Success)
        {
            var cont = new Rect(Screen.width * 0.5f - bw - gap * 0.5f, cy - 20f, bw, 44f);
            var restart = new Rect(Screen.width * 0.5f + gap * 0.5f, cy - 20f, bw, 44f);
            if (RedlineMenuFocus.IsFocused(0)) RedlineMenuFocus.DrawFocusFrame(cont);
            if (RedlineMenuFocus.IsFocused(1)) RedlineMenuFocus.DrawFocusFrame(restart);
            if (RedlineUiCards.Button(cont, "Continuar", btnStyle))
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
                GameplaySfx.StopLevelClearRadio();
                GameplaySfx.SilenceForCredits();
                Enter(Phase.Blackout);
            }
            if (RedlineUiCards.Button(restart, "Reiniciar", btnStyle))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
        else
        {
            var btn = new Rect(Screen.width * 0.5f - bw * 0.5f, cy - 20f, bw, 44f);
            if (RedlineMenuFocus.IsFocused(0)) RedlineMenuFocus.DrawFocusFrame(btn);
            if (RedlineUiCards.Button(btn, "Reiniciar", btnStyle))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
    }
}
