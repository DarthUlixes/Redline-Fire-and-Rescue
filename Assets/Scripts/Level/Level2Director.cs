using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 2 — casa habitación. Beatriz axe teach + boss Class B Dante/Fire dialogue.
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
        BossIntroChem,
        BossIntroFire,
        BossIntroPickup,
        BossIntroBattlecry,
        ClearBoss,
        Success,
        Defeat
    }

    const string LineAxe =
        "Hay obstáculos y escombros bloqueando el paso. Presiona [3] para equipar tu hacha y Espacio para romperlos.";
    const string LineBossChem =
        "Charco químico… Fuego Clase B. El agua lo empeora — necesito agente Tipo B, no chorro.";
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
    [SerializeField] Texture2D beatrizPortrait;
    [SerializeField] Texture2D dantePortrait;
    [SerializeField] Texture2D firePortrait;
    [SerializeField] Texture2D iconKeyEnter;
    [SerializeField] Texture2D iconKeySpace;
    [SerializeField] Texture2D iconKey3;

    Phase phase = Phase.PreliminarSplash;
    string title = "Beatriz";
    string body = "";
    bool showDialogue = true;
    float phaseEnter;
    bool endLogged;
    bool axeEquipped;
    bool axeSwung;
    bool showAxeKeyPrompt;
    bool showContinuePrompt;
    bool showPickupPrompt;
    bool classBTaken;

    public void Bind(FirefighterCombatController c, FireSource small, FireSource mid, FireSource boss,
        FireGateDoor gate, FireGateDoor bossGate, CivilianRescue civ, GameObject classBPickupGo = null)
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
        if (iconKeyEnter == null)
            iconKeyEnter = Resources.Load<Texture2D>("HUD/icon-key-enter");
        if (iconKeySpace == null)
            iconKeySpace = Resources.Load<Texture2D>("HUD/icon-key-space");
        if (iconKey3 == null)
            iconKey3 = Resources.Load<Texture2D>("HUD/icon-key-3");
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
        var dark = new Color(0.06f, 0.02f, 0.02f, 1f);
        var eye = new Color(1f, 0.92f, 0.3f, 1f);
        var tooth = new Color(0.95f, 0.92f, 0.85f, 1f);
        var px = new Color[s * s];
        for (int i = 0; i < px.Length; i++) px[i] = bg;

        void Fill(int x0, int y0, int w, int h, Color c)
        {
            for (int y = y0; y < y0 + h && y < s; y++)
            for (int x = x0; x < x0 + w && x < s; x++)
                if (x >= 0 && y >= 0) px[y * s + x] = c;
        }

        // Angled brows
        Fill(8, 42, 18, 4, dark);
        Fill(38, 42, 18, 4, dark);
        Fill(10, 44, 14, 3, dark);
        Fill(40, 44, 14, 3, dark);
        // Eyes + pupils
        Fill(12, 28, 14, 12, eye);
        Fill(38, 28, 14, 12, eye);
        Fill(16, 30, 6, 8, dark);
        Fill(42, 30, 6, 8, dark);
        // Mouth + teeth
        Fill(14, 12, 36, 10, dark);
        Fill(18, 16, 6, 7, tooth);
        Fill(29, 16, 6, 7, tooth);
        Fill(40, 16, 6, 7, tooth);

        tex.SetPixels(px);
        tex.Apply(false, true);
        return tex;
    }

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
        if (combat == null) combat = FindObjectOfType<FirefighterCombatController>();
        if (combat?.Equipment != null)
        {
            combat.Equipment.AllowUse = false;
            combat.Equipment.AllowHotkeys = false;
        }
        Enter(Phase.PreliminarSplash);
    }

    bool PressContinue() =>
        Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);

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
                if (PressContinue() || Input.GetKeyDown(KeyCode.Space) || Time.time - phaseEnter > 8f)
                    Enter(Phase.Intro);
                break;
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
                // Must pick up Class B (ExtC) in this room before the fight unlocks.
                if (HasClassBCharge() && Time.time - phaseEnter > 0.2f)
                    Enter(Phase.BossIntroBattlecry);
                break;
            case Phase.BossIntroBattlecry:
                if (PressContinue() && Time.time - phaseEnter > 0.35f)
                    Enter(Phase.ClearBoss);
                break;
            case Phase.ClearBoss:
                if (!HasClassBCharge())
                {
                    // Safety: bounced back if Class B was somehow lost.
                    Enter(Phase.BossIntroPickup);
                    break;
                }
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

        bool press3 = Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3);
        if (!axeEquipped && press3)
        {
            combat.Equipment.Select(ToolKind.ExtB);
            axeEquipped = true;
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

    void FreezeCombatForDialogue()
    {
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
                body = "¡Puerta del jefe libre! Cruza y entra a la sala…";
                break;
            case Phase.BossIntroChem:
                FreezeCombatForDialogue();
                title = "Dante";
                body = LineBossChem;
                showContinuePrompt = true;
                break;
            case Phase.BossIntroFire:
                FreezeCombatForDialogue();
                title = "Fuego";
                body = LineBossFire;
                showContinuePrompt = true;
                break;
            case Phase.BossIntroPickup:
                // Walk free so the player can take the Class B (ExtC) pickup in this room.
                if (combat?.Equipment != null)
                {
                    combat.Equipment.AllowUse = false;
                    combat.Equipment.AllowHotkeys = false;
                }
                if (combat != null) combat.SetHoseAimEnabled(false);
                title = "Dante";
                body = LineBossPickup;
                showPickupPrompt = true;
                if (classBPickup != null && !classBTaken)
                    classBPickup.SetActive(true);
                break;
            case Phase.BossIntroBattlecry:
                FreezeCombatForDialogue();
                title = "Dante";
                body = LineBossCry;
                showContinuePrompt = true;
                break;
            case Phase.ClearBoss:
                body = "¡Cuidado con las chispas! Agua empeora Clase B — usa Extintor Tipo B [4]. Niebla enfría.";
                UnlockFullCombat();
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
        GUI.color = new Color(0.05f, 0.07f, 0.1f, 0.92f);
        GUI.Box(rect, GUIContent.none);
        Color accent = title == "Fuego"
            ? new Color(1f, 0.35f, 0.12f, 0.95f)
            : new Color(0.95f, 0.72f, 0.2f, 0.9f);
        GUI.color = accent;
        GUI.DrawTexture(new Rect(rect.x, rect.y, 4f, rect.height), Texture2D.whiteTexture);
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

        if (phase == Phase.TeachAxe && showAxeKeyPrompt)
            DrawAxeOprime(textLeft, rect.yMax - pad - 26f, rect.width - (textLeft - rect.x) - pad);
        else if (showPickupPrompt)
        {
            var tip = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            GUI.color = new Color(0.95f, 0.85f, 0.45f, 1f);
            GUI.Label(new Rect(textLeft, rect.yMax - pad - 26f, rect.width - (textLeft - rect.x) - pad, 24f),
                "Acércate al Extintor Clase B y pulsa [E] para tomarlo", tip);
            GUI.color = Color.white;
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
        if (iconKeyEnter != null)
        {
            float kw = keyH * Mathf.Clamp(iconKeyEnter.width / (float)Mathf.Max(1, iconKeyEnter.height), 0.8f, 2.4f);
            GUI.DrawTexture(new Rect(cursor, y, kw, keyH), iconKeyEnter, ScaleMode.ScaleToFit, true);
            cursor += kw + 6f;
        }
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
