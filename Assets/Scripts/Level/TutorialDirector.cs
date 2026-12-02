using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 1 tutorial: large Beatriz/Dante dialogue overlay + hard action gates per beat.
/// </summary>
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

    // Literary Level 1 lines (2ª entrega).
    const string LineEquip =
        "¡Bienvenido al turno, Dante! Antes de salir a servicio repasemos tu equipo. Presiona [1] para equipar tu manguera de alta presión y [2] para cambiar a tu extintor.";
    const string LineNozzle =
        "Usa las teclas [Q] y [E] para alternar la boquilla de tu manguera: el modo Chorro tiene largo alcance y potencia directa, mientras que el modo Cono o Niebla cubre un área amplia para enfriar el ambiente y protegerte del calor.";
    const string LineAimAttack =
        "Apunta hacia arriba o hacia abajo con [W] y [S]. Ahora apaga ese foco de incendio frente al camión.";

    // Teaching lines (Beatriz) — PSI / O2 / traje / hidrante.
    const string LinePsi =
        "Mira el PSI en tu HUD: es la presión del agua en la bomba. Con el tanque lleno tendrás más presión y mejor alcance; si el agua baja, el PSI cae y el chorro pierde fuerza.";
    const string LineO2 =
        "Tu oxígeno (O2) se consume al trabajar y cerca del humo o del calor. Si llega a cero no podrás continuar. Vigílalo en azul en el HUD.";
    const string LineSuit =
        "La resistencia del traje baja cuando el calor sube. Las zonas van de Seguro a Peligro; sobre 260°C el traje sufre daño serio. Usa niebla para enfriar y retira si es necesario.";
    const string LineHydrant =
        "Acércate al hidrante junto a la unidad y mantén [E] (o [R]) para cargar agua al tanque. Espera a que el abastecimiento suba el nivel de AGUA antes de volver al fuego.";
    const string LineWin =
        "¡Excelente trabajo! Acaba de entrar un reporte urgente: incendio en casa habitación. Sube a la unidad — siguiente: Nivel 2 (preliminar / WIP).";

    const string SpaceTip = "Espacio = usar herramienta · Espacio+[W]/[S] apunta";
    const string ContinueTip = "Pulsa Enter para continuar";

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
            case Step.Defeat:
                if (combat.Equipment != null)
                    combat.Equipment.AllowUse = false;
                TickEndAutoDismiss();
                break;
        }
    }

    void TickEndAutoDismiss()
    {
        if (endDialogueDismissed) return;
        // Last Beatriz line (Success) / defeat copy: show briefly, then auto-hide — no close button.
        float hold = step == Step.Success ? endDialogueHoldSeconds : Mathf.Max(2.2f, minStepSeconds + 0.6f);
        if (Time.time - stepEnterTime >= hold)
        {
            DismissEndDialogue();
            if (step == Step.Success)
                TryLoadLevel2();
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
                break;

            case Step.Success:
            case Step.Defeat:
                break;
        }
    }

    void TickEquip()
    {
        if (!CanAdvance) return;

        bool press1 = Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1);
        bool press2 = Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2);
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

        bool toggleQ = Input.GetKeyDown(KeyCode.Q) || Input.mouseScrollDelta.y > 0.01f;
        bool toggleE = Input.GetKeyDown(KeyCode.E) || Input.mouseScrollDelta.y < -0.01f;
        if (!toggleQ && !toggleE) return;

        if (toggleE)
            combat.Nozzle.SetMode(NozzleMode.Fog);
        else
            combat.Nozzle.SetMode(NozzleMode.Straight);

        EnterStep(Step.Aim);
    }

    void TickAim()
    {
        if (Input.GetKey(KeyCode.Space))
            peakAimAbs = Mathf.Max(peakAimAbs, Mathf.Abs(combat.AimPitch));
        if (peakAimAbs >= 0.2f)
            aimDemoDone = true;

        bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        bool longWait = Time.time - stepEnterTime >= minStepSeconds + 5f;
        if (CanAdvance && ((aimDemoDone && (confirm || Time.time - stepEnterTime >= minStepSeconds + 1.2f)) || longWait))
            EnterStep(Step.ExplainPsi);
    }

    void TickExplainAdvance(Step next)
    {
        if (!CanAdvance) return;
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
            Input.GetKeyDown(KeyCode.Space))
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
            SetSystemLine("Herramienta incorrecta", "Clase A → manguera [1] o extintor [2].");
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
                SetDialogueLine(DialogueSpeaker.Beatriz, LineEquip, spaceTip: false, continueTip: false);
                break;

            case Step.Nozzle:
                SetDialogueLine(DialogueSpeaker.Beatriz, LineNozzle, spaceTip: false, continueTip: false);
                if (combat?.Nozzle != null) combat.Nozzle.SetMode(NozzleMode.Straight);
                if (combat?.Equipment != null) combat.Equipment.Select(ToolKind.Hose);
                break;

            case Step.Aim:
                SetDialogueLine(DialogueSpeaker.Beatriz, LineAimAttack, spaceTip: true, continueTip: false);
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
                SetDialogueLine(DialogueSpeaker.Beatriz, LineHydrant, spaceTip: false, continueTip: false);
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
                SetDialogueLine(DialogueSpeaker.Beatriz, LineAimAttack, spaceTip: true, continueTip: false);
                if (combat?.Equipment != null)
                {
                    if (choseHose) combat.Equipment.Select(ToolKind.Hose);
                    else combat.Equipment.Select(ToolKind.ExtA);
                }
                break;

            case Step.Success:
                SetDialogueLine(DialogueSpeaker.Beatriz, LineWin, spaceTip: false, continueTip: false);
                if (!endLogged)
                {
                    endLogged = true;
                    Debug.Log("[Redline] Level 1 SUCCESS");
                }
                break;

            case Step.Defeat:
                string reason = "Misión fallida.";
                if (combat?.Oxygen != null && combat.Oxygen.Failed)
                    reason = "O2 vacío — sin aire no puedes seguir.";
                else if (combat?.Heat != null && combat.Heat.Failed)
                    reason = combat.Heat.SuitHp <= 0.01f
                        ? $"Peligro (>{combat.Heat.PeligroThreshold:0}°C) — el traje no aguantó."
                        : $"Peligro térmico (>{combat.Heat.PeligroThreshold:0}°C) — retira o usa niebla.";
                SetSystemLine("Derrota", reason + "\nReinicia el nivel para intentarlo de nuevo.");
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
    }

    void SetSystemLine(string title, string body)
    {
        speaker = DialogueSpeaker.None;
        dialogueTitle = title;
        dialogueBody = body;
        showSpaceTip = false;
        showContinueTip = false;
    }

    void EnsureKeyIcons()
    {
        if (iconKeySpace == null) iconKeySpace = Resources.Load<Texture2D>("HUD/icon-key-space");
        if (iconKeyEnter == null) iconKeyEnter = Resources.Load<Texture2D>("HUD/icon-key-enter");
        if (iconKey1 == null) iconKey1 = Resources.Load<Texture2D>("HUD/icon-key-1");
        if (iconKey2 == null) iconKey2 = Resources.Load<Texture2D>("HUD/icon-key-2");
        if (iconKey3 == null) iconKey3 = Resources.Load<Texture2D>("HUD/icon-key-3");
        if (iconKey4 == null) iconKey4 = Resources.Load<Texture2D>("HUD/icon-key-4");
    }

    void OnGUI()
    {
        // Lower depth = drawn later / on top (IMGUI sort order).
        GUI.depth = -80;
        EnsureKeyIcons();

        if (step == Step.Success || step == Step.Defeat)
        {
            // Last line shows in the compact dialogue panel, then auto-hides; restart is separate.
            if (dialogueVisible && !string.IsNullOrEmpty(dialogueTitle))
                DrawDialogueOverlay();
            DrawRestartOnly();
            return;
        }

        if (!dialogueVisible || string.IsNullOrEmpty(dialogueTitle))
            return;

        DrawDialogueOverlay();
    }

    void DrawDialogueOverlay()
    {
        // Top panel — height grows so Beatriz body text is never truncated.
        var portrait = ActivePortrait;
        float portraitSize = HasCharacterPortrait && portrait != null ? 64f : 0f;
        float w = Mathf.Min(560f, Screen.width - 240f);
        float pad = 10f;
        float textWidthGuess = w - pad * 2f - (portraitSize > 0f ? portraitSize + 10f : 0f);

        var titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true
        };
        var bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true
        };

        float titleH = 22f;
        float bodyH = Mathf.Max(48f, bodyStyle.CalcHeight(new GUIContent(dialogueBody ?? ""), textWidthGuess) + 4f);
        float footerH = 18f;
        float promptH = (showSpaceTip || showContinueTip) ? 40f : 0f;
        float contentH = pad + titleH + 4f + bodyH + footerH + pad;
        float h = Mathf.Max(contentH, portraitSize > 0f ? portraitSize + pad * 2f : 0f);
        if (promptH > 0f) h += 4f; // room under panel for prompt row spacing

        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, 10f, w, h);

        GUI.color = new Color(0.05f, 0.07f, 0.1f, 0.92f);
        GUI.Box(rect, GUIContent.none);
        GUI.color = new Color(0.92f, 0.72f, 0.22f, 0.95f);
        GUI.DrawTexture(new Rect(rect.x, rect.y, 4f, rect.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float textLeft = rect.x + pad;
        float textWidth = rect.width - pad * 2f;

        if (portraitSize > 0f)
        {
            var pRect = new Rect(rect.x + pad, rect.y + pad, portraitSize, portraitSize);
            GUI.DrawTexture(pRect, portrait, ScaleMode.ScaleToFit, true);
            textLeft = pRect.xMax + 10f;
            textWidth = rect.xMax - pad - textLeft;
        }

        GUI.Label(new Rect(textLeft, rect.y + pad, textWidth, titleH), dialogueTitle, titleStyle);
        GUI.Label(new Rect(textLeft, rect.y + pad + titleH + 2f, textWidth, bodyH), dialogueBody, bodyStyle);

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

        // "Oprime:" + key PNG + "para continuar" — under the box, not over body text.
        // Wait/read countdown intentionally hidden (Jorge).
        if (showSpaceTip || showContinueTip)
            DrawOprimeContinuePrompt(rect);
        else if (step == Step.Equip)
            DrawEquipNumberKeyPrompt(rect);
    }

    void DrawEquipNumberKeyPrompt(Rect dialogueRect)
    {
        // Equip beat: show 1 / 2 key PNGs under the panel (hotbar uses the same art).
        const float keyH = 26f;
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        float y = dialogueRect.yMax + 4f;
        float x = dialogueRect.x + 12f;
        GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
        GUI.Label(new Rect(x, y, 70f, keyH), "Oprime:", style);
        x += 72f;
        GUI.color = Color.white;
        if (iconKey1 != null)
        {
            float a = iconKey1.width / (float)Mathf.Max(1, iconKey1.height);
            GUI.DrawTexture(new Rect(x, y, keyH * Mathf.Clamp(a, 0.8f, 1.6f), keyH), iconKey1, ScaleMode.ScaleToFit, true);
            x += keyH * 1.4f + 8f;
        }
        if (iconKey2 != null)
        {
            float a = iconKey2.width / (float)Mathf.Max(1, iconKey2.height);
            GUI.DrawTexture(new Rect(x, y, keyH * Mathf.Clamp(a, 0.8f, 1.6f), keyH), iconKey2, ScaleMode.ScaleToFit, true);
        }
    }

    void DrawOprimeContinuePrompt(Rect dialogueRect)
    {
        const float keyH = 28f;
        var labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };

        Texture2D key = null;
        if (showContinueTip && iconKeyEnter != null) key = iconKeyEnter;
        else if (showSpaceTip && iconKeySpace != null) key = iconKeySpace;
        else if (showContinueTip && iconKeySpace != null) key = iconKeySpace;

        float keyW = 0f;
        if (key != null)
        {
            float aspect = key.width / (float)Mathf.Max(1, key.height);
            keyW = keyH * Mathf.Clamp(aspect, 1.0f, 2.8f);
        }

        const string prefix = "Oprime:";
        const string suffix = "para continuar";
        float prefixW = labelStyle.CalcSize(new GUIContent(prefix)).x + 4f;
        float suffixW = labelStyle.CalcSize(new GUIContent(suffix)).x + 4f;
        float totalW = prefixW + (key != null ? keyW + 6f : 0f) + suffixW;
        float x = dialogueRect.x + (dialogueRect.width - totalW) * 0.5f;
        float y = dialogueRect.yMax + 4f;

        GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
        GUI.Label(new Rect(x, y, prefixW, keyH), prefix, labelStyle);
        x += prefixW;
        GUI.color = Color.white;
        if (key != null)
        {
            GUI.DrawTexture(new Rect(x, y, keyW, keyH), key, ScaleMode.ScaleToFit, true);
            x += keyW + 6f;
        }
        GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
        GUI.Label(new Rect(x, y, suffixW, keyH), suffix, labelStyle);
        GUI.color = Color.white;
    }

    void DrawRestartOnly()
    {
        var btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold
        };
        var btnOnly = new Rect(Screen.width * 0.5f - 110f, Screen.height * 0.5f - 20f, 220f, 40f);
        if (GUI.Button(btnOnly, "Reiniciar nivel", btnStyle))
            RestartLevel();
    }

    public static void RestartLevel()
    {
        Time.timeScale = 1f;
        string scene = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(scene);
    }
}
