using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 1 tutorial: large Beatriz/Dante dialogue overlay + hard action gates per beat.
/// </summary>
[DefaultExecutionOrder(-100)]
public class TutorialDirector : MonoBehaviour
{
    public enum Step
    {
        Equip = 0,
        Nozzle = 1,
        Aim = 2,
        ExplainPsi = 3,
        ExplainO2 = 4,
        ExplainSuit = 5,
        HydrantRefill = 6,
        AttackFire = 7,
        Success = 8,
        Defeat = 9
    }

    public enum DialogueSpeaker
    {
        None = 0,
        Beatriz = 1,
        Dante = 2
    }

    const string NameBeatriz = "Beatriz";
    const string NameDante = "Dante";

    // Literary Level 1 lines (2ª entrega) — keyboard copy (pad variants resolved at draw time).
    const string LineEquip =
        "¡Bienvenido al turno, Dante! Antes de salir a servicio repasemos tu equipo. Presiona [1] para equipar tu manguera de alta presión y [2] para cambiar a tu extintor.";
    const string LineEquipPad =
        "¡Bienvenido al turno, Dante! Antes de salir a servicio repasemos tu equipo. Desplázate por los slots de herramientas con:";
    const string LineNozzle =
        "Usa las teclas [Q] y [E] para alternar la boquilla de tu manguera: el modo Chorro tiene largo alcance y potencia directa, mientras que el modo Cono o Niebla cubre un área amplia para enfriar el ambiente y protegerte del calor.";
    const string LineNozzlePad =
        "Usa Cuadrado y Triángulo en el mando para alternar la boquilla: Chorro (largo alcance) o Niebla/cono (área amplia para enfriar y protegerte del calor).";
    const string LineAimAttack =
        "Apunta hacia arriba o hacia abajo con [W] y [S]. Ahora apaga ese foco de incendio frente al camión.";
    const string LineAimAttackPad =
        "Apunta con el stick o D-pad arriba/abajo. Usa la herramienta (R2 / Cross) y apaga ese foco frente al camión.";

    // Teaching lines (Beatriz) — PSI / O2 / traje / hidrante.
    const string LinePsi =
        "Mira el PSI en tu HUD: es la presión del agua en la bomba. Con el tanque lleno tendrás más presión y mejor alcance; si el agua baja, el PSI cae y el chorro pierde fuerza.";
    const string LineO2 =
        "Tu oxígeno (O2) se consume al trabajar y cerca del humo o del calor. Si llega a cero no podrás continuar. Vigílalo en azul en el HUD.";
    const string LineSuit =
        "La resistencia del traje baja cuando el calor sube. Las zonas van de Seguro a Peligro; sobre 260°C el traje sufre daño serio. Usa niebla para enfriar y retira si es necesario.";
    const string LineHydrant =
        "Acércate al hidrante junto a la unidad y mantén [R] (o el touchpad del mando) para cargar agua al tanque. Espera a que el abastecimiento suba el nivel de AGUA antes de volver al fuego.";
    const string LineHydrantPad =
        "Acércate al hidrante junto a la unidad y mantén el touchpad del DualShock para cargar agua al tanque. Espera a que el abastecimiento suba el nivel de AGUA antes de volver al fuego.";
    const string LineWin =
        "¡Excelente trabajo! Acaba de entrar un reporte urgente: incendio en casa habitación. Sube a la unidad — siguiente: Nivel 2.";

    [SerializeField] FirefighterCombatController combat;
    [SerializeField] FireSource targetFire;
    [SerializeField] HydrantInteractable hydrant;
    [SerializeField] float minStepSeconds = 1.4f;
    [SerializeField] float endDialogueHoldSeconds = 4f;
    [SerializeField] Texture2D beatrizPortrait;
    [SerializeField] Texture2D dantePortrait;
    [SerializeField] Texture2D iconKeySpace;
    [SerializeField] Texture2D iconKeyEnter;
    [SerializeField] Texture2D iconKey1;
    [SerializeField] Texture2D iconKey2;
    [SerializeField] Texture2D iconKey3;
    [SerializeField] Texture2D iconKey4;

