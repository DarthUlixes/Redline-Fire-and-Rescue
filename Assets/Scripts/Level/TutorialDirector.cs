using UnityEngine;

/// <summary>
/// Level 1 guided tutorial state machine.
/// Steps gate advance until the required action happens; spray blocked until Attack.
/// Each phase has a short dwell so Jorge can read Spanish prompts before advancing.
/// </summary>
public class TutorialDirector : MonoBehaviour
{
    public enum Step
    {
        SelectTool = 0,
        ConfigureNozzle = 1,
        AimHose = 2,
        AttackFire = 3,
        Success = 4
    }

    [SerializeField] FirefighterCombatController combat;
    [SerializeField] FireSource targetFire;
    [SerializeField] float promptPulseHz = 1.1f;
    [SerializeField] float minStepSeconds = 2.8f;

    Step step = Step.SelectTool;
    string promptTitle = "";
    string promptBody = "";
    bool choseHose;
    float stepEnterTime;
    bool successLogged;
    bool aimDemoDone;
    float peakAimAbs;

    public Step CurrentStep => step;
    public bool IsComplete => step == Step.Success;
    public string PromptTitle => promptTitle;
    public string PromptBody => promptBody;

    public void Bind(FirefighterCombatController c, FireSource fire)
    {
        combat = c;
        targetFire = fire;
    }

    void Start()
    {
        if (combat == null)
            combat = FindObjectOfType<FirefighterCombatController>();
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

        EnterStep(Step.SelectTool);
    }

    bool CanAdvance => Time.time - stepEnterTime >= minStepSeconds;

    void Update()
    {
        if (combat == null) return;

        switch (step)
        {
            case Step.SelectTool:
                TickSelectTool();
                break;
            case Step.ConfigureNozzle:
                TickConfigureNozzle();
                break;
            case Step.AimHose:
                TickAimHose();
                break;
            case Step.AttackFire:
                TickAttack();
                break;
            case Step.Success:
                if (combat.Equipment != null)
                    combat.Equipment.AllowUse = false;
                break;
        }
    }

