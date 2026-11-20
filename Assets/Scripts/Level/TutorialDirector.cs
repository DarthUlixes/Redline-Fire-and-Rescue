using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 1 tutorial: Spanish dialogue boxes (not world clutter) + win/lose restart.
/// </summary>
public class TutorialDirector : MonoBehaviour
{
    public enum Step
    {
        SelectTool = 0,
        ConfigureNozzle = 1,
        AimHose = 2,
        AttackFire = 3,
        Success = 4,
        Defeat = 5
    }

    [SerializeField] FirefighterCombatController combat;
    [SerializeField] FireSource targetFire;
    [SerializeField] float minStepSeconds = 1.6f;

    Step step = Step.SelectTool;
    string dialogueTitle = "";
    string dialogueBody = "";
    bool choseHose;
    float stepEnterTime;
    bool aimDemoDone;
    float peakAimAbs;
    bool endLogged;

    public Step CurrentStep => step;
    public bool IsComplete => step == Step.Success;
    public bool IsDefeat => step == Step.Defeat;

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
            case Step.SelectTool: TickSelectTool(); break;
            case Step.ConfigureNozzle: TickConfigureNozzle(); break;
            case Step.AimHose: TickAimHose(); break;
            case Step.AttackFire: TickAttack(); break;
            case Step.Success:
            case Step.Defeat:
                if (combat.Equipment != null)
                    combat.Equipment.AllowUse = false;
                break;
        }
    }

    void TickSelectTool()
    {
        if (combat.Equipment != null)
            combat.Equipment.AllowUse = false;
        if (!CanAdvance) return;

        bool press1 = Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1);
        bool press2 = Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2);
        if (!press1 && !press2) return;

        choseHose = press1;
        if (press1) combat.Equipment.Select(ToolKind.Hose);
        else combat.Equipment.Select(ToolKind.ExtA);

        if (choseHose)
            EnterStep(Step.ConfigureNozzle);
        else
        {
            dialogueTitle = "Extintor A";
            dialogueBody = "El Ext A no usa boquilla. Camina hacia el barril, acércate y mantén Espacio hasta apagar.";
            EnterStep(Step.AttackFire);
        }
    }

    void TickConfigureNozzle()
    {
        if (combat.Equipment != null)
            combat.Equipment.AllowUse = false;
        if (!CanAdvance) return;

        if (Input.GetKeyDown(KeyCode.E) || Input.mouseScrollDelta.y < -0.01f)
        {
            combat.Nozzle.SetMode(NozzleMode.Fog);
            EnterStep(Step.AimHose);
            return;
        }

        if (combat.Nozzle.IsFog)
            EnterStep(Step.AimHose);
    }

    void TickAimHose()
    {
        if (combat.Equipment != null)
            combat.Equipment.AllowUse = false;

        // Practice: hold Space + W/S (aim only while Space is held).
        if (Input.GetKey(KeyCode.Space))
            peakAimAbs = Mathf.Max(peakAimAbs, Mathf.Abs(combat.AimPitch));
        if (peakAimAbs >= 0.2f)
            aimDemoDone = true;

        bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        bool longWait = Time.time - stepEnterTime >= minStepSeconds + 5f;
        if (CanAdvance && ((aimDemoDone && (confirm || Time.time - stepEnterTime >= minStepSeconds + 1.2f)) || longWait))
            EnterStep(Step.AttackFire);
    }

    void TickAttack()
    {
        if (combat.Equipment != null)
            combat.Equipment.AllowUse = true;

        var tool = combat.Equipment.ActiveTool;
        if (tool != ToolKind.Hose && tool != ToolKind.ExtA)
        {
            dialogueTitle = "Herramienta incorrecta";
            dialogueBody = "Clase A → manguera (1) o Ext A (2).";
        }
        else if (choseHose)
        {
            dialogueTitle = "Ataque sostenido";
            dialogueBody = combat.Nozzle.IsFog
                ? "Niebla enfría °C y apaga. Espacio = frente · Espacio+W/S apunta. Si paras, el fuego regenera. Vigila O2 y °C."
                : "Chorro alcanza más. Espacio = frente · Espacio+W/S apunta. Si paras, regenera. Vigila O2 y °C.";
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
                dialogueTitle = "Nivel 1 — Clase A";
                dialogueBody =
                    "Elige herramienta: 1 Manguera · 2 Ext A.\n" +
                    "Solo hay fuego de sólidos (Clase A).\n" +
                    "Presiona 1 o 2 para continuar.";
                if (combat?.Equipment != null) combat.Equipment.AllowUse = false;
                break;

            case Step.ConfigureNozzle:
                dialogueTitle = "Boquilla";
                dialogueBody =
                    "Clase A acepta chorro y niebla.\n" +
                    "Q = chorro (más alcance) · E = niebla (enfría °C).\n" +
                    "Presiona E para niebla.";
                if (combat?.Nozzle != null) combat.Nozzle.SetMode(NozzleMode.Straight);
                break;

            case Step.AimHose:
                aimDemoDone = false;
                peakAimAbs = 0f;
                dialogueTitle = "Apuntar";
                dialogueBody =
                    "Espacio solo = chorro al frente.\n" +
                    "Espacio + W/↑ = arriba · Espacio + S/↓ = abajo.\n" +
                    "Prueba apuntar; luego Enter para atacar.";
                if (combat?.Equipment != null) combat.Equipment.AllowUse = false;
                break;

            case Step.AttackFire:
                if (string.IsNullOrEmpty(dialogueTitle) || dialogueTitle.StartsWith("Nivel") ||
                    dialogueTitle.StartsWith("Boquilla") || dialogueTitle.StartsWith("Apuntar"))
                {
                    dialogueTitle = "Apaga el fuego";
                    dialogueBody = choseHose
                        ? "Camina al barril. El °C sube al acercarte (Peligro >260°C). Niebla enfría. Si el traje o el O2 fallan, pierdes."
                        : "Camina al barril con Ext A. Vigila °C (>260 = Peligro) y O2.";
                }
                if (combat?.Equipment != null) combat.Equipment.AllowUse = true;
                break;

            case Step.Success:
                dialogueTitle = "¡Fuego extinguido!";
                dialogueBody = "Tutorial completo. Puedes reiniciar el nivel para practicar otra vez.";
                if (combat?.Equipment != null) combat.Equipment.AllowUse = false;
                if (!endLogged)
                {
                    endLogged = true;
                    Debug.Log("[Redline] Level 1 SUCCESS");
                }
                break;

            case Step.Defeat:
                dialogueTitle = "Derrota";
                string reason = "Misión fallida.";
                if (combat?.Oxygen != null && combat.Oxygen.Failed)
                    reason = "O2 vacío — sin aire no puedes seguir.";
                else if (combat?.Heat != null && combat.Heat.Failed)
                    reason = combat.Heat.SuitHp <= 0.01f
                        ? $"Peligro (>{combat.Heat.PeligroThreshold:0}°C) — el traje no aguantó."
                        : $"Peligro térmico (>{combat.Heat.PeligroThreshold:0}°C) — retira o usa niebla.";
                dialogueBody = reason + "\nReinicia el nivel para intentarlo de nuevo.";
                if (combat?.Equipment != null) combat.Equipment.AllowUse = false;
                if (!endLogged)
                {
                    endLogged = true;
                    Debug.Log("[Redline] Level 1 DEFEAT");
                }
                break;
        }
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

        float w = Mathf.Min(560f, Screen.width - 40f);
        float h = 148f;
        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height - h - 28f, w, h);

        GUI.color = new Color(0.06f, 0.08f, 0.1f, 0.92f);
        GUI.Box(rect, GUIContent.none);
        GUI.color = Color.white;

        var titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true
        };
        var bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true
        };

        GUI.Label(new Rect(rect.x + 16f, rect.y + 10f, rect.width - 32f, 26f), dialogueTitle, titleStyle);
        GUI.Label(new Rect(rect.x + 16f, rect.y + 38f, rect.width - 32f, 70f), dialogueBody, bodyStyle);

        string footer = step switch
        {
            Step.SelectTool => "● ○ ○ ○",
            Step.ConfigureNozzle => "○ ● ○ ○",
            Step.AimHose => "○ ○ ● ○",
            Step.AttackFire => "○ ○ ○ ●",
            _ => ""
        };
        var foot = new GUIStyle(bodyStyle) { fontSize = 12, alignment = TextAnchor.LowerRight };
        GUI.Label(new Rect(rect.x + 16f, rect.yMax - 28f, rect.width - 32f, 20f), footer, foot);

        if (!CanAdvance)
        {
            float left = minStepSeconds - (Time.time - stepEnterTime);
            if (left > 0.05f)
            {
                var wait = new GUIStyle(bodyStyle) { fontSize = 11 };
                GUI.Label(new Rect(rect.x + 16f, rect.yMax - 28f, 160f, 20f), $"… {left:0.0}s", wait);
            }
        }
    }

    void DrawEndScreen()
    {
        float w = Mathf.Min(480f, Screen.width - 48f);
        float h = 200f;
        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);

        GUI.color = new Color(0.04f, 0.05f, 0.07f, 0.94f);
        GUI.Box(rect, GUIContent.none);
        GUI.color = step == Step.Success
            ? new Color(0.55f, 0.95f, 0.6f)
            : new Color(1f, 0.55f, 0.45f);

        var titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 26,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        var bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            alignment = TextAnchor.UpperCenter,
            wordWrap = true
        };

        GUI.Label(new Rect(rect.x, rect.y + 18f, rect.width, 36f), dialogueTitle, titleStyle);
        GUI.color = Color.white;
        GUI.Label(new Rect(rect.x + 24f, rect.y + 60f, rect.width - 48f, 60f), dialogueBody, bodyStyle);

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
