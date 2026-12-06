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
                     Input.GetKeyDown(KeyCode.Space)))
                    Enter(Phase.Combat);
                break;
            case Phase.Combat:
                // End beat: cafeteria (and all fires) out → Dante appears with praise.
                if (VirgilioOut() && AllFiresOut())
                    Enter(Phase.DantePraise);
                break;
            case Phase.DantePraise:
                // Wait until Dante walks in, then show line; continue / timeout → Success.
                if (danteWalk != null && danteWalk.Arrived && !danteLineShown)
                {
                    danteLineShown = true;
                    danteArrivedAt = Time.time;
                    title = "Dante";
                    body = LineDantePraise;
                    showDialogue = true;
                    showContinuePrompt = true;
                    GameplaySfx.NotifyBeatrizRadio(body);
                }
                if (danteLineShown && showContinuePrompt &&
                    (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                     Input.GetKeyDown(KeyCode.Space)))
                    Enter(Phase.Success);
                else if (danteLineShown && danteArrivedAt > 0f && Time.time - danteArrivedAt >= 4.5f)
                    Enter(Phase.Success);
                break;
            case Phase.Success:
            case Phase.Defeat:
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

    void SpawnDanteWalkingIn()
    {
        if (dantePraiseGo != null) return;

        // Enter from off-screen right of diner; stop ~one screen-sweep away from Beatriz (not on top of her).
        float dinerX = virgilioBoss != null ? virgilioBoss.transform.position.x : BossFallbackX();
        float dinerHalf = 4.6f * 3f * 0.5f;
        if (virgilioBoss != null)
        {
            var col = virgilioBoss.GetComponent<BoxCollider2D>();
            if (col != null) dinerHalf = col.size.x * 0.5f;
        }

        float screenW = 11.2f; // 2 × ortho 5.6 fallback
        var cam = Camera.main;
        if (cam != null && cam.orthographic)
            screenW = cam.orthographicSize * 2f * Mathf.Max(1.2f, cam.aspect);

        float beatrizX = combat != null ? combat.transform.position.x : dinerX - dinerHalf;
        // Stay to Beatriz’s right by about one full camera width.
        float stopX = beatrizX + screenW;
        float startX = Mathf.Max(dinerX + dinerHalf + 10f, stopX + screenW * 0.35f);

        Vector3 stop = new Vector3(stopX, 0.02f, 0f);
        Vector3 start = new Vector3(startX, 0.02f, 0f);

        dantePraiseGo = new GameObject("DantePraise");
        dantePraiseGo.transform.SetParent(transform, false);
        dantePraiseGo.transform.position = start;

        float visScale = FirefighterPixelArt.RecommendedVisualScale;
        var visual = new GameObject("Visual");
        visual.transform.SetParent(dantePraiseGo.transform, false);
        visual.transform.localScale = new Vector3(visScale, visScale, 1f);
        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = FirefighterPixelArt.Walk(0);
        sr.sortingOrder = 12;

        if (sr.sprite != null)
        {
            float bottom = sr.bounds.min.y;
            float dy = 0f - bottom;
            start.y += dy;
            stop.y += dy;
            dantePraiseGo.transform.position = start;
        }

        danteWalk = dantePraiseGo.AddComponent<DanteWalkIn>();
        danteWalk.Begin(start, stop, walkLeft: true);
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
            if (RedlineUiCards.Button(new Rect(Screen.width * 0.5f - bw - 12f, y, bw, bh), "Menú principal", btnStyle))
            {
                Time.timeScale = 1f;
                MainMenuController.GoToMainMenu();
            }
            if (RedlineUiCards.Button(new Rect(Screen.width * 0.5f + 12f, y, bw, bh), "Reiniciar", btnStyle))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
        else
        {
            if (RedlineUiCards.Button(new Rect(Screen.width * 0.5f - bw * 0.5f, y, bw, bh), "Reiniciar", btnStyle))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
    }
}
