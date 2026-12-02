using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 2 — casa habitación. Marked preliminar/WIP: splash intro + badge; limited preview play.
/// Includes Beatriz axe teach ([3] then Space) in TutorialDirector style.
/// L1→L2 transition via TutorialDirector.TryLoadLevel2 stays unchanged.
/// </summary>
public class Level2Director : MonoBehaviour
{
    enum Phase
    {
        PreliminarSplash,
        Intro,
        TeachAxe,
        ClearSmall,
        DoorOpen,
        RescueCivilian,
        ClearMid,
        BossDoor,
        ClearBoss,
        Success,
        Defeat
    }

    const string LineAxe =
        "Hay obstáculos y escombros bloqueando el paso. Presiona [3] para equipar tu hacha y Espacio para romperlos.";

    [SerializeField] FirefighterCombatController combat;
    [SerializeField] FireSource smallFire;
    [SerializeField] FireSource midFire;
    [SerializeField] FireSource bossFire;
    [SerializeField] FireGateDoor door;
    [SerializeField] FireGateDoor bossDoor;
    [SerializeField] CivilianRescue civilian;
    [SerializeField] Texture2D beatrizPortrait;
    [SerializeField] Texture2D iconKeyEnter;
    [SerializeField] Texture2D iconKeySpace;
    [SerializeField] Texture2D iconKey3;

    Phase phase = Phase.PreliminarSplash;
    string title = "Beatriz";
    string body = "";
    bool showDialogue = true;
    float phaseEnter;
    bool endLogged;
    bool splashDismissed;
    bool axeEquipped;
    bool axeSwung;
    bool showAxeKeyPrompt;

    public void Bind(FirefighterCombatController c, FireSource small, FireSource mid, FireSource boss,
        FireGateDoor gate, FireGateDoor bossGate, CivilianRescue civ)
    {
        combat = c;
        smallFire = small;
        midFire = mid;
        bossFire = boss;
        door = gate;
        bossDoor = bossGate;
        civilian = civ;
    }

    void Awake()
    {
        if (beatrizPortrait == null)
            beatrizPortrait = Resources.Load<Texture2D>("UI/BeatrizPortrait");
        if (iconKeyEnter == null)
            iconKeyEnter = Resources.Load<Texture2D>("HUD/icon-key-enter");
        if (iconKeySpace == null)
            iconKeySpace = Resources.Load<Texture2D>("HUD/icon-key-space");
        if (iconKey3 == null)
            iconKey3 = Resources.Load<Texture2D>("HUD/icon-key-3");
    }

    void Start()
    {
        if (combat == null) combat = FindObjectOfType<FirefighterCombatController>();
        // Freeze tools until splash dismissed — preview gate, not a soft-lock of the scene.
        if (combat?.Equipment != null)
        {
            combat.Equipment.AllowUse = false;
            combat.Equipment.AllowHotkeys = false;
        }
        Enter(Phase.PreliminarSplash);
    }

