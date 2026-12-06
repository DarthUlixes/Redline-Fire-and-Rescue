using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// RFR-57 secret city: Dante flees, Beatriz briefs chaos, then combat unlocks.
/// When Virgilio’s cafeteria fire is out (all fires clear), Dante appears with praise.
/// Spanish UI.
/// </summary>
public class Level4CityDirector : MonoBehaviour
{
    enum Phase
    {
        IntroFlee,
        IntroDialogue,
        Combat,
        DantePraise,
        Success,
        Defeat
    }

    const string LineIntro =
        "¡La ciudad es un caos! Dante va por otro flanco — nos toca a nosotros apagar estos incendios antes de que se lleven más vidas.";
    // Dante speaks; includes his praise + Beatriz’s prior clear lines.
    const string LineDantePraise =
        "¡Buen trabajo! ¡Virgilio's a salvo y la ciudad bajo control! Gran trabajo.";

    [SerializeField] FirefighterCombatController combat;
    [SerializeField] FireSource[] allFires;
    [SerializeField] FireSource virgilioBoss;
    [SerializeField] DanteFleeRunner danteFlee;
    [SerializeField] Texture2D beatrizPortrait;
    [SerializeField] Texture2D dantePortrait;
    [SerializeField] Texture2D iconKeyEnter;

    Phase phase = Phase.IntroFlee;
    float phaseEnter;
    string title = "Beatriz";
    string body = "";
    bool showDialogue;
    bool showContinuePrompt;
    bool endLogged;
    GameObject dantePraiseGo;
    DanteWalkIn danteWalk;
    bool danteLineShown;
    float danteArrivedAt = -1f;
    int endButtonFocus;

    public void Bind(FirefighterCombatController c, FireSource[] fires, DanteFleeRunner dante, FireSource virgilio)
    {
        combat = c;
        allFires = fires;
        virgilioBoss = virgilio;
        danteFlee = dante;
        if (beatrizPortrait == null)
            beatrizPortrait = Resources.Load<Texture2D>("UI/BeatrizPortrait");
        if (dantePortrait == null)
            dantePortrait = Resources.Load<Texture2D>("UI/DantePortrait");
        if (iconKeyEnter == null)
            iconKeyEnter = Resources.Load<Texture2D>("HUD/icon-key-enter");
        Enter(Phase.IntroFlee);
    }

    void Update()
    {
        if (combat == null) return;

        if (phase == Phase.Combat || phase == Phase.IntroDialogue || phase == Phase.IntroFlee ||
            phase == Phase.DantePraise)
        {
            if (combat.Heat != null && combat.Heat.Failed ||
                combat.Oxygen != null && combat.Oxygen.Failed)
            {
                Enter(Phase.Defeat);
                return;
            }
        }

        switch (phase)
        {
            case Phase.IntroFlee:
                if (Time.time - phaseEnter >= 1.1f)
                    Enter(Phase.IntroDialogue);
                break;
            case Phase.IntroDialogue:
                if (showContinuePrompt &&
                    (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                     Input.GetKeyDown(KeyCode.Space) || RedlineGamepad.ConfirmDown()))
                    Enter(Phase.Combat);
                break;
            case Phase.Combat:
                // End beat: Virgilio diner out + all fires → Dante walk-in + praise.
                if (VirgilioOut() && AllFiresOut())
                {
                    Debug.Log("[Redline] Level4: Virgilio+all fires clear → DantePraise");
                    Enter(Phase.DantePraise);
                }
                else if (VirgilioOut() && Time.frameCount % 180 == 0)
                {
                    Debug.Log("[Redline] Level4: Virgilio out; waiting on fires: " + DescribeLitFires());
                }
                break;
            case Phase.DantePraise:
                // Failsafe: if walk never starts or stalls, force arrival so dialogue always shows.
                if (danteWalk == null && Time.unscaledTime - phaseEnter > 0.25f)
                {
                    Debug.LogWarning("[Redline] Level4: DanteWalk missing — respawning.");
                    SpawnDanteWalkingIn();
                }
                if (danteWalk != null && !danteWalk.Arrived && Time.unscaledTime - phaseEnter > 6f)
                {
                    Debug.LogWarning("[Redline] Level4: DanteWalk timeout — ForceArrive beside Beatriz.");
                    danteWalk.ForceArrive();
                }

                if (danteWalk != null && danteWalk.Arrived && !danteLineShown)
                    ShowDantePraiseLine();

                if (danteLineShown && showContinuePrompt &&
                    (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                     Input.GetKeyDown(KeyCode.Space) || RedlineGamepad.ConfirmDown()))
                    Enter(Phase.Success);
                else if (danteLineShown && danteArrivedAt > 0f &&
                         Time.unscaledTime - danteArrivedAt >= 4.5f)
                    Enter(Phase.Success);
                break;
            case Phase.Success:
                RedlineMenuFocus.TickHorizontal(2, ref endButtonFocus);
                if (RedlineMenuFocus.TakeAnyActivate(out int sIdx))
                {
                    MenuUiSfx.PlaySelect();
                    Time.timeScale = 1f;
                    if (sIdx == 0) MainMenuController.GoToMainMenu();
                    else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }
                break;
            case Phase.Defeat:
                RedlineMenuFocus.Tick(1, ref endButtonFocus);
                if (RedlineMenuFocus.TakeAnyActivate(out _))
                {
                    MenuUiSfx.PlaySelect();
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }
                break;
        }
    }