    Step step = Step.Equip;
    DialogueSpeaker speaker = DialogueSpeaker.None;
    string dialogueTitle = "";
    string dialogueBody = "";
    bool showSpaceTip;
    bool showContinueTip;
    bool choseHose = true;
    float stepEnterTime;
    bool aimDemoDone;
    float peakAimAbs;
    bool endLogged;
    int endButtonFocus;
    float hydrantLitersAtEnter;
    bool hydrantRefillDone;
    bool dialogueVisible = true;
    bool endDialogueDismissed;

    public Step CurrentStep => step;
    public bool IsComplete => step == Step.Success;
    public bool IsDefeat => step == Step.Defeat;

    Texture2D ActivePortrait =>
        speaker switch
        {
            DialogueSpeaker.Beatriz => beatrizPortrait,
            DialogueSpeaker.Dante => dantePortrait,
            _ => null
        };

    bool HasCharacterPortrait =>
        speaker == DialogueSpeaker.Beatriz || speaker == DialogueSpeaker.Dante;

    public void Bind(FirefighterCombatController c, FireSource fire, HydrantInteractable hydrantRef = null)
    {
        combat = c;
        targetFire = fire;
        hydrant = hydrantRef;
    }

    void Awake()
    {
        if (beatrizPortrait == null)
            beatrizPortrait = Resources.Load<Texture2D>("UI/BeatrizPortrait");
        if (dantePortrait == null)
            dantePortrait = Resources.Load<Texture2D>("UI/DantePortrait");
    }

    void Start()
    {
        LevelMedals.ResetForLevel();
        if (combat == null)
            combat = FindObjectOfType<FirefighterCombatController>();
        if (hydrant == null)
            hydrant = FindObjectOfType<HydrantInteractable>();
        if (hydrant != null)
            hydrant.SpanishLabels = true;
        if (targetFire == null)
        {
            var fires = FindObjectsOfType<FireSource>();
            for (int i = 0; i < fires.Length; i++)
            {
                if (fires[i].Class == FireClass.A)
                {
                    targetFire = fires[i];
                    break;
                }
            }
        }

        EnterStep(Step.Equip);
    }

    bool CanAdvance => Time.time - stepEnterTime >= minStepSeconds;

    void Update()
    {
        if (combat == null) return;

        // Block Cross-as-tool only on explain/end confirms — NOT Aim (needs Cross/R2 to practice aim).
        bool blockCrossTool =
            LevelMedals.OverlayActive
            || step == Step.ExplainPsi
            || step == Step.ExplainO2
            || step == Step.ExplainSuit
            || step == Step.Success
            || step == Step.Defeat;
        RedlineGamepad.SetDialogueBlocksCrossTool(blockCrossTool);

        ApplyGatesForCurrentStep();

        if (step != Step.Success && step != Step.Defeat)
        {
            if (combat.Oxygen != null && combat.Oxygen.Failed)
            {
                EnterStep(Step.Defeat);
                return;
            }
            if (combat.Heat != null && combat.Heat.Failed)
            {
                EnterStep(Step.Defeat);
                return;
            }
        }

        switch (step)
        {
            case Step.Equip: TickEquip(); break;
            case Step.Nozzle: TickNozzle(); break;
            case Step.Aim: TickAim(); break;
            case Step.ExplainPsi:
            case Step.ExplainO2:
            case Step.ExplainSuit:
                TickExplainAdvance(NextAfterExplain(step));
                break;
            case Step.HydrantRefill: TickHydrant(); break;
            case Step.AttackFire: TickAttack(); break;
            case Step.Success:
                LockPlayerForEndMenu();
                if (LevelMedals.OverlayActive)
                {
                    if (LevelMedals.TickOverlayInput())
                        GameplaySfx.NotifyBeatrizRadio(dialogueBody);
                    break;
                }
                // Pad only navigates end menu (no walk/tool).
                RedlineMenuFocus.TickHorizontal(2, ref endButtonFocus);
                if (RedlineMenuFocus.TakeAnyActivate(out int sIdx))
                {
                    MenuUiSfx.PlaySelect();
                    if (sIdx == 0) TryLoadLevel2();
                    else RestartLevel();
                }
                break;
            case Step.Defeat:
                LockPlayerForEndMenu();
                RedlineMenuFocus.Tick(1, ref endButtonFocus);
                if (RedlineMenuFocus.TakeAnyActivate(out _))
                {
                    MenuUiSfx.PlaySelect();
                    RestartLevel();
                }
                break;
        }
    }

