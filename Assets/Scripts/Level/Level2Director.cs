using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 2 — casa habitación. Beatriz axe teach + boss Class B Dante/Fire dialogue.
/// </summary>
[DefaultExecutionOrder(-100)]
public class Level2Director : MonoBehaviour
{
    enum Phase
    {
        Intro,
        TeachAxe,
        ClearSmall,
        DoorOpen,
        RescueCivilian,
        ClearMid,
        BossDoor,
        BossIntroChem,
        BossIntroFire,
        BossIntroPickup,
        BossIntroBattlecry,
        BossAwaitPickup,
        ClearBoss,
        Success,
        Defeat
    }

    const string LineAxe =
        "Hay un obstáculo bloqueando el paso. Presiona [3] para equipar tu hacha y Espacio para romper ese primer mueble.";
    const string LineAxePad =
        "Hay un obstáculo bloqueando el paso. Usa L1/R1 para el hacha y R2/Cross para romper ese primer mueble.";
    const string LineBossChem =
        "Charco químico… Fuego Clase B. ¿Qué hace un solvente como este en una casa? Alguien lo guardó mal. El agua lo empeora — necesito agente Tipo B, no chorro.";
    const string LineBossFire =
        "…ssshh…";
    const string LineBossPickup =
        "Menos mal: un Extintor Tipo B con 500 de carga. ¡Suerte! [4] para equiparlo.";
    const string LineBossCry =
        "¡Fuego, abandonad toda esperanza!";

    [SerializeField] FirefighterCombatController combat;
    [SerializeField] FireSource smallFire;
    [SerializeField] FireSource midFire;
    [SerializeField] FireSource bossFire;
    [SerializeField] FireGateDoor door;
    [SerializeField] FireGateDoor bossDoor;
    [SerializeField] CivilianRescue civilian;
    [SerializeField] GameObject classBPickup;
    [SerializeField] ExtinguisherPickup classBPickupComp;
    [SerializeField] DestructibleObstacle teachDresser;
    [SerializeField] Texture2D beatrizPortrait;
    [SerializeField] Texture2D dantePortrait;
    [SerializeField] Texture2D firePortrait;
    [SerializeField] Texture2D iconKeyEnter;
    [SerializeField] Texture2D iconKeySpace;
    [SerializeField] Texture2D iconKey3;

    Phase phase = Phase.Intro;
    string title = "Beatriz";
    string body = "";
    bool showDialogue = true;
    float phaseEnter;
    int endButtonFocus;
    bool endLogged;
    bool axeEquipped;
    bool axeSwung;
    bool showAxeKeyPrompt;
    bool showContinuePrompt;
    bool showPickupPrompt;
    bool classBTaken;

    public void Bind(FirefighterCombatController c, FireSource small, FireSource mid, FireSource boss,
        FireGateDoor gate, FireGateDoor bossGate, CivilianRescue civ, GameObject classBPickupGo = null,
        GameObject firstDresserGo = null)
    {
        combat = c;
        smallFire = small;
        midFire = mid;
        bossFire = boss;
        door = gate;
        bossDoor = bossGate;
        civilian = civ;
        classBPickup = classBPickupGo;
        classBPickupComp = classBPickupGo != null
            ? classBPickupGo.GetComponent<ExtinguisherPickup>()
            : null;
        teachDresser = firstDresserGo != null
            ? firstDresserGo.GetComponent<DestructibleObstacle>()
            : null;
        // Pickup stays in the boss room — do not hide it.
    }

    void Awake()
    {
        if (beatrizPortrait == null)
            beatrizPortrait = Resources.Load<Texture2D>("UI/BeatrizPortrait");
        if (dantePortrait == null)
            dantePortrait = Resources.Load<Texture2D>("UI/DantePortrait");
        // Procedural evil face for Fuego dialogue — never use BossFireFace JPG.
        if (firePortrait == null)
            firePortrait = BuildProceduralEvilFacePortrait();
        RedlinePromptIcons.Ensure();
        if (iconKeyEnter == null) iconKeyEnter = RedlinePromptIcons.KeyEnter;
        if (iconKeySpace == null) iconKeySpace = RedlinePromptIcons.KeySpace;
        if (iconKey3 == null) iconKey3 = RedlinePromptIcons.Key3;
    }