    bool VirgilioOut() => virgilioBoss == null || virgilioBoss.IsExtinguished;

    bool AllFiresOut()
    {
        if (allFires == null || allFires.Length == 0) return false;
        for (int i = 0; i < allFires.Length; i++)
        {
            if (allFires[i] != null && !allFires[i].IsExtinguished)
                return false;
        }
        return true;
    }

    /// <summary>Diagnostic: which bound fires are still lit.</summary>
    string DescribeLitFires()
    {
        if (allFires == null) return "(null array)";
        var parts = new System.Text.StringBuilder();
        for (int i = 0; i < allFires.Length; i++)
        {
            var f = allFires[i];
            if (f == null) continue;
            if (!f.IsExtinguished)
                parts.Append(f.name).Append('=').Append(f.Intensity.ToString("0")).Append(' ');
        }
        return parts.Length == 0 ? "(none lit)" : parts.ToString();
    }

    void Enter(Phase next)
    {
        phase = next;
        phaseEnter = Time.time;
        showDialogue = false;
        showContinuePrompt = false;
        title = "Beatriz";
        body = "";

        switch (next)
        {
            case Phase.IntroFlee:
                FreezeCombat();
                if (danteFlee != null)
                    danteFlee.Begin();
                break;
            case Phase.IntroDialogue:
                FreezeCombat();
                if (danteFlee != null)
                {
                    var go = danteFlee.gameObject;
                    danteFlee = null;
                    if (go != null) Destroy(go);
                }
                title = "Beatriz";
                body = LineIntro;
                showDialogue = true;
                showContinuePrompt = true;
                GameplaySfx.NotifyBeatrizRadio(body);
                break;
            case Phase.Combat:
                UnlockCombat();
                showDialogue = false;
                break;
            case Phase.DantePraise:
                FreezeCombat();
                danteLineShown = false;
                danteArrivedAt = -1f;
                showDialogue = false;
                showContinuePrompt = false;
                // Use unscaled clock for timeouts (FreezeCombat must not stall the beat).
                phaseEnter = Time.unscaledTime;
                SpawnDanteWalkingIn();
                break;
            case Phase.Success:
                FreezeCombat();
                LevelMedals.Evaluate(combat);
                title = "Dante";
                body = LineDantePraise;
                showDialogue = true;
                showContinuePrompt = false;
                GameplaySfx.NotifyLevelClear();
                if (!endLogged) { endLogged = true; Debug.Log("[Redline] Level 4 SECRET SUCCESS"); }
                break;
            case Phase.Defeat:
                FreezeCombat();
                title = "Derrota";
                body = "Misión fallida. Reinicia el nivel secreto para intentarlo de nuevo.";
                showDialogue = true;
                GameplaySfx.NotifyGameOver();
                if (!endLogged) { endLogged = true; Debug.Log("[Redline] Level 4 SECRET DEFEAT"); }
                break;
        }
    }

