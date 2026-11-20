using UnityEngine;

/// <summary>
/// Level 1 guided tutorial state machine.
/// Steps gate advance until the required action happens; spray blocked until Attack.
/// </summary>
public class TutorialDirector : MonoBehaviour
{
    public enum Step
    {
        SelectTool = 0,
        ConfigureNozzle = 1,
        AttackFire = 2,
        Success = 3
    }

    [SerializeField] FirefighterCombatController combat;
    [SerializeField] FireSource targetFire;
    [SerializeField] float promptPulseHz = 1.4f;

    Step step = Step.SelectTool;
    string promptTitle = "";
    string promptBody = "";
    bool choseHose;
    float stepEnterTime;
    bool successLogged;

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
            // Ext A has no nozzle — brief teaching note then attack.
            promptTitle = "Extintor A listo";
            promptBody = "El Ext A no usa boquilla. Acércate al fuego Clase A y mantén clic / F.";
            EnterStep(Step.AttackFire);
        }
    }

    void TickConfigureNozzle()
    {
        if (combat.Equipment != null)
            combat.Equipment.AllowUse = false;

        // Teaching moment: fog cools heat before you close on the fire.
        if (Input.GetKeyDown(KeyCode.E) || Input.mouseScrollDelta.y < -0.01f)
        {
            combat.Nozzle.SetMode(NozzleMode.Fog);
            EnterStep(Step.AttackFire);
            return;
        }

        // Also accept if they already set fog somehow
        if (Time.time - stepEnterTime > 0.15f && combat.Nozzle.IsFog)
            EnterStep(Step.AttackFire);
    }

    void TickAttack()
    {
        if (combat.Equipment != null)
            combat.Equipment.AllowUse = true;

        // Keep them on a correct Class A agent if they swap mid-fight
        var tool = combat.Equipment.ActiveTool;
        if (tool != ToolKind.Hose && tool != ToolKind.ExtA)
        {
            promptTitle = "Herramienta incorrecta";
            promptBody = "Clase A → manguera (1) o Ext A (2).";
        }
        else if (choseHose && combat.Equipment.ActiveTool == ToolKind.Hose)
        {
            promptTitle = "Apaga el fuego";
            promptBody = combat.Nozzle.IsFog
                ? "Niebla activa: enfría y apaga. Acércate y mantén clic / F."
                : "Puedes usar Q (chorro) o E (niebla). Mantén clic / F sobre el fuego.";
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
                promptBody = "Presiona 1 (Manguera) o 2 (Ext A).\nSolo hay fuego Clase A en este nivel.";
                if (combat != null && combat.Equipment != null)
                    combat.Equipment.AllowUse = false;
                break;

            case Step.ConfigureNozzle:
                promptTitle = "Paso 2 — Configura la boquilla";
                promptBody = "Presiona E para NIEBLA (enfría el calor al acercarte).\nQ = chorro largo · E = niebla / enfriamiento.";
                if (combat != null && combat.Nozzle != null)
                    combat.Nozzle.SetMode(NozzleMode.Straight); // force a deliberate E press
                break;

            case Step.AttackFire:
                if (string.IsNullOrEmpty(promptTitle) || promptTitle.StartsWith("Paso 2") || promptTitle.StartsWith("Paso 1"))
                {
                    promptTitle = "Paso 3 — Ataca el fuego";
                    promptBody = choseHose
                        ? "Acércate al fuego Clase A y mantén clic izquierdo / F hasta apagarlo."
                        : "Acércate al fuego Clase A con Ext A y mantén clic / F.";
                }
                if (combat != null && combat.Equipment != null)
                    combat.Equipment.AllowUse = true;
                break;

            case Step.Success:
                promptTitle = "¡Fuego extinguido!";
                promptBody = "Tutorial completo. Clase A → manguera o Ext A. Niebla enfría el calor.";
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

        float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * promptPulseHz * Mathf.PI * 2f);
        float boxW = Mathf.Min(560f, Screen.width - 40f);
        float boxH = step == Step.Success ? 110f : 100f;
        // Sit below the huge "NIVEL 1 TUTORIAL" banner.
        var rect = new Rect(Screen.width * 0.5f - boxW * 0.5f, 88f, boxW, boxH);

        var boxStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 18,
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
            fontSize = 15,
            alignment = TextAnchor.UpperCenter,
            wordWrap = true
        };

        Color prev = GUI.color;
        GUI.color = new Color(0.08f, 0.1f, 0.12f, 0.82f * pulse);
        GUI.Box(rect, GUIContent.none, boxStyle);
        GUI.color = step == Step.Success
            ? new Color(0.55f, 0.95f, 0.6f)
            : new Color(1f, 0.92f, 0.55f);
        GUI.Label(new Rect(rect.x + 8f, rect.y + 8f, rect.width - 16f, 28f), promptTitle, titleStyle);
        GUI.color = Color.white;
        GUI.Label(new Rect(rect.x + 12f, rect.y + 38f, rect.width - 24f, rect.height - 46f), promptBody, bodyStyle);
        GUI.color = prev;

        // Step dots
        string dots = step switch
        {
            Step.SelectTool => "● ○ ○",
            Step.ConfigureNozzle => "○ ● ○",
            Step.AttackFire => "○ ○ ●",
            _ => "✓ ✓ ✓"
        };
        GUI.Label(new Rect(rect.x, rect.yMax + 4f, rect.width, 22f), dots, bodyStyle);
    }
}