    static void TryLoadLevel2()
    {
        const string level2 = "Level2_House";
        if (Application.CanStreamedLevelBeLoaded(level2))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(level2);
            return;
        }
        Debug.LogWarning("[Redline] Level2_House not in Build Settings — staying on Level 1 restart UI.");
    }

    void DismissEndDialogue()
    {
        endDialogueDismissed = true;
        dialogueVisible = false;
        ClearDialogue();
    }

    void ClearDialogue()
    {
        speaker = DialogueSpeaker.None;
        dialogueTitle = "";
        dialogueBody = "";
        showSpaceTip = false;
        showContinueTip = false;
    }

    static Step NextAfterExplain(Step s) => s switch
    {
        Step.ExplainPsi => Step.ExplainO2,
        Step.ExplainO2 => Step.ExplainSuit,
        _ => Step.HydrantRefill
    };

    void ApplyGatesForCurrentStep()
    {
        var eq = combat.Equipment;
        var nozzle = combat.Nozzle;
        if (eq == null) return;

        // Defaults: lock everything; unlock per beat.
        eq.AllowUse = false;
        eq.AllowHotkeys = false;
        eq.AllowedSelectMask = 0;
        if (nozzle != null) nozzle.AllowModeToggle = false;
        if (hydrant != null) hydrant.AllowInteract = false;
        combat.SetHoseAimEnabled(false);

        switch (step)
        {
            case Step.Equip:
                eq.AllowHotkeys = true;
                eq.AllowedSelectMask = (1 << 0) | (1 << 1); // 1 manguera, 2 extintor
                break;

            case Step.Nozzle:
                if (nozzle != null) nozzle.AllowModeToggle = true;
                break;

            case Step.Aim:
                combat.SetHoseAimEnabled(true);
                // Space held aims without spraying (AllowUse stays false).
                break;

            case Step.ExplainPsi:
            case Step.ExplainO2:
            case Step.ExplainSuit:
                break;

            case Step.HydrantRefill:
                if (hydrant != null) hydrant.AllowInteract = true;
                break;

            case Step.AttackFire:
                eq.AllowUse = true;
                eq.AllowHotkeys = true;
                eq.AllowedSelectMask = (1 << 0) | (1 << 1);
                if (nozzle != null) nozzle.AllowModeToggle = true;
                combat.SetHoseAimEnabled(true);
                // Keep hydrant usable for repeat refills during the fight (was locked after teach beat).
                if (hydrant != null) hydrant.AllowInteract = true;
                break;

            case Step.Success:
            case Step.Defeat:
                LockPlayerForEndMenu();
                break;
        }
    }

    /// <summary>Win/defeat UI: freeze keyboard+pad movement; pad only drives end-menu focus.</summary>
    void LockPlayerForEndMenu()
    {
        if (combat == null) return;
        combat.DialogueFrozen = true;
        if (combat.Equipment == null) return;
        combat.Equipment.AllowUse = false;
        combat.Equipment.AllowHotkeys = false;
        combat.SetHoseAimEnabled(false);
        if (combat.Nozzle != null) combat.Nozzle.AllowModeToggle = false;
    }

    void TickEquip()
    {
        if (!CanAdvance) return;

        // Keyboard 1/2 or pad L1/R1 (same as tool select).
        bool press1 = Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)
                      || RedlineGamepad.ToolPrevDown();
        bool press2 = Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)
                      || RedlineGamepad.ToolNextDown();
        if (!press1 && !press2) return;

        choseHose = press1;
        if (press1) combat.Equipment.Select(ToolKind.Hose);
        else combat.Equipment.Select(ToolKind.ExtA);

        if (choseHose)
            EnterStep(Step.Nozzle);
        else
            // Extintor skips nozzle/aim; still teach HUD then hydrant then attack.
            EnterStep(Step.ExplainPsi);
    }

    void TickNozzle()
    {
        if (!CanAdvance) return;

        // Keyboard Q/E, scroll, or pad Square/Triangle (CHORRO / NIEBLA).
        bool toggleQ = Input.GetKeyDown(KeyCode.Q) || Input.mouseScrollDelta.y > 0.01f
                       || RedlineGamepad.NozzleChorroDown();
        bool toggleE = Input.GetKeyDown(KeyCode.E) || Input.mouseScrollDelta.y < -0.01f
                       || RedlineGamepad.NozzleNieblaDown();
        if (!toggleQ && !toggleE) return;

        if (toggleE)
            combat.Nozzle.SetMode(NozzleMode.Fog);
        else
            combat.Nozzle.SetMode(NozzleMode.Straight);

        EnterStep(Step.Aim);
    }

    void TickAim()
    {
        // Space or pad Cross/R2 (ToolUse) while aiming counts toward the demo gate.
        if (Input.GetKey(KeyCode.Space) || RedlineGamepad.ToolUseHeld())
            peakAimAbs = Mathf.Max(peakAimAbs, Mathf.Abs(combat.AimPitch));
        if (peakAimAbs >= 0.2f)
            aimDemoDone = true;

        // Continue: Enter/Space/Cross/Options.
        bool confirm = RedlineGamepad.DialogueConfirmDown();
        bool longWait = Time.time - stepEnterTime >= minStepSeconds + 5f;
        if (CanAdvance && ((aimDemoDone && (confirm || Time.time - stepEnterTime >= minStepSeconds + 1.2f)) || longWait))
            EnterStep(Step.ExplainPsi);
    }

    void TickExplainAdvance(Step next)
    {
        if (!CanAdvance) return;
        // Enter / Space / Cross / Options advance PSI·O2·suit lines.
        if (RedlineGamepad.DialogueConfirmDown())
            EnterStep(next);
    }

    void TickHydrant()
    {
        if (combat.Truck == null) return;

        if (combat.Truck.IsSupplying || combat.Truck.Liters > hydrantLitersAtEnter + 40f)
            hydrantRefillDone = true;

        if (hydrantRefillDone && combat.Truck.Liters >= Mathf.Min(combat.Truck.MaxLiters - 5f, hydrantLitersAtEnter + 80f))
        {
            EnterStep(Step.AttackFire);
            return;
        }

        // Soft complete: tank nearly full or clear progress after hold.
        if (CanAdvance && hydrantRefillDone &&
            (combat.Truck.Normalized >= 0.85f || combat.Truck.Liters >= hydrantLitersAtEnter + 60f))
            EnterStep(Step.AttackFire);
    }

    void TickAttack()
    {
        // Hide Beatriz panel once combat starts — do not keep aim line stuck on screen.
        if (dialogueVisible && Time.time - stepEnterTime >= 2.2f)
            DismissEndDialogue();

        var tool = combat.Equipment.ActiveTool;
        if (tool != ToolKind.Hose && tool != ToolKind.ExtA)
        {
            dialogueVisible = true;
            SetSystemLine("Herramienta incorrecta",
                RedlinePromptIcons.PreferPad
                    ? "Clase A → manguera / extintor (L1·R1)."
                    : "Clase A → manguera [1] o extintor [2].");
        }
        else if (dialogueVisible && dialogueTitle == "Herramienta incorrecta")
        {
            // Clear system tip when tool is correct again.
            ClearDialogue();
            dialogueVisible = false;
        }

        if (targetFire != null && targetFire.IsExtinguished)
            EnterStep(Step.Success);
        else if (combat.CountExtinguished() > 0)
            EnterStep(Step.Success);
    }

    void EnterStep(Step next)
    {
        step = next;
        stepEnterTime = Time.time;
        aimDemoDone = false;
        peakAimAbs = 0f;
        hydrantRefillDone = false;
        endDialogueDismissed = false;
        dialogueVisible = true;

        switch (next)
        {
            case Step.Equip:
                SetDialogueLine(DialogueSpeaker.Beatriz, EquipBody(), spaceTip: false, continueTip: false);
                break;

            case Step.Nozzle:
                SetDialogueLine(DialogueSpeaker.Beatriz, NozzleBody(), spaceTip: false, continueTip: false);
                if (combat?.Nozzle != null) combat.Nozzle.SetMode(NozzleMode.Straight);
                if (combat?.Equipment != null) combat.Equipment.Select(ToolKind.Hose);
                break;

            case Step.Aim:
                SetDialogueLine(DialogueSpeaker.Beatriz, AimBody(), spaceTip: true, continueTip: false);
                break;

            case Step.ExplainPsi:
                SetDialogueLine(DialogueSpeaker.Beatriz, LinePsi, spaceTip: false, continueTip: true);
                break;

            case Step.ExplainO2:
                SetDialogueLine(DialogueSpeaker.Beatriz, LineO2, spaceTip: false, continueTip: true);
                break;

            case Step.ExplainSuit:
                SetDialogueLine(DialogueSpeaker.Beatriz, LineSuit, spaceTip: false, continueTip: true);
                break;

            case Step.HydrantRefill:
                SetDialogueLine(DialogueSpeaker.Beatriz, HydrantBody(), spaceTip: false, continueTip: false);
                if (combat?.Truck != null)
                {
                    // Drain so refill teach is meaningful.
                    float target = Mathf.Min(120f, combat.Truck.MaxLiters * 0.22f);
                    combat.Truck.SetLiters(target);
                    hydrantLitersAtEnter = combat.Truck.Liters;
                }
                break;

            case Step.AttackFire:
                // Brief reminder then auto-hide (TickAttack) so combat UI stays clear.
                SetDialogueLine(DialogueSpeaker.Beatriz, AimBody(), spaceTip: true, continueTip: false);
                if (combat?.Equipment != null)
                {
                    if (choseHose) combat.Equipment.Select(ToolKind.Hose);
                    else combat.Equipment.Select(ToolKind.ExtA);
                }
                break;

            case Step.Success:
                LockPlayerForEndMenu();
                LevelMedals.Evaluate(combat);
                // Prepare Beatriz line; delay radio until medals overlay is dismissed (or skipped).
                speaker = DialogueSpeaker.Beatriz;
                dialogueTitle = NameBeatriz;
                dialogueBody = LineWin;
                showSpaceTip = false;
                showContinueTip = false;
                dialogueVisible = true;
                if (!LevelMedals.OverlayActive)
                    GameplaySfx.NotifyBeatrizRadio(dialogueBody);
                if (!endLogged)
                {
                    endLogged = true;
                    Debug.Log("[Redline] Level 1 SUCCESS medals=" + LevelMedals.EarnedCount);
                }
                break;

            case Step.Defeat:
                LockPlayerForEndMenu();
                string reason = "Misión fallida.";
                if (combat?.Oxygen != null && combat.Oxygen.Failed)
                    reason = "O2 vacío — sin aire no puedes seguir.";
                else if (combat?.Heat != null && combat.Heat.Failed)
                    reason = combat.Heat.SuitHp <= 0.01f
                        ? $"Peligro (>{combat.Heat.PeligroThreshold:0}°C) — el traje no aguantó."
                        : $"Peligro térmico (>{combat.Heat.PeligroThreshold:0}°C) — retira o usa niebla.";
                SetSystemLine("Derrota", reason + "\nReinicia el nivel para intentarlo de nuevo.");
                GameplaySfx.NotifyGameOver();
                if (!endLogged)
                {
                    endLogged = true;
                    Debug.Log("[Redline] Level 1 DEFEAT");
                }
                break;
        }

        if (combat != null)
            ApplyGatesForCurrentStep();
    }

    void SetDialogueLine(DialogueSpeaker who, string body, bool spaceTip, bool continueTip)
    {
        speaker = who;
        dialogueTitle = who switch
        {
            DialogueSpeaker.Beatriz => NameBeatriz,
            DialogueSpeaker.Dante => NameDante,
            _ => ""
        };
        dialogueBody = body;
        showSpaceTip = spaceTip;
        showContinueTip = continueTip;
        if (who == DialogueSpeaker.Beatriz)
            GameplaySfx.NotifyBeatrizRadio(body);
    }

    void SetSystemLine(string title, string body)
    {
        speaker = DialogueSpeaker.None;
        dialogueTitle = title;
        dialogueBody = body;
        showSpaceTip = false;
        showContinueTip = false;
    }

    static string EquipBody() => RedlinePromptIcons.PreferPad ? LineEquipPad : LineEquip;
    static string NozzleBody() => RedlinePromptIcons.PreferPad ? LineNozzlePad : LineNozzle;
    static string AimBody() => RedlinePromptIcons.PreferPad ? LineAimAttackPad : LineAimAttack;
    static string HydrantBody() => RedlinePromptIcons.PreferPad ? LineHydrantPad : LineHydrant;

    void EnsureKeyIcons()
    {
        RedlinePromptIcons.Ensure();
        if (iconKeySpace == null) iconKeySpace = RedlinePromptIcons.KeySpace;
        if (iconKeyEnter == null) iconKeyEnter = RedlinePromptIcons.KeyEnter;
        if (iconKey1 == null) iconKey1 = RedlinePromptIcons.Key1;
        if (iconKey2 == null) iconKey2 = RedlinePromptIcons.Key2;
        if (iconKey3 == null) iconKey3 = RedlinePromptIcons.Key3;
        if (iconKey4 == null) iconKey4 = RedlinePromptIcons.Key4;
    }

    /// <summary>Refresh pad/keyboard copy if a DualShock is plugged mid-step.</summary>
    void RefreshPadAwareBody()
    {
        if (!dialogueVisible || speaker != DialogueSpeaker.Beatriz) return;
        string next = step switch
        {
            Step.Equip => EquipBody(),
            Step.Nozzle => NozzleBody(),
            Step.Aim => AimBody(),
            Step.AttackFire => AimBody(),
            Step.HydrantRefill => HydrantBody(),
            _ => null
        };
        if (next != null && dialogueBody != next)
            dialogueBody = next;
    }

    void OnGUI()
    {
        // Lower depth = drawn later / on top (IMGUI sort order).
        GUI.depth = -80;
        EnsureKeyIcons();

        if (step == Step.Success)
        {
            if (LevelMedals.OverlayActive)
            {
                LevelMedals.DrawOverlay();
                return;
            }
            if (dialogueVisible && !string.IsNullOrEmpty(dialogueTitle))
                DrawDialogueOverlay();
            DrawEndButtons();
            return;
        }

        if (step == Step.Defeat)
        {
            if (dialogueVisible && !string.IsNullOrEmpty(dialogueTitle))
                DrawDialogueOverlay();
            DrawEndButtons();
            return;
        }

        if (!dialogueVisible || string.IsNullOrEmpty(dialogueTitle))
            return;

        DrawDialogueOverlay();
    }

    void DrawDialogueOverlay()
    {
        RefreshPadAwareBody();
        // Top panel — height grows so Beatriz body text is never truncated.
        var portrait = ActivePortrait;
        float portraitSize = HasCharacterPortrait && portrait != null ? 64f : 0f;
        float w = Mathf.Min(560f, Screen.width - 240f);
        float pad = 10f;
        float textWidthGuess = w - pad * 2f - (portraitSize > 0f ? portraitSize + 10f : 0f);

        var bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true
        };

        float titleH = 22f;
        float bodyH = Mathf.Max(48f, bodyStyle.CalcHeight(new GUIContent(dialogueBody ?? ""), textWidthGuess) + 4f);
        float footerH = 16f;
        bool showEquipKeys = step == Step.Equip;
        bool showNozzleKeys = step == Step.Nozzle;
        bool showHydrantPrompt = step == Step.HydrantRefill && RedlinePromptIcons.PreferPad;
        bool showOprime = showSpaceTip || showContinueTip || showEquipKeys || showNozzleKeys || showHydrantPrompt;
        float promptH = showOprime ? 32f : 0f;
        float contentH = pad + titleH + 4f + bodyH + promptH + footerH + pad;
        float h = Mathf.Max(contentH, portraitSize > 0f ? portraitSize + pad * 2f + promptH : 0f);

        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, 10f, w, h);

        RedlineUiCards.DrawCard(rect, accentLeft: true);

        float textLeft = rect.x + pad;
        float textWidth = rect.width - pad * 2f;

        if (portraitSize > 0f)
        {
            var pRect = new Rect(rect.x + pad, rect.y + pad, portraitSize, portraitSize);
            GUI.color = Color.white;
            GUI.DrawTexture(pRect, portrait, ScaleMode.ScaleToFit, true);
            textLeft = pRect.xMax + 10f;
            textWidth = rect.xMax - pad - textLeft;
        }

        RedlineUiCards.DrawSectionHeader(new Rect(textLeft, rect.y + pad, textWidth, titleH), dialogueTitle, 14);
        bodyStyle.normal.textColor = RedlineUiCards.CreamText;
        GUI.Label(new Rect(textLeft, rect.y + pad + titleH + 2f, textWidth, bodyH), dialogueBody, bodyStyle);

        // Inside the card: keyboard keys or DualShock button icons.
        if (showOprime)
        {
            float promptY = rect.yMax - footerH - promptH;
            DrawOprimeLineInside(textLeft, promptY, textWidth, showEquipKeys, showNozzleKeys, showHydrantPrompt);
        }

        string footer = step switch
        {
            Step.Equip => "● ○ ○ ○ ○ ○ ○ ○",
            Step.Nozzle => "○ ● ○ ○ ○ ○ ○ ○",
            Step.Aim => "○ ○ ● ○ ○ ○ ○ ○",
            Step.ExplainPsi => "○ ○ ○ ● ○ ○ ○ ○",
            Step.ExplainO2 => "○ ○ ○ ○ ● ○ ○ ○",
            Step.ExplainSuit => "○ ○ ○ ○ ○ ● ○ ○",
            Step.HydrantRefill => "○ ○ ○ ○ ○ ○ ● ○",
            Step.AttackFire => "○ ○ ○ ○ ○ ○ ○ ●",
            _ => ""
        };
        var foot = new GUIStyle(bodyStyle) { fontSize = 10, alignment = TextAnchor.LowerRight };
        GUI.Label(new Rect(rect.x + 10f, rect.yMax - 16f, rect.width - 20f, 14f), footer, foot);
    }

    /// <summary>
    /// Inline prompt row: keyboard key PNGs, or DualShock button icons when a pad is connected.
    /// </summary>
    void DrawOprimeLineInside(float x, float y, float maxWidth, bool equipKeys, bool nozzleKeys, bool hydrantPad)
    {
        const float keyH = 24f;
        var labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        bool pad = RedlinePromptIcons.PreferPad;
        // Equip+pad: body already ends with "con:" — icons only, no Oprime prefix.
        bool bareIcons = equipKeys && pad;
        string prefix = bareIcons ? "" : "Oprime:";
        string suffix = bareIcons
            ? ""
            : hydrantPad
                ? "mantén para cargar"
                : nozzleKeys
                    ? "para cambiar boquilla"
                    : "para continuar";
        float prefixW = string.IsNullOrEmpty(prefix) ? 0f : labelStyle.CalcSize(new GUIContent(prefix)).x + 4f;
        float suffixW = string.IsNullOrEmpty(suffix) ? 0f : labelStyle.CalcSize(new GUIContent(suffix)).x + 4f;
        float oW = labelStyle.CalcSize(new GUIContent("o")).x + 6f;

        float cursor = x;
        if (!string.IsNullOrEmpty(prefix))
        {
            GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
            GUI.Label(new Rect(cursor, y, prefixW, keyH), prefix, labelStyle);
            cursor += prefixW;
        }
        GUI.color = Color.white;

        if (equipKeys)
        {
            Texture2D a = pad ? RedlinePromptIcons.L1 : iconKey1;
            Texture2D b = pad ? RedlinePromptIcons.R1 : iconKey2;
            cursor = RedlinePromptIcons.Draw(cursor, y, keyH, a);
            GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
            GUI.Label(new Rect(cursor, y, oW, keyH), "o", labelStyle);
            cursor += oW;
            GUI.color = Color.white;
            cursor = RedlinePromptIcons.Draw(cursor, y, keyH, b);
        }
        else if (nozzleKeys)
        {
            Texture2D a = pad ? RedlinePromptIcons.Square : null;
            Texture2D b = pad ? RedlinePromptIcons.Triangle : null;
            if (a != null || b != null)
            {
                cursor = RedlinePromptIcons.Draw(cursor, y, keyH, a);
                GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
                GUI.Label(new Rect(cursor, y, oW, keyH), "o", labelStyle);
                cursor += oW;
                GUI.color = Color.white;
                cursor = RedlinePromptIcons.Draw(cursor, y, keyH, b);
            }
            else
            {
                // Keyboard nozzle gate: Q / E text (no dedicated key PNGs).
                GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
                GUI.Label(new Rect(cursor, y, 48f, keyH), "[Q] o [E]", labelStyle);
                cursor += 56f;
                GUI.color = Color.white;
            }
        }
        else if (hydrantPad)
        {
            cursor = RedlinePromptIcons.Draw(cursor, y, keyH, RedlinePromptIcons.InteractIcon);
        }
        else
        {
            Texture2D key = null;
            if (showContinueTip) key = RedlinePromptIcons.ContinueIcon;
            else if (showSpaceTip) key = RedlinePromptIcons.UseToolIcon;
            cursor = RedlinePromptIcons.Draw(cursor, y, keyH, key);
        }

        if (!string.IsNullOrEmpty(suffix))
        {
            GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
            if (cursor + suffixW > x + maxWidth)
                cursor = Mathf.Max(x, x + maxWidth - suffixW);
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
        if (step == Step.Success)
        {
            var next = new Rect(Screen.width * 0.5f - bw - gap * 0.5f, cy - 20f, bw, 44f);
            var restart = new Rect(Screen.width * 0.5f + gap * 0.5f, cy - 20f, bw, 44f);
            if (RedlineMenuFocus.IsFocused(0)) RedlineMenuFocus.DrawFocusFrame(next);
            if (RedlineMenuFocus.IsFocused(1)) RedlineMenuFocus.DrawFocusFrame(restart);
            if (RedlineUiCards.Button(next, "Siguiente nivel", btnStyle))
                TryLoadLevel2();
            if (RedlineUiCards.Button(restart, "Reiniciar", btnStyle))
                RestartLevel();
        }
        else
        {
            var btnOnly = new Rect(Screen.width * 0.5f - bw * 0.5f, cy - 20f, bw, 44f);
            if (RedlineMenuFocus.IsFocused(0)) RedlineMenuFocus.DrawFocusFrame(btnOnly);
            if (RedlineUiCards.Button(btnOnly, "Reiniciar", btnStyle))
                RestartLevel();
        }
    }

    public static void RestartLevel()
    {
        Time.timeScale = 1f;
        string scene = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(scene);
    }
}