    void ShowDantePraiseLine()
    {
        danteLineShown = true;
        danteArrivedAt = Time.unscaledTime;
        title = "Dante";
        body = LineDantePraise;
        showDialogue = true;
        showContinuePrompt = true;
        GameplaySfx.NotifyBeatrizRadio(body);
        Debug.Log("[Redline] Level4: Dante arrived — showing praise dialogue.");
    }

    void SpawnDanteWalkingIn()
    {
        if (dantePraiseGo != null)
        {
            Destroy(dantePraiseGo);
            dantePraiseGo = null;
            danteWalk = null;
        }

        // Stand immediately to Beatriz’s right on the same walkway (green-box spot) — not a screen away.
        const float StandGap = 1.85f;
        float beatrizX = combat != null ? combat.transform.position.x : BossFallbackX();
        float beatrizY = combat != null ? combat.transform.position.y : 0.02f;
        float stopX = beatrizX + StandGap;

        float halfW = 5.6f;
        float camX = beatrizX;
        var cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            halfW = cam.orthographicSize * Mathf.Clamp(cam.aspect, 1.2f, 2.0f);
            camX = cam.transform.position.x;
        }

        // Enter from just off the right edge of the current view (or past the diner).
        float startX = camX + halfW + 2.5f;
        if (virgilioBoss != null)
        {
            var col = virgilioBoss.GetComponent<BoxCollider2D>();
            float dinerRight = virgilioBoss.transform.position.x + (col != null ? col.size.x * 0.5f : 14f);
            startX = Mathf.Max(startX, dinerRight + 2f);
        }
        if (startX < stopX + 4f)
            startX = stopX + 8f;

        Vector3 stop = new Vector3(stopX, beatrizY, 0f);
        Vector3 start = new Vector3(startX, beatrizY, 0f);

        dantePraiseGo = new GameObject("DantePraise");
        dantePraiseGo.transform.SetParent(null, true);
        dantePraiseGo.transform.position = start;

        float visScale = FirefighterPixelArt.RecommendedVisualScale;
        var visual = new GameObject("Visual");
        visual.transform.SetParent(dantePraiseGo.transform, false);
        visual.transform.localScale = new Vector3(visScale, visScale, 1f);
        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = FirefighterPixelArt.Walk(0);
        sr.sortingOrder = 14; // above Beatriz / diner props

        // Match Beatriz’s foot line on the walkway.
        var beatrizSr = combat != null ? combat.GetComponentInChildren<SpriteRenderer>() : null;
        float targetFootY = beatrizSr != null ? beatrizSr.bounds.min.y : 0f;
        if (sr.sprite != null)
        {
            float dy = targetFootY - sr.bounds.min.y;
            start.y += dy;
            stop.y += dy;
            dantePraiseGo.transform.position = start;
        }

