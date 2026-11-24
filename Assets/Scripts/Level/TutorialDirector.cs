using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 1 tutorial: Spanish dialogue boxes with speaker portraits (Beatriz / Dante) + win/lose restart.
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

    public enum DialogueSpeaker
    {
        None = 0,
        Beatriz = 1,
        Dante = 2
    }

    const string NameBeatriz = "Beatriz";
    const string NameDante = "Dante";

    // Exact Level 1 literary lines (2ª entrega) — Beatriz.
    const string LineEquip =
        "¡Bienvenido al turno, Dante! Antes de salir a servicio repasemos tu equipo. Presiona [1] para equipar tu manguera de alta presión y [2] para cambiar a tu extintor.";
    const string LineNozzle =
        "Usa las teclas [Q] y [E] para alternar la boquilla de tu manguera: el modo Chorro tiene largo alcance y potencia directa, mientras que el modo Cono o Niebla cubre un área amplia para enfriar el ambiente y protegerte del calor.";
    const string LineAimAttack =
        "Apunta hacia arriba o hacia abajo con [W] y [S]. Ahora apaga ese foco de incendio frente al camión.";
    const string LineWin =
        "¡Excelente trabajo! Acaba de entrar un reporte urgente: incendio en casa habitación. Sube a la unidad, vamos al Nivel 2.";

    // Short playability tip (not a fifth Beatriz literary line): Space uses the tool.
    const string SpaceTip = "Espacio = usar herramienta · Espacio+[W]/[S] apunta";

    [SerializeField] FirefighterCombatController combat;
    [SerializeField] FireSource targetFire;
    [SerializeField] float minStepSeconds = 1.6f;
    [SerializeField] Texture2D beatrizPortrait;
    [SerializeField] Texture2D dantePortrait;

    Step step = Step.SelectTool;
    DialogueSpeaker speaker = DialogueSpeaker.None;
    string dialogueTitle = "";
    string dialogueBody = "";
    bool showSpaceTip;
    bool choseHose;
    float stepEnterTime;
    bool aimDemoDone;
    float peakAimAbs;
    bool endLogged;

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

    public void Bind(FirefighterCombatController c, FireSource fire)
    {
        combat = c;
        targetFire = fire;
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
            // Ext A skips nozzle/aim beats; line 3 still covers "apaga ese foco".
            EnterStep(Step.AttackFire);
    }

    void TickConfigureNozzle()
    {
        if (combat.Equipment != null)
            combat.Equipment.AllowUse = false;
        if (!CanAdvance) return;

        bool toggleQ = Input.GetKeyDown(KeyCode.Q) || Input.mouseScrollDelta.y > 0.01f;
        bool toggleE = Input.GetKeyDown(KeyCode.E) || Input.mouseScrollDelta.y < -0.01f;
        if (!toggleQ && !toggleE) return;

        if (toggleE)
            combat.Nozzle.SetMode(NozzleMode.Fog);
        else
            combat.Nozzle.SetMode(NozzleMode.Straight);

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
            // System tip only — keep literary speaker lines intact when tool is correct.
            SetSystemLine("Herramienta incorrecta", "Clase A → manguera [1] o Ext A [2].");
        }
        else if (speaker != DialogueSpeaker.Beatriz || dialogueBody != LineAimAttack)
        {
            SetDialogueLine(DialogueSpeaker.Beatriz, LineAimAttack, spaceTip: true);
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
                SetDialogueLine(DialogueSpeaker.Beatriz, LineEquip, spaceTip: false);
                if (combat?.Equipment != null) combat.Equipment.AllowUse = false;
                break;

            case Step.ConfigureNozzle:
                SetDialogueLine(DialogueSpeaker.Beatriz, LineNozzle, spaceTip: false);
                if (combat?.Nozzle != null) combat.Nozzle.SetMode(NozzleMode.Straight);
                break;

            case Step.AimHose:
                aimDemoDone = false;
                peakAimAbs = 0f;
                SetDialogueLine(DialogueSpeaker.Beatriz, LineAimAttack, spaceTip: true);
                if (combat?.Equipment != null) combat.Equipment.AllowUse = false;
                break;

            case Step.AttackFire:
                SetDialogueLine(DialogueSpeaker.Beatriz, LineAimAttack, spaceTip: true);
                if (combat?.Equipment != null) combat.Equipment.AllowUse = true;
                break;

            case Step.Success:
                SetDialogueLine(DialogueSpeaker.Beatriz, LineWin, spaceTip: false);
                if (combat?.Equipment != null) combat.Equipment.AllowUse = false;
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
                if (combat?.Equipment != null) combat.Equipment.AllowUse = false;
                if (!endLogged)
                {
                    endLogged = true;
                    Debug.Log("[Redline] Level 1 DEFEAT");
                }
                break;
        }
    }

    /// <summary>
    /// Sets a character line and swaps portrait/name by speaker (Beatriz or Dante).
    /// Level 1 currently uses Beatriz only; call with Dante for future 2ª entrega lines.
    /// </summary>
    void SetDialogueLine(DialogueSpeaker who, string body, bool spaceTip)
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
    }

    void SetSystemLine(string title, string body)
    {
        speaker = DialogueSpeaker.None;
        dialogueTitle = title;
        dialogueBody = body;
        showSpaceTip = false;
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

        DrawDialogueBox();
    }

    void DrawDialogueBox()
    {
        var portrait = ActivePortrait;
        float portraitSize = HasCharacterPortrait && portrait != null ? 96f : 0f;
        float pad = 16f;
        float w = Mathf.Min(640f, Screen.width - 40f);
        float h = showSpaceTip ? 168f : 148f;
        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height - h - 28f, w, h);

        GUI.color = new Color(0.06f, 0.08f, 0.1f, 0.92f);
        GUI.Box(rect, GUIContent.none);
        GUI.color = Color.white;

        float textLeft = rect.x + pad;
        float textWidth = rect.width - pad * 2f;

        if (portraitSize > 0f)
        {
            var pRect = new Rect(rect.x + pad, rect.y + pad, portraitSize, portraitSize);
            GUI.DrawTexture(pRect, portrait, ScaleMode.ScaleToFit, true);
            textLeft = pRect.xMax + 12f;
            textWidth = rect.xMax - pad - textLeft;
        }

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

        GUI.Label(new Rect(textLeft, rect.y + 10f, textWidth, 26f), dialogueTitle, titleStyle);
        float bodyH = showSpaceTip ? 78f : 88f;
        GUI.Label(new Rect(textLeft, rect.y + 38f, textWidth, bodyH), dialogueBody, bodyStyle);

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

        if (showSpaceTip)
        {
            var tip = new GUIStyle(bodyStyle) { fontSize = 12, fontStyle = FontStyle.Italic };
            GUI.color = new Color(0.85f, 0.9f, 1f, 0.95f);
            GUI.Label(new Rect(textLeft, rect.yMax - 48f, textWidth, 18f), SpaceTip, tip);
            GUI.color = Color.white;
        }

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
        bool characterEnd = step == Step.Success && HasCharacterPortrait;
        var portrait = ActivePortrait;
        float portraitSize = characterEnd && portrait != null ? 100f : 0f;
        float w = Mathf.Min(560f, Screen.width - 48f);
        float h = characterEnd ? 260f : 200f;
        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);

        GUI.color = new Color(0.04f, 0.05f, 0.07f, 0.94f);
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
            textTop = rect.y + 18f;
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
            fontSize = 15,
            alignment = characterEnd ? TextAnchor.UpperLeft : TextAnchor.UpperCenter,
            wordWrap = true
        };

        GUI.Label(new Rect(textLeft, textTop, textWidth, 32f), dialogueTitle, titleStyle);
        GUI.color = Color.white;
        GUI.Label(new Rect(textLeft, textTop + 36f, textWidth, characterEnd ? 110f : 60f), dialogueBody, bodyStyle);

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