    /// <summary>Tiny procedural evil-face portrait for Fuego lines (concept-inspired).</summary>
    static Texture2D BuildProceduralEvilFacePortrait()
    {
        const int s = 64;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "ProceduralEvilFireFace"
        };
        var bg = new Color(0.85f, 0.22f, 0.05f, 1f);
        var voidBlack = new Color(0f, 0f, 0f, 1f);
        var px = new Color[s * s];
        for (int i = 0; i < px.Length; i++) px[i] = bg;

        void PlotSolid(int x, int y)
        {
            if (x < 0 || y < 0 || x >= s || y >= s) return;
            px[y * s + x] = voidBlack;
        }

        // Solid black tip-UP triangle eyes.
        void TriEye(float cx, float cy, float halfW, float halfH)
        {
            Vector2 a = new Vector2(cx - halfW, cy - halfH);
            Vector2 b = new Vector2(cx + halfW, cy - halfH);
            Vector2 c = new Vector2(cx, cy + halfH);
            float round = 2.2f;
            int x0 = Mathf.FloorToInt(cx - halfW - 2);
            int x1 = Mathf.CeilToInt(cx + halfW + 2);
            int y0 = Mathf.FloorToInt(cy - halfH - 2);
            int y1 = Mathf.CeilToInt(cy + halfH + 2);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d0 = DistToSegment(p, a, b);
                float d1 = DistToSegment(p, b, c);
                float d2 = DistToSegment(p, c, a);
                bool winding = Cross2(b - a, p - a) <= 0f && Cross2(c - b, p - b) <= 0f && Cross2(a - c, p - c) <= 0f;
                float dist = Mathf.Min(d0, Mathf.Min(d1, d2));
                float sd = winding ? -dist : dist;
                if (sd <= round * 0.35f)
                    PlotSolid(x, y);
            }
        }

        void OvalMouth(float cx, float cy, float rx, float ry)
        {
            int x0 = Mathf.FloorToInt(cx - rx - 1);
            int x1 = Mathf.CeilToInt(cx + rx + 1);
            int y0 = Mathf.FloorToInt(cy - ry - 1);
            int y1 = Mathf.CeilToInt(cy + ry + 1);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float nx = (x + 0.5f - cx) / rx;
                float ny = (y + 0.5f - cy) / ry;
                float d = nx * nx + ny * ny;
                if (d <= 1.02f)
                    PlotSolid(x, y);
            }
        }

        TriEye(20f, 38f, 9f, 10f);
        TriEye(44f, 38f, 9f, 10f);
        OvalMouth(32f, 16f, 16f, 7f);

        tex.SetPixels(px);
        tex.Apply(false, true);
        return tex;
    }

    static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a;
        Vector2 ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
        return (pa - ba * h).magnitude;
    }

    static float Cross2(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;

    bool PlayerCrossedBossDoor()
    {
        if (combat == null || bossDoor == null) return true;
        return bossDoor.IsOpen && combat.transform.position.x > bossDoor.GateX + 0.55f;
    }

    bool HasClassBCharge()
    {
        if (classBTaken) return true;
        if (classBPickupComp != null && classBPickupComp.IsTaken)
        {
            classBTaken = true;
            return true;
        }
        // Pickup may destroy itself after take — fall back to ExtC (Clase B) charge.
        if (combat?.Equipment != null && combat.Equipment.GetCharge(ToolKind.ExtC) > 1f)
        {
            classBTaken = true;
            return true;
        }
        return false;
    }

    void Start()
    {
        LevelMedals.ResetForLevel();
        if (combat == null) combat = FindObjectOfType<FirefighterCombatController>();
        if (combat?.Equipment != null)
        {
            combat.Equipment.AllowUse = false;
            combat.Equipment.AllowHotkeys = false;
        }
        Enter(Phase.Intro);
    }

    bool PressContinue() => RedlineGamepad.DialogueConfirmDown();

    /// <summary>
    /// L2 keeps Beatriz tips on-screen during combat without consuming Cross — only block when
    /// Cross actually advances an interactive line / medals / end UI.
    /// </summary>
    bool DialogueConsumesCrossConfirm()
    {
        if (LevelMedals.OverlayActive) return true;
        switch (phase)
        {
            case Phase.Intro:
            case Phase.BossIntroChem:
            case Phase.BossIntroFire:
            case Phase.BossIntroPickup:
            case Phase.BossIntroBattlecry:
            case Phase.Success:
            case Phase.Defeat:
                return true;
            default:
                return showContinuePrompt;
        }
    }

    void Update()
    {
        if (combat == null) return;

        RedlineGamepad.SetDialogueBlocksCrossTool(DialogueConsumesCrossConfirm());

        if (phase != Phase.Success && phase != Phase.Defeat)
        {
            if (combat.Oxygen != null && combat.Oxygen.Failed) { Enter(Phase.Defeat); return; }
            if (combat.Heat != null && combat.Heat.Failed) { Enter(Phase.Defeat); return; }
        }

        switch (phase)
        {
            case Phase.Intro:
                if (Time.time - phaseEnter > 3.2f || PressContinue())
                    Enter(Phase.TeachAxe);
                break;
            case Phase.TeachAxe:
                TickTeachAxe();
                break;
            case Phase.ClearSmall:
                if (smallFire != null && smallFire.IsExtinguished)
                    Enter(Phase.DoorOpen);
                break;
            case Phase.DoorOpen:
                if (door != null && door.IsOpen && Time.time - phaseEnter > 1.6f)
                    Enter(Phase.RescueCivilian);
                else if (door == null || door.IsOpen)
                    Enter(Phase.RescueCivilian);
                break;
            case Phase.RescueCivilian:
                if (civilian != null && civilian.IsRescued)
                    Enter(Phase.ClearMid);
                if (midFire != null && midFire.IsExtinguished && (civilian == null || civilian.IsRescued))
                    Enter(Phase.BossDoor);
                break;
            case Phase.ClearMid:
                if (midFire != null && midFire.IsExtinguished)
                    Enter(Phase.BossDoor);
                break;
            case Phase.BossDoor:
                // Dialogue only after the player physically crosses the last door.
                if (PlayerCrossedBossDoor())
                    Enter(Phase.BossIntroChem);
                break;
            case Phase.BossIntroChem:
                if (PressContinue() && Time.time - phaseEnter > 0.35f)
                    Enter(Phase.BossIntroFire);
                break;
            case Phase.BossIntroFire:
                if (PressContinue() && Time.time - phaseEnter > 0.35f)
                    Enter(Phase.BossIntroPickup);
                break;
            case Phase.BossIntroPickup:
                if (PressContinue() && Time.time - phaseEnter > 0.35f)
                    Enter(Phase.BossIntroBattlecry);
                break;
            case Phase.BossIntroBattlecry:
                if (PressContinue() && Time.time - phaseEnter > 0.35f)
                    Enter(Phase.BossAwaitPickup);
                break;
            case Phase.BossAwaitPickup:
                // Unlocked after dialog — must take Class B in this room.
                if (HasClassBCharge())
                    Enter(Phase.ClearBoss);
                break;
            case Phase.ClearBoss:
                if (!HasClassBCharge())
                {
                    Enter(Phase.BossAwaitPickup);
                    break;
                }
                if (bossFire != null && bossFire.IsExtinguished &&
                    (civilian == null || civilian.IsRescued))
                    Enter(Phase.Success);
                break;
            case Phase.Success:
                FreezeCombatForDialogue(); // no keyboard/pad walk; pad only end-menu focus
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
                        if (Application.CanStreamedLevelBeLoaded(MainMenuController.Level3Scene))
                            SceneManager.LoadScene(MainMenuController.Level3Scene);
                        else if (Application.CanStreamedLevelBeLoaded(MainMenuController.SceneName))
                            SceneManager.LoadScene(MainMenuController.SceneName);
                        else
                            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                    }
                    else
                        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }
                break;
            case Phase.Defeat:
                FreezeCombatForDialogue();
                RedlineMenuFocus.Tick(1, ref endButtonFocus);
                if (RedlineMenuFocus.TakeAnyActivate(out _))
                {
                    MenuUiSfx.PlaySelect();
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }
                break;
        }
    }

    void TickTeachAxe()
    {
        if (combat?.Equipment == null) return;

        bool press3 = Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3);
        if (!axeEquipped && press3)
        {
            combat.Equipment.Select(ToolKind.ExtB);
            axeEquipped = true;
            combat.Equipment.AllowUse = true;
            // Space HUD prompt only while teaching the first dresser.
            showAxeKeyPrompt = true;
            body = RedlinePromptIcons.PreferPad
                ? "¡Bien! Acércate al primer mueble y usa R2/Cross para romperlo con el hacha."
                : "¡Bien! Acércate al primer mueble y pulsa Espacio para romperlo con el hacha.";
            GameplaySfx.NotifyBeatrizRadio(body);
        }

        if (!axeEquipped && combat.Equipment.ActiveTool == ToolKind.ExtB)
        {
            axeEquipped = true;
            combat.Equipment.AllowUse = true;
            showAxeKeyPrompt = true;
        }

        if (axeEquipped && combat.IsSwingingAxe)
            axeSwung = true;

        // Advance only after the first dresser is fully broken (Space teach target).
        bool firstCleared = teachDresser == null
            ? (axeEquipped && axeSwung && Time.time - phaseEnter > 0.6f)
            : teachDresser.IsDestroyed;

        if (axeEquipped && firstCleared)
        {
            showAxeKeyPrompt = false;
            UnlockFullCombat();
            Enter(Phase.ClearSmall);
        }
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
        showAxeKeyPrompt = false;
    }

    /// <summary>Freeze feet + tools; Enter still advances boss/Dante dialogue.</summary>
    void FreezeCombatForDialogue()
    {
        if (combat != null) combat.DialogueFrozen = true;
        if (combat?.Equipment == null) return;
        combat.Equipment.AllowUse = false;
        combat.Equipment.AllowHotkeys = false;
        combat.SetHoseAimEnabled(false);
        if (combat.Nozzle != null) combat.Nozzle.AllowModeToggle = false;
    }

    void UnlockWalkOnlyForPickup()
    {
        if (combat != null) combat.DialogueFrozen = false;
        if (combat?.Equipment == null) return;
        combat.Equipment.AllowUse = false;
        combat.Equipment.AllowHotkeys = false;
        combat.SetHoseAimEnabled(false);
    }

    void ApplyTeachAxeGates()
    {
        if (combat?.Equipment == null) return;
        var eq = combat.Equipment;
        eq.AllowUse = false;
        eq.AllowHotkeys = true;
        eq.AllowedSelectMask = 1 << 2;
        combat.SetHoseAimEnabled(false);
        if (combat.Nozzle != null) combat.Nozzle.AllowModeToggle = false;
        axeEquipped = false;
        axeSwung = false;
        showAxeKeyPrompt = true;
    }

    void Enter(Phase next)
    {
        phase = next;
        phaseEnter = Time.time;
        showDialogue = true;
        title = "Beatriz";
        showAxeKeyPrompt = false;
        showContinuePrompt = false;
        showPickupPrompt = false;

        switch (next)
        {
            case Phase.Intro:
                body = RedlinePromptIcons.PreferPad
                    ? "Nivel 2 — Casa habitación. Recarga agua en el hidrante (touchpad), rompe obstáculos con el hacha y apaga el foco de la entrada."
                    : "Nivel 2 — Casa habitación. Recarga agua en el hidrante junto al camión ([R]), rompe obstáculos con el hacha y apaga el foco de la entrada.";
                break;
            case Phase.TeachAxe:
                body = RedlinePromptIcons.PreferPad ? LineAxePad : LineAxe;
                ApplyTeachAxeGates();
                break;
            case Phase.ClearSmall:
                body = RedlinePromptIcons.PreferPad
                    ? "Apaga el foco pequeño para desbloquear la puerta. L1/R1 cambian herramienta; el hacha sigue en el ciclo."
                    : "Apaga el foco pequeño para desbloquear la puerta. Usa [1] manguera / [2] extintor; el hacha sigue en [3].";
                UnlockFullCombat();
                break;
            case Phase.DoorOpen:
                body = "¡Puerta libre! Avanza con cuidado: hay obstáculos y más fuego adentro. Rompe escombros con el hacha si bloquean el paso.";
                break;
            case Phase.RescueCivilian:
                body = RedlinePromptIcons.PreferPad
                    ? "¡Ese civil pide ayuda! Acércate, mantén el touchpad para rescatarlo y déjalo correr al camión."
                    : "¡Ese civil pide ayuda! Acércate, mantén [E] para rescatarlo y déjalo correr al camión.";
                break;
            case Phase.ClearMid:
                body = "Extingue el fuego de la sala. Cuando esté apagado, la puerta libre a la causa del incendio se abrirá.";
                break;
            case Phase.BossDoor:
                body = "¡Puerta libre a la causa del incendio! Cruza y entra a la sala…";
                break;
            case Phase.BossIntroChem:
                FreezeCombatForDialogue();
                title = "Dante";
                body = LineBossChem;
                showContinuePrompt = true;
                GameplaySfx.NotifyBossDialogStart();
                break;
            case Phase.BossIntroFire:
                FreezeCombatForDialogue();
                title = "Fuego";
                body = LineBossFire;
                showContinuePrompt = true;
                break;
            case Phase.BossIntroPickup:
                FreezeCombatForDialogue();
                title = "Dante";
                body = LineBossPickup;
                showContinuePrompt = true;
                if (classBPickup != null && !classBTaken)
                    classBPickup.SetActive(true);
                break;
            case Phase.BossIntroBattlecry:
                FreezeCombatForDialogue();
                title = "Dante";
                body = LineBossCry;
                showContinuePrompt = true;
                break;
            case Phase.BossAwaitPickup:
                UnlockWalkOnlyForPickup();
                title = "Dante";
                body = RedlinePromptIcons.PreferPad
                    ? "Toma el Extintor Clase B aquí en la sala — touchpad cerca del equipo."
                    : "Toma el Extintor Clase B aquí en la sala — [E] cerca del equipo.";
                showPickupPrompt = true;
                if (classBPickup != null && !classBTaken)
                    classBPickup.SetActive(true);
                break;
            case Phase.ClearBoss:
                body = "¡Cuidado con las chispas! Agua empeora Clase B — usa Extintor Tipo B [4]. Niebla enfría.";
                UnlockFullCombat();
                break;
            case Phase.Success:
                FreezeCombatForDialogue(); // lock move on win UI
                body = "Misión cumplida — civil a salvo y focos controlados. Buen trabajo, Dante.";
                LevelMedals.Evaluate(combat);
                GameplaySfx.NotifyLevelClear();
                // Beatriz radio after medals overlay (or immediately if none).
                if (!LevelMedals.OverlayActive)
                    GameplaySfx.NotifyBeatrizRadio(body);
                if (!endLogged)
                {
                    endLogged = true;
                    Debug.Log("[Redline] Level 2 SUCCESS medals=" + LevelMedals.EarnedCount);
                }
                break;
            case Phase.Defeat:
                FreezeCombatForDialogue();
                title = "Derrota";
                body = "Misión fallida. Reinicia el nivel para intentarlo de nuevo.";
                GameplaySfx.NotifyGameOver();
                if (!endLogged) { endLogged = true; Debug.Log("[Redline] Level 2 DEFEAT"); }
                break;
        }

        // Success handles Beatriz radio after medals; other Beatriz lines play here.
        if (showDialogue && title == "Beatriz" && next != Phase.Success)
            GameplaySfx.NotifyBeatrizRadio(body);
    }

    Texture2D ActivePortrait()
    {
        if (title == "Beatriz") return beatrizPortrait;
        if (title == "Dante") return dantePortrait;
        if (title == "Fuego") return firePortrait;
        return null;
    }

    void OnGUI()
    {
        GUI.depth = -80;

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
        bool hasPortrait = portrait != null && (title == "Beatriz" || title == "Dante" || title == "Fuego");
        float textW = w - pad * 2f - (hasPortrait ? 66f : 0f);
        var bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
        float bodyH = Mathf.Max(48f, bodyStyle.CalcHeight(new GUIContent(body), textW) + 4f);
        bool showPrompt = (phase == Phase.TeachAxe && showAxeKeyPrompt) || showContinuePrompt || showPickupPrompt;
        float promptH = showPrompt ? 30f : 0f;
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

        if (phase == Phase.TeachAxe && showAxeKeyPrompt)
            DrawAxeOprime(textLeft, rect.yMax - pad - 26f, rect.width - (textLeft - rect.x) - pad);
        else if (showPickupPrompt)
        {
            const float keyH = 24f;
            var tip = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            float cursor = textLeft;
            GUI.color = new Color(0.95f, 0.85f, 0.45f, 1f);
            string pickupTxt = RedlinePromptIcons.PreferPad
                ? "Acércate al Extintor Clase B y pulsa"
                : "Acércate al Extintor Clase B y pulsa [E] para tomarlo";
            float tw = tip.CalcSize(new GUIContent(pickupTxt)).x + 4f;
            GUI.Label(new Rect(cursor, rect.yMax - pad - 26f, tw, keyH), pickupTxt, tip);
            cursor += tw;
            GUI.color = Color.white;
            if (RedlinePromptIcons.PreferPad)
            {
                cursor = RedlinePromptIcons.Draw(cursor, rect.yMax - pad - 26f, keyH, RedlinePromptIcons.InteractIcon);
                GUI.color = new Color(0.95f, 0.85f, 0.45f, 1f);
                GUI.Label(new Rect(cursor, rect.yMax - pad - 26f, 120f, keyH), "para tomarlo", tip);
                GUI.color = Color.white;
            }
        }
        else if (showContinuePrompt)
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
        GUI.color = Color.white;
        cursor = RedlinePromptIcons.Draw(cursor, y, keyH, RedlinePromptIcons.ContinueIcon);
        GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
        GUI.Label(new Rect(cursor, y, suffixW, keyH), suffix, labelStyle);
        GUI.color = Color.white;
    }

    void DrawAxeOprime(float x, float y, float maxWidth)
    {
        const float keyH = 24f;
        var labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        bool pad = RedlinePromptIcons.PreferPad;
        const string prefix = "Oprime:";
        const string suffix = "para continuar";
        float prefixW = labelStyle.CalcSize(new GUIContent(prefix)).x + 4f;
        float suffixW = labelStyle.CalcSize(new GUIContent(suffix)).x + 4f;
        float oW = labelStyle.CalcSize(new GUIContent("luego")).x + 8f;

        float cursor = x;
        GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
        GUI.Label(new Rect(cursor, y, prefixW, keyH), prefix, labelStyle);
        cursor += prefixW;
        GUI.color = Color.white;

        Texture2D first = axeEquipped
            ? RedlinePromptIcons.UseToolIcon
            : (pad ? RedlinePromptIcons.R1 : iconKey3);
        cursor = RedlinePromptIcons.Draw(cursor, y, keyH, first);

        if (!axeEquipped)
        {
            GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
            GUI.Label(new Rect(cursor, y, oW, keyH), "luego", labelStyle);
            cursor += oW;
            GUI.color = Color.white;
            cursor = RedlinePromptIcons.Draw(cursor, y, keyH, RedlinePromptIcons.UseToolIcon);
        }

        if (cursor + suffixW < x + maxWidth)
        {
            GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
            GUI.Label(new Rect(cursor, y, suffixW, keyH), suffix, labelStyle);
        }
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
            var next = new Rect(Screen.width * 0.5f - bw - gap * 0.5f, cy - 20f, bw, 44f);
            var restart = new Rect(Screen.width * 0.5f + gap * 0.5f, cy - 20f, bw, 44f);
            if (RedlineMenuFocus.IsFocused(0)) RedlineMenuFocus.DrawFocusFrame(next);
            if (RedlineMenuFocus.IsFocused(1)) RedlineMenuFocus.DrawFocusFrame(restart);
            if (RedlineUiCards.Button(next, "Siguiente nivel", btnStyle))
            {
                Time.timeScale = 1f;
                if (Application.CanStreamedLevelBeLoaded(MainMenuController.Level3Scene))
                    SceneManager.LoadScene(MainMenuController.Level3Scene);
                else if (Application.CanStreamedLevelBeLoaded(MainMenuController.SceneName))
                    SceneManager.LoadScene(MainMenuController.SceneName);
                else
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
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
