using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 3 — fábrica. Ground: 2 civs + A/B fires + Class A boss.
/// Optional upstairs civ can perish if mezzanine fire is not cleared in time.
/// </summary>
public class Level3Director : MonoBehaviour
{
    enum Phase
    {
        Intro,
        ClearGround,
        DoorOpen,
        RescueAndClear,
        BossDoor,
        BossIntro,
        ClearBoss,
        Success,
        Defeat
    }

    [SerializeField] FirefighterCombatController combat;
    [SerializeField] FireSource fireA1;
    [SerializeField] FireSource fireB1;
    [SerializeField] FireSource fireA2;
    [SerializeField] FireSource fireB2;
    [SerializeField] FireSource upstairsFire;
    [SerializeField] FireSource bossFire;
    [SerializeField] FireGateDoor door;
    [SerializeField] FireGateDoor bossDoor;
    [SerializeField] CivilianRescue civ1;
    [SerializeField] CivilianRescue civ2;
    [SerializeField] CivilianRescue civUpstairs;
    [SerializeField] Texture2D beatrizPortrait;
    [SerializeField] Texture2D dantePortrait;
    [SerializeField] Texture2D firePortrait;
    [SerializeField] Texture2D iconKeyEnter;

    Phase phase = Phase.Intro;
    string title = "Beatriz";
    string body = "";
    bool showDialogue = true;
    float phaseEnter;
    bool endLogged;
    bool showContinuePrompt;
    bool upstairsPerishAnnounced;

    public void Bind(
        FirefighterCombatController c,
        FireSource a1, FireSource b1, FireSource a2, FireSource b2,
        FireSource upstairs, FireSource boss,
        FireGateDoor gate, FireGateDoor bossGate,
        CivilianRescue ground1, CivilianRescue ground2, CivilianRescue optionalUp)
    {
        combat = c;
        fireA1 = a1;
        fireB1 = b1;
        fireA2 = a2;
        fireB2 = b2;
        upstairsFire = upstairs;
        bossFire = boss;
        door = gate;
        bossDoor = bossGate;
        civ1 = ground1;
        civ2 = ground2;
        civUpstairs = optionalUp;
    }

    void Awake()
    {
        if (beatrizPortrait == null)
            beatrizPortrait = Resources.Load<Texture2D>("UI/BeatrizPortrait");
        if (dantePortrait == null)
            dantePortrait = Resources.Load<Texture2D>("UI/DantePortrait");
        if (firePortrait == null)
            firePortrait = BuildProceduralEvilFacePortrait();
        if (iconKeyEnter == null)
            iconKeyEnter = Resources.Load<Texture2D>("HUD/icon-key-enter");
    }