    void TickSelectTool()
    {
        if (combat.Equipment != null)
            combat.Equipment.AllowUse = false;

        if (!CanAdvance)
            return;

        bool press1 = Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1);
        bool press2 = Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2);
        if (!press1 && !press2)
            return;

        choseHose = press1;
        if (press1)
            combat.Equipment.Select(ToolKind.Hose);
        else
            combat.Equipment.Select(ToolKind.ExtA);

        if (choseHose)
            EnterStep(Step.ConfigureNozzle);
        else
        {
            promptTitle = "Extintor A listo";
            promptBody =
                "El Ext A no usa boquilla.\n" +
                "Camina hacia el barril (más a la derecha).\n" +
                "Cerca del fuego suben CALOR y baja O2 — mantén Espacio hasta apagar.";
            EnterStep(Step.AttackFire);
        }
    }

    void TickConfigureNozzle()
    {
        if (combat.Equipment != null)
            combat.Equipment.AllowUse = false;

        if (!CanAdvance)
            return;

        // Teaching: fog cools heat before you close on the fire.
        if (Input.GetKeyDown(KeyCode.E) || Input.mouseScrollDelta.y < -0.01f)
        {
            combat.Nozzle.SetMode(NozzleMode.Fog);
            EnterStep(Step.AimHose);
            return;
        }

        if (Time.time - stepEnterTime > minStepSeconds && combat.Nozzle.IsFog)
            EnterStep(Step.AimHose);
    }

    void TickAimHose()
    {
        if (combat.Equipment != null)
            combat.Equipment.AllowUse = false;

        peakAimAbs = Mathf.Max(peakAimAbs, Mathf.Abs(combat.AimPitch));
        if (peakAimAbs >= 0.25f)
            aimDemoDone = true;

        // Also accept Enter / Space tap after dwell once they've moved aim a bit, or after longer wait
        bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                       Input.GetKeyDown(KeyCode.Space);
        bool longWait = Time.time - stepEnterTime >= minStepSeconds + 4f;

        if (CanAdvance && (aimDemoDone && confirm || aimDemoDone && Time.time - stepEnterTime >= minStepSeconds + 1.5f || longWait))
            EnterStep(Step.AttackFire);
    }

    void TickAttack()
    {
        if (combat.Equipment != null)
            combat.Equipment.AllowUse = true;

        var tool = combat.Equipment.ActiveTool;
        if (tool != ToolKind.Hose && tool != ToolKind.ExtA)
        {
            promptTitle = "Herramienta incorrecta";
            promptBody = "Clase A → manguera (1) o Ext A (2).\nAgua/Ext A apagan sólidos. Ext B/C no sirven aquí.";
        }
        else if (choseHose && combat.Equipment.ActiveTool == ToolKind.Hose)
        {
            promptTitle = "Apaga el fuego — no sueltes";
            if (combat.Nozzle.IsFog)
            {
                promptBody =
                    "Niebla: enfría tu CALOR y apaga (un poco más lento).\n" +
                    "Apunta con W/S · ↑↓ · mantén Espacio.\n" +
                    "Si paras antes de apagarlo, el fuego SE REGENERA.";
            }
            else
            {
                promptBody =
                    "Chorro: más alcance y más daño · casi no enfría.\n" +
                    "Q = chorro · E = niebla. Apunta W/S · mantén Espacio.\n" +
                    "Si paras antes, el fuego vuelve a crecer.";
            }
        }
        else
        {
            promptTitle = "Apaga el fuego — Ext A";
            promptBody =
                "Acércate y mantén Espacio.\n" +
                "Cerca: sube CALOR y baja O2. Si paras, el fuego regenera.";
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

        switch (next)
        {
            case Step.SelectTool:
                promptTitle = "Paso 1 — Elige herramienta";
                promptBody =
                    "Lee con calma.\n" +
                    "Presiona 1 (Manguera) o 2 (Ext A).\n" +
                    "Este nivel: solo fuego Clase A (sólidos).\n" +
                    "Clase B/C vendrán después — el agua ahí puede empeorar o electrocutar.";
                if (combat != null && combat.Equipment != null)
                    combat.Equipment.AllowUse = false;
                break;

            case Step.ConfigureNozzle:
                promptTitle = "Paso 2 — Boquilla (Clase A)";
                promptBody =
                    "Clase A acepta agua en CHORRO y NIEBLA.\n" +
                    "· Chorro (Q): más alcance / apaga más rápido · casi no enfría.\n" +
                    "· Niebla (E): enfría el CALOR al acercarte · apaga un poco más lento.\n" +
                    "Presiona E para NIEBLA y continúa.";
                if (combat != null && combat.Nozzle != null)
                    combat.Nozzle.SetMode(NozzleMode.Straight);
                break;

            case Step.AimHose:
                aimDemoDone = false;
                peakAimAbs = 0f;
                promptTitle = "Paso 3 — Apunta la manguera";
                promptBody =
                    "W / S o ↑ / ↓ inclinan el chorro.\n" +
                    "Prueba subir y bajar la trayectoria.\n" +
                    "Luego pulsa Espacio o Enter para seguir al ataque.";
                if (combat != null && combat.Equipment != null)
                    combat.Equipment.AllowUse = false;
                break;

            case Step.AttackFire:
                if (string.IsNullOrEmpty(promptTitle) || promptTitle.StartsWith("Paso"))
                {
                    promptTitle = "Paso 4 — Ataque sostenido";
                    promptBody = choseHose
                        ? "Camina hacia el barril (mapa largo a la derecha).\nCerca: CALOR↑ O2↓. Apunta y mantén Espacio hasta 0%.\nSi sueltas, el fuego regenera."
                        : "Camina al barril. Ext A + Espacio hasta apagar.\nCerca: CALOR↑ O2↓. Si paras, regenera.";
                }
                if (combat != null && combat.Equipment != null)
                    combat.Equipment.AllowUse = true;
                break;

            case Step.Success:
                promptTitle = "¡Fuego extinguido!";
                promptBody =
                    "Bien. Clase A → manguera o Ext A.\n" +
                    "Niebla enfría · chorro alcanza. Ataque sostenido vence la regeneración.\n" +
                    "Recuerda: otro tipo de fuego → otro agente (B/C).";
                if (combat != null && combat.Equipment != null)
                    combat.Equipment.AllowUse = false;
                if (!successLogged)
                {
                    successLogged = true;
                    Debug.Log("[Redline] Level 1 tutorial SUCCESS — Class A extinguished.");
                }
                break;
        }
    }

    void OnGUI()
    {
        if (string.IsNullOrEmpty(promptTitle))
            return;

        float pulse = 0.88f + 0.12f * Mathf.Sin(Time.unscaledTime * promptPulseHz * Mathf.PI * 2f);
        float boxW = Mathf.Min(640f, Screen.width - 32f);
        float boxH = step == Step.Success ? 130f : 128f;
        var rect = new Rect(Screen.width * 0.5f - boxW * 0.5f, 88f, boxW, boxH);

        var boxStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 17,
            alignment = TextAnchor.UpperCenter,
            wordWrap = true,
            padding = new RectOffset(12, 12, 10, 10)
        };
        var titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperCenter,
            wordWrap = true
        };
        var bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            alignment = TextAnchor.UpperCenter,
            wordWrap = true
        };

        Color prev = GUI.color;
        GUI.color = new Color(0.08f, 0.1f, 0.12f, 0.86f * pulse);
        GUI.Box(rect, GUIContent.none, boxStyle);
        GUI.color = step == Step.Success
            ? new Color(0.55f, 0.95f, 0.6f)
            : new Color(1f, 0.92f, 0.55f);
        GUI.Label(new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, 26f), promptTitle, titleStyle);
        GUI.color = Color.white;
        GUI.Label(new Rect(rect.x + 14f, rect.y + 34f, rect.width - 28f, rect.height - 42f), promptBody, bodyStyle);
        GUI.color = prev;

        string dots = step switch
        {
            Step.SelectTool => "● ○ ○ ○",
            Step.ConfigureNozzle => "○ ● ○ ○",
            Step.AimHose => "○ ○ ● ○",
            Step.AttackFire => "○ ○ ○ ●",
            _ => "✓ ✓ ✓ ✓"
        };
        GUI.Label(new Rect(rect.x, rect.yMax + 4f, rect.width, 22f), dots, bodyStyle);

        if (!CanAdvance && step != Step.Success)
        {
            float left = minStepSeconds - (Time.time - stepEnterTime);
            if (left > 0.05f)
            {
                var waitStyle = new GUIStyle(bodyStyle) { fontSize = 12 };
                GUI.color = new Color(0.85f, 0.85f, 0.8f, 0.9f);
                GUI.Label(new Rect(rect.x, rect.yMax + 22f, rect.width, 18f),
                    $"Lee el paso… ({left:0.0}s)", waitStyle);
                GUI.color = prev;
            }
        }
    }
}