        danteWalk = dantePraiseGo.AddComponent<DanteWalkIn>();
        danteWalk.Begin(start, stop, walkLeft: true);
        Debug.Log($"[Redline] Level4: Dante walk-in startX={start.x:0.0} stopX={stop.x:0.0} beatrizX={beatrizX:0.0} gap={StandGap}");
    }

    static float BossFallbackX() => 310f;

    void FreezeCombat()
    {
        if (combat == null) return;
        combat.DialogueFrozen = true;
        if (combat.Equipment == null) return;
        combat.Equipment.AllowUse = false;
        combat.Equipment.AllowHotkeys = false;
        combat.SetHoseAimEnabled(false);
        if (combat.Nozzle != null) combat.Nozzle.AllowModeToggle = false;
    }

    void UnlockCombat()
    {
        if (combat == null) return;
        combat.DialogueFrozen = false;
        if (combat.Equipment == null) return;
        combat.Equipment.AllowUse = true;
        combat.Equipment.AllowHotkeys = true;
        combat.Equipment.AllowedSelectMask = -1;
        combat.SetHoseAimEnabled(true);
        if (combat.Nozzle != null) combat.Nozzle.AllowModeToggle = true;
    }

    void OnGUI()
    {
        GUI.depth = -80;
        if (phase == Phase.Success)
        {
            if (LevelMedals.OverlayActive)
            {
                LevelMedals.DrawOverlay();
                if (LevelMedals.TickOverlayInput())
                    GameplaySfx.NotifyBeatrizRadio(body);
                return;
            }
            if (showDialogue) DrawPanel();
            DrawEndButtons(success: true);
            return;
        }
        if (phase == Phase.Defeat)
        {
            if (showDialogue) DrawPanel();
            DrawEndButtons(success: false);
            return;
        }
        if (showDialogue) DrawPanel();
    }

    void DrawPanel()
    {
        float w = Mathf.Min(560f, Screen.width - 240f);
        float pad = 10f;
        Texture2D portrait = null;
        if (title == "Beatriz") portrait = beatrizPortrait;
        else if (title == "Dante") portrait = dantePortrait;
        bool hasPortrait = portrait != null;
        float textW = w - pad * 2f - (hasPortrait ? 66f : 0f);
        var bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
        bodyStyle.normal.textColor = RedlineUiCards.CreamText;
        float bodyH = Mathf.Max(48f, bodyStyle.CalcHeight(new GUIContent(body), textW) + 4f);
        float promptH = showContinuePrompt ? 30f : 0f;
        float h = pad + 22f + bodyH + promptH + pad;
        if (hasPortrait) h = Mathf.Max(h, 56f + pad * 2f + promptH);
        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, 12f, w, h);
        RedlineUiCards.DrawCard(rect, accentLeft: true);

        float textLeft = rect.x + pad;
        if (hasPortrait)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(rect.x + 10f, rect.y + 12f, 56f, 56f), portrait, ScaleMode.ScaleToFit, true);
            textLeft = rect.x + 76f;
        }
        float tw = rect.width - (textLeft - rect.x) - 12f;
        RedlineUiCards.DrawSectionHeader(new Rect(textLeft, rect.y + 8f, tw, 20f), title, 14);
        GUI.Label(new Rect(textLeft, rect.y + 30f, tw, bodyH), body, bodyStyle);

        if (showContinuePrompt)
        {
            var tip = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            tip.normal.textColor = RedlineUiCards.CreamText;
            float y = rect.yMax - pad - 26f;
            GUI.Label(new Rect(textLeft, y, 70f, 24f), "Oprime:", tip);
            if (iconKeyEnter != null)
                GUI.DrawTexture(new Rect(textLeft + 72f, y, 48f, 24f), iconKeyEnter, ScaleMode.ScaleToFit, true);
            GUI.Label(new Rect(textLeft + 124f, y, 160f, 24f), "para continuar", tip);
        }
    }

    void DrawEndButtons(bool success)
    {
        var btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        float bw = 220f;
        float bh = 44f;
        float y = Screen.height - 90f;
        if (success)
        {
            var r0 = new Rect(Screen.width * 0.5f - bw - 12f, y, bw, bh);
            var r1 = new Rect(Screen.width * 0.5f + 12f, y, bw, bh);
            if (RedlineMenuFocus.IsFocused(0)) RedlineMenuFocus.DrawFocusFrame(r0);
            if (RedlineMenuFocus.IsFocused(1)) RedlineMenuFocus.DrawFocusFrame(r1);
            if (RedlineUiCards.Button(r0, "Menú principal", btnStyle))
            {
                Time.timeScale = 1f;
                MainMenuController.GoToMainMenu();
            }
            if (RedlineUiCards.Button(r1, "Reiniciar", btnStyle))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
        else
        {
            var r = new Rect(Screen.width * 0.5f - bw * 0.5f, y, bw, bh);
            if (RedlineMenuFocus.IsFocused(0)) RedlineMenuFocus.DrawFocusFrame(r);
            if (RedlineUiCards.Button(r, "Reiniciar", btnStyle))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
    }
}
