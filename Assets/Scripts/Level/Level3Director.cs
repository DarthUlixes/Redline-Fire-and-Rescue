using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 3 — fábrica. Beatriz dialogue; Enter hides mid-mission lines.
/// Win: Beatriz result lines + café append → Continuar (stops clear radio) → 5s black → credits.
/// </summary>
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
    const float DinerFadeSeconds = 2.8f;
    const string LineWinCoffee = "Qué guardia tan pesada… ¿café para relajarnos?";
    const string CreditsBody =
        "REDLINE: FIRE & RESCUE\n\n" +
        "Equipo\n" +
        "Luis Geronimo Fernandez Alonso\n" +
        "Jorge Alonso Romo De Vivar Rosas\n" +
        "Jesus Antonio Uribe Maravel\n\n" +
        "IDGS · Creación de Videojuegos\n" +
        "Curso 10mo";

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
    [SerializeField] Texture2D dinerTex;
    [SerializeField] AudioClip cafeJazz;

    Phase phase = Phase.Intro;
    string title = "Beatriz";
    string body = "";
    bool showDialogue;
    bool showContinuePrompt;
    bool enterFinishesLine;
    float phaseEnter;
    bool endLogged;
    bool upstairsPerishAnnounced;
    float dinerFade;
    AudioSource cafeSource;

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
        if (iconKeyEnter == null)
            iconKeyEnter = Resources.Load<Texture2D>("HUD/icon-key-enter");
        if (dinerTex == null)
            dinerTex = Resources.Load<Texture2D>("UI/dante-beatriz-diner-final");
        if (cafeJazz == null)
            cafeJazz = Resources.Load<AudioClip>("Audio/cafe-jazz-diner");
    }

    void OnDestroy()
    {
        StopCafeJazz();
    }

    bool PressContinue() =>
        Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);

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
        if (combat == null) combat = FindObjectOfType<FirefighterCombatController>();
        Enter(Phase.Intro);
    }

    void Update()
    {
        if (combat == null && phase != Phase.Blackout && phase != Phase.Credits) return;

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
            case Phase.Defeat:
                if (combat != null && combat.Equipment != null) combat.Equipment.AllowUse = false;
                break;
            case Phase.Blackout:
                if (Time.time - phaseEnter >= BlackoutSeconds)
                    Enter(Phase.Credits);
                break;
            case Phase.Credits:
                dinerFade = Mathf.Clamp01((Time.time - phaseEnter) / DinerFadeSeconds);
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
        ShowBeatrizLine(
            "¡El civil del mezanine no resistió el fuego! Puedes seguir la misión en el piso, pero el rescate opcional se perdió.");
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
        enterFinishesLine = false;
        title = "Beatriz";
        body = "";

        switch (next)
        {
            case Phase.Intro:
                FreezeCombatForDialogue();
                ShowBeatrizLine(
                    "Nivel 3 — Fábrica. Traes Extintor Clase B cargado [4]. Alterna Clase A/B, rescata 2 civiles en el piso y el jefe es Clase A. Escaleras [W/S]: rescate opcional arriba — si el fuego del mezanine no se apaga a tiempo, ese civil perece.");
                break;
            case Phase.ClearGround:
                UnlockFullCombat();
                ShowBeatrizLine(
                    "Apaga los focos de la entrada (A y B). Usa manguera/extintor en A; Clase B [4] en B. Rompe cajas con el hacha [3].");
                break;
            case Phase.DoorOpen:
                UnlockFullCombat();
                ShowBeatrizLine(
                    "¡Puerta libre! Adentro hay más focos, obstáculos y dos civiles. Hay escaleras a un mezanine opcional. Tanque O2 +50 antes de subir.");
                break;
            case Phase.RescueAndClear:
                UnlockFullCombat();
                ShowBeatrizLine(
                    "Rescata a los dos civiles del piso ([E]) y extingue todos los focos del suelo. El mezanine es opcional pero cuenta en RESCATES.");
                break;
            case Phase.BossDoor:
                UnlockFullCombat();
                ShowBeatrizLine("¡Puerta libre a la causa del incendio! Cruza a la sala del jefe…");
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
                ShowBeatrizLine("¡Derriba al jefe Clase A! Cuando caiga, misión cumplida.");
                break;
            case Phase.Success:
                FreezeCombatForDialogue();
                title = "Beatriz";
                // Keep mission-result lines; append café invite (do not replace).
                body = SuccessCopy() + "\n\n" + LineWinCoffee;
                showDialogue = true;
                showContinuePrompt = false; // Continuar button finishes the beat
                enterFinishesLine = false;
                GameplaySfx.NotifyLevelClear();
                GameplaySfx.NotifyBeatrizRadio(body);
                if (!endLogged) { endLogged = true; Debug.Log("[Redline] Level 3 SUCCESS"); }
                break;
            case Phase.Blackout:
                showDialogue = false;
                body = "";
                break;
            case Phase.Credits:
                dinerFade = 0f;
                StartCafeJazz();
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

    string SuccessCopy()
    {
        bool upSaved = civUpstairs != null && civUpstairs.IsRescued;
        bool upLost = civUpstairs != null && civUpstairs.HasPerished;
        if (upSaved)
            return "Misión cumplida — piso despejado, jefe Clase A caído y el civil del mezanine a salvo. Excelente trabajo, Dante.";
        if (upLost)
            return "Misión cumplida en el piso, pero el civil del mezanine no sobrevivió. Aprende de ello para la próxima.";
        return "Misión cumplida — civiles del piso a salvo y jefe controlado. El rescate del mezanine quedó pendiente.";
    }

    void StartCafeJazz()
    {
        if (cafeJazz == null) return;
        if (cafeSource == null)
        {
            var go = new GameObject("CafeJazzBgm");
            go.transform.SetParent(transform, false);
            cafeSource = go.AddComponent<AudioSource>();
            cafeSource.playOnAwake = false;
            cafeSource.loop = true;
            cafeSource.spatialBlend = 0f;
            cafeSource.volume = 0.72f;
        }
        cafeSource.clip = cafeJazz;
        cafeSource.loop = true;
        if (!cafeSource.isPlaying)
            cafeSource.Play();
    }

    void StopCafeJazz()
    {
        if (cafeSource != null && cafeSource.isPlaying)
            cafeSource.Stop();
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

        if (phase == Phase.Credits)
        {
            DrawCredits();
            return;
        }

        if (phase == Phase.Success || phase == Phase.Defeat)
        {
            if (showDialogue && !string.IsNullOrEmpty(body))
                DrawPanel();
            DrawEndButtons();
            return;
        }

        if (showDialogue && !string.IsNullOrEmpty(body))
            DrawPanel();
    }

    void DrawCredits()
    {
        GUI.color = new Color(0.06f, 0.07f, 0.09f, 1f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float mid = Screen.width * 0.48f;
        float pad = Mathf.Max(28f, Screen.width * 0.04f);

        // Left: credits text
        var head = new GUIStyle(GUI.skin.label)
        {
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true
        };
        head.normal.textColor = new Color(0.95f, 0.9f, 0.82f);
        var bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true
        };
        bodyStyle.normal.textColor = new Color(0.88f, 0.9f, 0.94f);

        float leftW = mid - pad * 1.2f;
        GUI.Label(new Rect(pad, Screen.height * 0.14f, leftW, 40f), "Créditos", head);
        GUI.Label(new Rect(pad, Screen.height * 0.22f, leftW, Screen.height * 0.6f), CreditsBody, bodyStyle);

        // Right: diner image fade-in
        if (dinerTex != null)
        {
            float imgMaxW = Screen.width - mid - pad;
            float imgMaxH = Screen.height * 0.72f;
            float aspect = dinerTex.width / (float)Mathf.Max(1, dinerTex.height);
            float imgW = imgMaxW;
            float imgH = imgW / aspect;
            if (imgH > imgMaxH)
            {
                imgH = imgMaxH;
                imgW = imgH * aspect;
            }
            float ix = mid + (Screen.width - mid - imgW) * 0.5f;
            float iy = (Screen.height - imgH) * 0.5f;
            GUI.color = new Color(1f, 1f, 1f, dinerFade);
            GUI.DrawTexture(new Rect(ix, iy, imgW, imgH), dinerTex, ScaleMode.ScaleToFit, true);
            GUI.color = Color.white;
        }

        var tip = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            alignment = TextAnchor.MiddleCenter
        };
        tip.normal.textColor = new Color(0.75f, 0.78f, 0.82f);
        GUI.Label(new Rect(0, Screen.height - 52f, Screen.width, 28f),
            "Gracias por jugar · Esc o clic: menú", tip);

        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            GoMainMenu();
        if (GUI.Button(new Rect(Screen.width * 0.5f - 110f, Screen.height - 88f, 220f, 36f), "Menú principal"))
            GoMainMenu();
    }

    static void GoMainMenu()
    {
        Time.timeScale = 1f;
        if (Application.CanStreamedLevelBeLoaded(MainMenuController.SceneName))
            SceneManager.LoadScene(MainMenuController.SceneName);
        else
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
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
        float promptH = showContinuePrompt ? 30f : 0f;
        float h = pad + 22f + bodyH + promptH + pad;
        if (hasPortrait) h = Mathf.Max(h, 56f + pad * 2f + promptH);
        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, 12f, w, h);
        RedlineUiCards.DrawCard(rect, accentLeft: true);
        GUI.color = Color.white;

        float textLeft = rect.x + pad;
        if (hasPortrait)
        {
            GUI.DrawTexture(new Rect(rect.x + 10f, rect.y + 12f, 56f, 56f), portrait, ScaleMode.ScaleToFit, true);
            textLeft = rect.x + 76f;
        }

        var titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
        GUI.Label(new Rect(textLeft, rect.y + 8f, rect.width - (textLeft - rect.x) - 12f, 20f), title, titleStyle);
        GUI.Label(new Rect(textLeft, rect.y + 30f, rect.width - (textLeft - rect.x) - 12f, bodyH), body, bodyStyle);

        if (showContinuePrompt)
            DrawEnterOprime(textLeft, rect.yMax - pad - 26f);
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
        if (iconKeyEnter != null)
        {
            float kw = keyH * Mathf.Clamp(iconKeyEnter.width / (float)Mathf.Max(1, iconKeyEnter.height), 0.8f, 2.4f);
            GUI.DrawTexture(new Rect(cursor, y, kw, keyH), iconKeyEnter, ScaleMode.ScaleToFit, true);
            cursor += kw + 6f;
        }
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
            if (GUI.Button(cont, "Continuar", btnStyle))
            {
                Time.timeScale = 1f;
                GameplaySfx.StopLevelClearRadio();
                Enter(Phase.Blackout);
            }
            if (GUI.Button(restart, "Reiniciar", btnStyle))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
        else
        {
            var btn = new Rect(Screen.width * 0.5f - bw * 0.5f, cy - 20f, bw, 44f);
            if (GUI.Button(btn, "Reiniciar", btnStyle))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
    }
}