    void Update()
    {
        if (combat == null) return;

        if (phase != Phase.Success && phase != Phase.Defeat && phase != Phase.PreliminarSplash)
        {
            if (combat.Oxygen != null && combat.Oxygen.Failed) { Enter(Phase.Defeat); return; }
            if (combat.Heat != null && combat.Heat.Failed) { Enter(Phase.Defeat); return; }
        }

        switch (phase)
        {
            case Phase.PreliminarSplash:
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                    Input.GetKeyDown(KeyCode.Space) || Time.time - phaseEnter > 8f)
                {
                    splashDismissed = true;
                    Enter(Phase.Intro);
                }
                break;
            case Phase.Intro:
                if (Time.time - phaseEnter > 3.2f || Input.GetKeyDown(KeyCode.Return))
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
                if (bossDoor != null && bossDoor.IsOpen && Time.time - phaseEnter > 1.2f)
                    Enter(Phase.ClearBoss);
                else if (bossDoor == null || bossDoor.IsOpen)
                    Enter(Phase.ClearBoss);
                break;
            case Phase.ClearBoss:
                if (bossFire != null && bossFire.IsExtinguished &&
                    (civilian == null || civilian.IsRescued))
                    Enter(Phase.Success);
                break;
            case Phase.Success:
            case Phase.Defeat:
                if (combat.Equipment != null) combat.Equipment.AllowUse = false;
                if (showDialogue && Time.time - phaseEnter > 3.5f)
                    showDialogue = false;
                break;
        }
    }

    void TickTeachAxe()
    {
        if (combat?.Equipment == null) return;

        // Step A: wait for [3] to equip hacha.
        bool press3 = Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3);
        if (!axeEquipped && press3)
        {
            combat.Equipment.Select(ToolKind.ExtB);
            axeEquipped = true;
            // Unlock Space for swing after equip (TutorialDirector-style gate).
            combat.Equipment.AllowUse = true;
            showAxeKeyPrompt = true;
            body = "¡Bien! Ahora acércate a un obstáculo y pulsa Espacio para golpear con el hacha.";
            GameplaySfx.NotifyBeatrizRadio(body);
        }

        if (!axeEquipped && combat.Equipment.ActiveTool == ToolKind.ExtB)
        {
            axeEquipped = true;
            combat.Equipment.AllowUse = true;
            showAxeKeyPrompt = true;
        }

        // Step B: wait for axe swing (Space while equipped).
        if (axeEquipped && !axeSwung && combat.IsSwingingAxe)
            axeSwung = true;

        if (axeEquipped && axeSwung && Time.time - phaseEnter > 0.6f)
        {
            UnlockFullCombat();
            Enter(Phase.ClearSmall);
        }
    }

    void UnlockFullCombat()
    {
        if (combat?.Equipment == null) return;
        combat.Equipment.AllowUse = true;
        combat.Equipment.AllowHotkeys = true;
        combat.Equipment.AllowedSelectMask = -1;
        combat.SetHoseAimEnabled(true);
        if (combat.Nozzle != null) combat.Nozzle.AllowModeToggle = true;
        showAxeKeyPrompt = false;
    }

    void ApplyTeachAxeGates()
    {
        if (combat?.Equipment == null) return;
        var eq = combat.Equipment;
        eq.AllowUse = false;
        eq.AllowHotkeys = true;
        eq.AllowedSelectMask = 1 << 2; // only [3] hacha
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

        switch (next)
        {
            case Phase.PreliminarSplash:
                title = "Nivel 2 (preliminar)";
                body = "Vista previa / WIP — la casa habitación aún está en construcción. Puedes explorar el layout y los focos, pero no es el nivel final. Oprime Enter (o Espacio) para continuar.";
                break;
            case Phase.Intro:
                body = "Nivel 2 (preliminar) — largo acceso hasta la casa. Recarga agua en el hidrante junto al camión ([E]), rompe obstáculos con el hacha y apaga el foco de la entrada.";
                break;
            case Phase.TeachAxe:
                body = LineAxe;
                ApplyTeachAxeGates();
                break;
            case Phase.ClearSmall:
                body = "Apaga el foco pequeño para desbloquear la puerta. Usa [1] manguera / [2] extintor; el hacha sigue en [3].";
                UnlockFullCombat();
                break;
            case Phase.DoorOpen:
                body = "¡Puerta libre! Avanza con cuidado: hay obstáculos y más fuego adentro. Rompe escombros con el hacha si bloquean el paso.";
                break;
            case Phase.RescueCivilian:
                body = "¡Ese civil pide ayuda! Acércate, mantén [E] para rescatarlo y déjalo correr al camión.";
                break;
            case Phase.ClearMid:
                body = "Extingue el fuego de la sala. La puerta del jefe solo abre cuando los otros focos estén apagados.";
                break;
            case Phase.BossDoor:
                body = "¡Puerta del jefe libre! Avanza — el foco grande lanza chispas.";
                break;
            case Phase.ClearBoss:
                body = "¡Cuidado con las chispas! Usa niebla para enfriar y apaga el foco grande.";
                break;
            case Phase.Success:
                body = "Vista preliminar completa — civil a salvo y focos controlados. El Nivel 2 final llegará pronto. Buen trabajo, Dante.";
                if (!endLogged) { endLogged = true; Debug.Log("[Redline] Level 2 PRELIMINAR SUCCESS"); }
                break;
            case Phase.Defeat:
                title = "Derrota";
                body = "Misión fallida (preview). Reinicia el nivel para intentarlo de nuevo.";
                GameplaySfx.NotifyGameOver();
                if (!endLogged) { endLogged = true; Debug.Log("[Redline] Level 2 PRELIMINAR DEFEAT"); }
                break;
        }

        if (showDialogue && title == "Beatriz")
            GameplaySfx.NotifyBeatrizRadio(body);
    }

    void OnGUI()
    {
        GUI.depth = -80;
        DrawPreliminarBadge();

        if (phase == Phase.PreliminarSplash)
        {
            DrawSplash();
            return;
        }

        if (phase == Phase.Success || phase == Phase.Defeat)
        {
            if (showDialogue && !string.IsNullOrEmpty(body))
                DrawPanel();
            DrawRestart();
            return;
        }

        if (showDialogue && !string.IsNullOrEmpty(body))
            DrawPanel();
    }

    void DrawPreliminarBadge()
    {
        var style = new GUIStyle(GUI.skin.box)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        GUI.color = new Color(0.95f, 0.75f, 0.2f, 0.92f);
        GUI.Box(new Rect(Screen.width - 168f, Screen.height - 36f, 156f, 24f), "NIVEL 2 · PRELIMINAR", style);
        GUI.color = Color.white;
    }

    void DrawSplash()
    {
        // Dim full screen — WIP gate before limited play.
        GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.78f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float w = Mathf.Min(560f, Screen.width - 80f);
        var bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true, alignment = TextAnchor.UpperCenter };
        var titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 26,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        float bodyH = bodyStyle.CalcHeight(new GUIContent(body), w - 40f) + 8f;
        float h = 56f + bodyH + 48f;
        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);

        GUI.color = new Color(0.08f, 0.1f, 0.14f, 0.96f);
        GUI.Box(rect, GUIContent.none);
        GUI.color = new Color(0.95f, 0.72f, 0.2f, 1f);
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 4f), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUI.Label(new Rect(rect.x + 16f, rect.y + 16f, rect.width - 32f, 36f), title, titleStyle);
        GUI.Label(new Rect(rect.x + 20f, rect.y + 56f, rect.width - 40f, bodyH), body, bodyStyle);

        // Oprime: [Enter] para continuar
        float y = rect.yMax - 40f;
        var tip = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        const string prefix = "Oprime:";
        const string suffix = "para continuar";
        float prefixW = tip.CalcSize(new GUIContent(prefix)).x + 4f;
        float suffixW = tip.CalcSize(new GUIContent(suffix)).x + 4f;
        float keyH = 28f;
        float keyW = iconKeyEnter != null
            ? keyH * Mathf.Clamp(iconKeyEnter.width / (float)Mathf.Max(1, iconKeyEnter.height), 1f, 2.2f)
            : 0f;
        float total = prefixW + keyW + 6f + suffixW;
        float x = rect.x + (rect.width - total) * 0.5f;
        GUI.Label(new Rect(x, y, prefixW, keyH), prefix, tip);
        x += prefixW;
        if (iconKeyEnter != null)
            GUI.DrawTexture(new Rect(x, y, keyW, keyH), iconKeyEnter, ScaleMode.ScaleToFit, true);
        x += keyW + 6f;
        GUI.Label(new Rect(x, y, suffixW, keyH), suffix, tip);
    }

    void DrawPanel()
    {
        float w = Mathf.Min(560f, Screen.width - 240f);
        float pad = 10f;
        bool beatriz = title == "Beatriz";
        float textW = w - pad * 2f - (beatrizPortrait != null && beatriz ? 66f : 0f);
        var bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
        float bodyH = Mathf.Max(48f, bodyStyle.CalcHeight(new GUIContent(body), textW) + 4f);
        bool showPrompt = phase == Phase.TeachAxe && showAxeKeyPrompt;
        float promptH = showPrompt ? 30f : 0f;
        float h = pad + 22f + bodyH + promptH + pad;
        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, 12f, w, h);
        GUI.color = new Color(0.05f, 0.07f, 0.1f, 0.92f);
        GUI.Box(rect, GUIContent.none);
        GUI.color = new Color(0.95f, 0.72f, 0.2f, 0.9f);
        GUI.DrawTexture(new Rect(rect.x, rect.y, 4f, rect.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float textLeft = rect.x + pad;
        if (beatrizPortrait != null && beatriz)
        {
            GUI.DrawTexture(new Rect(rect.x + 10f, rect.y + 12f, 56f, 56f), beatrizPortrait, ScaleMode.ScaleToFit, true);
            textLeft = rect.x + 76f;
        }

        var titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
        GUI.Label(new Rect(textLeft, rect.y + 8f, rect.width - (textLeft - rect.x) - 12f, 20f), title, titleStyle);
        GUI.Label(new Rect(textLeft, rect.y + 30f, rect.width - (textLeft - rect.x) - 12f, bodyH), body, bodyStyle);

        if (showPrompt)
            DrawAxeOprime(textLeft, rect.yMax - pad - 26f, rect.width - (textLeft - rect.x) - pad);
    }

    /// <summary>TutorialDirector-style: Oprime: [3] / [Space] para continuar</summary>
    void DrawAxeOprime(float x, float y, float maxWidth)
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
        float oW = labelStyle.CalcSize(new GUIContent("luego")).x + 8f;

        float cursor = x;
        GUI.color = new Color(0.92f, 0.95f, 1f, 1f);
        GUI.Label(new Rect(cursor, y, prefixW, keyH), prefix, labelStyle);
        cursor += prefixW;

        Texture2D first = axeEquipped ? iconKeySpace : iconKey3;
        if (first != null)
        {
            float kw = keyH * Mathf.Clamp(first.width / (float)Mathf.Max(1, first.height), 0.8f, 2.4f);
            GUI.DrawTexture(new Rect(cursor, y, kw, keyH), first, ScaleMode.ScaleToFit, true);
            cursor += kw + 6f;
        }
        else
        {
            string fallback = axeEquipped ? "[Espacio]" : "[3]";
            float fw = labelStyle.CalcSize(new GUIContent(fallback)).x + 4f;
            GUI.Label(new Rect(cursor, y, fw, keyH), fallback, labelStyle);
            cursor += fw;
        }

        if (!axeEquipped && iconKeySpace != null)
        {
            GUI.Label(new Rect(cursor, y, oW, keyH), "luego", labelStyle);
            cursor += oW;
            float kw = keyH * Mathf.Clamp(iconKeySpace.width / (float)Mathf.Max(1, iconKeySpace.height), 0.8f, 2.4f);
            GUI.DrawTexture(new Rect(cursor, y, kw, keyH), iconKeySpace, ScaleMode.ScaleToFit, true);
            cursor += kw + 6f;
        }

        if (cursor + suffixW < x + maxWidth)
            GUI.Label(new Rect(cursor, y, suffixW, keyH), suffix, labelStyle);
        GUI.color = Color.white;
    }

    void DrawRestart()
    {
        var btn = new Rect(Screen.width * 0.5f - 110f, Screen.height * 0.5f - 20f, 220f, 40f);
        if (GUI.Button(btn, "Reiniciar nivel"))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