    static Texture2D BuildProceduralEvilFacePortrait()
    {
        const int s = 64;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "ProceduralEvilFireFaceL3"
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
            for (int y = Mathf.FloorToInt(cy - ry - 1); y <= Mathf.CeilToInt(cy + ry + 1); y++)
            for (int x = Mathf.FloorToInt(cx - rx - 1); x <= Mathf.CeilToInt(cx + rx + 1); x++)
            {
                float nx = (x + 0.5f - cx) / rx;
                float ny = (y + 0.5f - cy) / ry;
                if (nx * nx + ny * ny <= 1.02f)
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

    bool PressContinue() =>
        Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);

    bool GroundFiresOut() =>
        IsOut(fireA1) && IsOut(fireB1) && IsOut(fireA2) && IsOut(fireB2);

    static bool IsOut(FireSource f) => f == null || f.IsExtinguished;

    bool RequiredCivsRescued() =>
        (civ1 == null || civ1.IsRescued) && (civ2 == null || civ2.IsRescued);

    bool PlayerCrossedBossDoor()
    {
        if (combat == null || bossDoor == null) return true;
        return bossDoor.IsOpen && combat.transform.position.x > bossDoor.GateX + 0.55f;
    }

    void Start()
    {
        if (combat == null) combat = FindObjectOfType<FirefighterCombatController>();
        UnlockFullCombat();
        Enter(Phase.Intro);
    }

    void Update()
    {
        if (combat == null) return;

        if (phase != Phase.Success && phase != Phase.Defeat)
        {
            if (combat.Oxygen != null && combat.Oxygen.Failed) { Enter(Phase.Defeat); return; }
            if (combat.Heat != null && combat.Heat.Failed) { Enter(Phase.Defeat); return; }
            MaybeAnnounceUpstairsPerish();
        }

        switch (phase)
        {
            case Phase.Intro:
                if (Time.time - phaseEnter > 3.4f || PressContinue())
                    Enter(Phase.ClearGround);
                break;
            case Phase.ClearGround:
                if (IsOut(fireA1) && IsOut(fireB1))
                    Enter(Phase.DoorOpen);
                break;
            case Phase.DoorOpen:
                if (door == null || door.IsOpen)
                    Enter(Phase.RescueAndClear);
                break;
            case Phase.RescueAndClear:
                if (GroundFiresOut() && RequiredCivsRescued())
                    Enter(Phase.BossDoor);
                break;
            case Phase.BossDoor:
                if (PlayerCrossedBossDoor())
                    Enter(Phase.BossIntro);
                break;
            case Phase.BossIntro:
                if (PressContinue() && Time.time - phaseEnter > 0.35f)
                    Enter(Phase.ClearBoss);
                break;
            case Phase.ClearBoss:
                if (bossFire != null && bossFire.IsExtinguished && RequiredCivsRescued())
                    Enter(Phase.Success);
                break;
            case Phase.Success:
            case Phase.Defeat:
                if (combat.Equipment != null) combat.Equipment.AllowUse = false;
                break;
        }
    }

    void MaybeAnnounceUpstairsPerish()
    {
        if (upstairsPerishAnnounced || civUpstairs == null || !civUpstairs.HasPerished)
            return;
        upstairsPerishAnnounced = true;
        title = "Beatriz";
        body = "¡El civil del mezanine no resistió el fuego! Puedes seguir la misión en el piso, pero el rescate opcional se perdió.";
        showDialogue = true;
        GameplaySfx.NotifyBeatrizRadio(body);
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
    }

    void FreezeCombatForDialogue()
    {
        if (combat != null) combat.DialogueFrozen = true;
        if (combat?.Equipment == null) return;
        combat.Equipment.AllowUse = false;
        combat.Equipment.AllowHotkeys = false;
        combat.SetHoseAimEnabled(false);
        if (combat.Nozzle != null) combat.Nozzle.AllowModeToggle = false;
    }

    void Enter(Phase next)
    {
        phase = next;
        phaseEnter = Time.time;
        showDialogue = true;
        title = "Beatriz";
        showContinuePrompt = false;

        switch (next)
        {
            case Phase.Intro:
                body = "Nivel 3 — Fábrica. Traes Extintor Clase B cargado [4]. Alterna Clase A/B, rescata 2 civiles en el piso y el jefe es Clase A. Escaleras [W/S]: rescate opcional arriba — si el fuego del mezanine no se apaga a tiempo, ese civil perece.";
                break;
            case Phase.ClearGround:
                body = "Apaga los focos de la entrada (A y B). Usa manguera/extintor en A; Clase B [4] en B. Rompe cajas con el hacha [3].";
                UnlockFullCombat();
                break;
            case Phase.DoorOpen:
                body = "¡Puerta libre! Adentro hay más focos, obstáculos y dos civiles. Hay escaleras a un mezanine opcional.";
                break;
            case Phase.RescueAndClear:
                body = "Rescata a los dos civiles del piso ([E]) y extingue todos los focos del suelo. El mezanine es opcional pero cuenta en RESCATES.";
                break;
            case Phase.BossDoor:
                body = "¡Puerta libre a la causa del incendio! Cruza a la sala del jefe…";
                break;
            case Phase.BossIntro:
                FreezeCombatForDialogue();
                title = "Dante";
                body = "Fuego estructural Clase A — el agua y el Extintor [2] sirven. ¡Cuidado con las chispas! Niebla para enfriar.";
                showContinuePrompt = true;
                GameplaySfx.NotifyBossDialogStart();
                break;
            case Phase.ClearBoss:
                body = "¡Derriba al jefe Clase A! Cuando caiga, misión cumplida.";
                UnlockFullCombat();
                break;
            case Phase.Success:
                body = SuccessCopy();
                GameplaySfx.NotifyLevelClear();
                if (!endLogged) { endLogged = true; Debug.Log("[Redline] Level 3 SUCCESS"); }
                break;
            case Phase.Defeat:
                title = "Derrota";
                body = "Misión fallida. Reinicia el nivel para intentarlo de nuevo.";
                GameplaySfx.NotifyGameOver();
                if (!endLogged) { endLogged = true; Debug.Log("[Redline] Level 3 DEFEAT"); }
                break;
        }

        if (showDialogue && title == "Beatriz")
            GameplaySfx.NotifyBeatrizRadio(body);
    }

    string SuccessCopy()
    {
        bool upSaved = civUpstairs != null && civUpstairs.IsRescued;
        bool upLost = civUpstairs != null && civUpstairs.HasPerished;
        if (upSaved)
            return "Misión cumplida — piso despejado, jefe Clase A caído y el civil del mezanine a salvo. Excelente trabajo, Dante.";
        if (upLost)
            return "Misión cumplida en el piso, pero el civil del mezanine no sobrevivió. Aprende de ello para la próxima.";
        return "Misión cumplida — civiles del piso a salvo y jefe controlado. El rescate del mezanine quedó pendiente.";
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
        if (phase == Phase.Success || phase == Phase.Defeat)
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
        float promptH = showContinuePrompt ? 30f : 0f;
        float h = pad + 22f + bodyH + promptH + pad;
        if (hasPortrait) h = Mathf.Max(h, 56f + pad * 2f + promptH);
        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, 12f, w, h);
        RedlineUiCards.DrawCard(rect, accentLeft: true);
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

        if (showContinuePrompt)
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
            var menu = new Rect(Screen.width * 0.5f - bw - gap * 0.5f, cy - 20f, bw, 44f);
            var restart = new Rect(Screen.width * 0.5f + gap * 0.5f, cy - 20f, bw, 44f);
            if (GUI.Button(menu, "Menú principal", btnStyle))
            {
                Time.timeScale = 1f;
                if (Application.CanStreamedLevelBeLoaded(MainMenuController.SceneName))
                    SceneManager.LoadScene(MainMenuController.SceneName);
                else
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            if (GUI.Button(restart, "Reiniciar", btnStyle))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
        else
        {
            var btn = new Rect(Screen.width * 0.5f - bw * 0.5f, cy - 20f, bw, 44f);
            if (GUI.Button(btn, "Reiniciar", btnStyle))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
    }
}
