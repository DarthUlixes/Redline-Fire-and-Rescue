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
        "¡Excelente trabajo! Acaba de entrar un reporte urgente: incendio en casa habitación. Sube a la unidad, vamos al Nivel 2.";

    const string SpaceTip = "Espacio = usar herramienta · Espacio+[W]/[S] apunta";
    const string ContinueTip = "Pulsa Enter para continuar";

    [SerializeField] FirefighterCombatController combat;
    [SerializeField] FireSource targetFire;
    [SerializeField] HydrantInteractable hydrant;
    [SerializeField] float minStepSeconds = 1.4f;
    [SerializeField] Texture2D beatrizPortrait;
    [SerializeField] Texture2D dantePortrait;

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
                break;
        }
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
        var tool = combat.Equipment.ActiveTool;
        if (tool != ToolKind.Hose && tool != ToolKind.ExtA)
        {
            SetSystemLine("Herramienta incorrecta", "Clase A → manguera [1] o extintor [2].");
        }
        else if (speaker != DialogueSpeaker.Beatriz || dialogueBody != LineAimAttack)
        {
            SetDialogueLine(DialogueSpeaker.Beatriz, LineAimAttack, spaceTip: true, continueTip: false);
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

    void OnGUI()
    {
        if (step == Step.Success || step == Step.Defeat)
        {
            DrawEndScreen();
            return;
        }

        if (string.IsNullOrEmpty(dialogueTitle))
            return;

        DrawDialogueOverlay();
    }

    void DrawDialogueOverlay()
    {
        // Dim backdrop so Beatriz panel reads as a clear overlay, not a corner tip.
        GUI.color = new Color(0f, 0f, 0f, 0.35f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        var portrait = ActivePortrait;
        float portraitSize = HasCharacterPortrait && portrait != null ? 128f : 0f;
        float w = Mathf.Min(820f, Screen.width - 48f);
        float h = 210f;
        if (showSpaceTip || showContinueTip) h += 22f;
        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height - h - 36f, w, h);

        GUI.color = new Color(0.05f, 0.07f, 0.1f, 0.94f);
        GUI.Box(rect, GUIContent.none);
        // Gold accent bar
        GUI.color = new Color(0.92f, 0.72f, 0.22f, 0.95f);
        GUI.DrawTexture(new Rect(rect.x, rect.y, 6f, rect.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float pad = 18f;
        float textLeft = rect.x + pad;
        float textWidth = rect.width - pad * 2f;

        if (portraitSize > 0f)
        {
            var pRect = new Rect(rect.x + pad, rect.y + pad, portraitSize, portraitSize);
            GUI.DrawTexture(pRect, portrait, ScaleMode.ScaleToFit, true);
            textLeft = pRect.xMax + 16f;
            textWidth = rect.xMax - pad - textLeft;
        }

        var titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true
        };
        var bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 17,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true
        };

        GUI.Label(new Rect(textLeft, rect.y + 14f, textWidth, 28f), dialogueTitle, titleStyle);
        GUI.Label(new Rect(textLeft, rect.y + 46f, textWidth, 110f), dialogueBody, bodyStyle);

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
        var foot = new GUIStyle(bodyStyle) { fontSize = 12, alignment = TextAnchor.LowerRight };
        GUI.Label(new Rect(rect.x + 16f, rect.yMax - 26f, rect.width - 32f, 18f), footer, foot);

        if (showSpaceTip || showContinueTip)
        {
            var tip = new GUIStyle(bodyStyle) { fontSize = 13, fontStyle = FontStyle.Italic };
            GUI.color = new Color(0.85f, 0.9f, 1f, 0.95f);
            string tipText = showContinueTip ? ContinueTip : SpaceTip;
            GUI.Label(new Rect(textLeft, rect.yMax - 48f, textWidth, 20f), tipText, tip);
            GUI.color = Color.white;
        }

        if (!CanAdvance)
        {
            float left = minStepSeconds - (Time.time - stepEnterTime);
            if (left > 0.05f)
            {
                var wait = new GUIStyle(bodyStyle) { fontSize = 12 };
                GUI.Label(new Rect(rect.x + 16f, rect.yMax - 26f, 160f, 18f), $"… {left:0.0}s", wait);
            }
        }
    }

    void DrawEndScreen()
    {
        bool characterEnd = step == Step.Success && HasCharacterPortrait;
        var portrait = ActivePortrait;
        float portraitSize = characterEnd && portrait != null ? 110f : 0f;
        float w = Mathf.Min(620f, Screen.width - 48f);
        float h = characterEnd ? 280f : 200f;
        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);

        GUI.color = new Color(0f, 0f, 0f, 0.45f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);

        GUI.color = new Color(0.04f, 0.05f, 0.07f, 0.96f);
        GUI.Box(rect, GUIContent.none);

        float textTop = rect.y + 18f;
        float textLeft = rect.x + 24f;
        float textWidth = rect.width - 48f;

        if (portraitSize > 0f)
        {
            var pRect = new Rect(rect.x + 24f, rect.y + 20f, portraitSize, portraitSize);
            GUI.color = Color.white;
            GUI.DrawTexture(pRect, portrait, ScaleMode.ScaleToFit, true);
            textLeft = pRect.xMax + 14f;
            textWidth = rect.xMax - 24f - textLeft;
        }

        GUI.color = step == Step.Success
            ? new Color(0.55f, 0.95f, 0.6f)
            : new Color(1f, 0.55f, 0.45f);

        var titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = characterEnd ? 22 : 26,
            fontStyle = FontStyle.Bold,
            alignment = characterEnd ? TextAnchor.UpperLeft : TextAnchor.MiddleCenter
        };
        var bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            alignment = characterEnd ? TextAnchor.UpperLeft : TextAnchor.UpperCenter,
            wordWrap = true
        };

        GUI.Label(new Rect(textLeft, textTop, textWidth, 32f), dialogueTitle, titleStyle);
        GUI.color = Color.white;
        GUI.Label(new Rect(textLeft, textTop + 36f, textWidth, characterEnd ? 120f : 60f), dialogueBody, bodyStyle);

        var btnRect = new Rect(rect.x + rect.width * 0.5f - 110f, rect.yMax - 64f, 220f, 40f);
        var btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold
        };
        if (GUI.Button(btnRect, "Reiniciar nivel", btnStyle))
            RestartLevel();
    }

    public static void RestartLevel()
    {
        Time.timeScale = 1f;
        string scene = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(scene);
    }
}
