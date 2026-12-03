using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 3 — fábrica. No Beatriz dialogue panels (no radio, no portrait cards mid-mission).
/// Silent phase gates; end result line auto-hides after a short read, buttons stay.
/// Ground: 2 civs + A/B fires + Class A boss. Optional upstairs civ can perish.
/// </summary>
public class Level3Director : MonoBehaviour
{
    enum Phase
    {
        ClearGround,
        DoorOpen,
        RescueAndClear,
        BossDoor,
        ClearBoss,
        Success,
        Defeat
    }

    const float EndLineHideSeconds = 3.6f;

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

    Phase phase = Phase.ClearGround;
    string endBody = "";
    bool endLogged;
    float endPhaseEnter;
    bool endLineHidden;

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
        Enter(Phase.ClearGround);
    }

    void Update()
    {
        if (combat == null) return;

        if (phase != Phase.Success && phase != Phase.Defeat)
        {
            if (combat.Oxygen != null && combat.Oxygen.Failed) { Enter(Phase.Defeat); return; }
            if (combat.Heat != null && combat.Heat.Failed) { Enter(Phase.Defeat); return; }
        }

        switch (phase)
        {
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
                    Enter(Phase.ClearBoss);
                break;
            case Phase.ClearBoss:
                if (bossFire != null && bossFire.IsExtinguished && RequiredCivsRescued())
                    Enter(Phase.Success);
                break;
            case Phase.Success:
            case Phase.Defeat:
                if (combat.Equipment != null) combat.Equipment.AllowUse = false;
                // Result line auto-hides when finished reading — no stuck dialogue card.
                if (!endLineHidden && Time.time - endPhaseEnter >= EndLineHideSeconds)
                {
                    endLineHidden = true;
                    endBody = "";
                }
                break;
        }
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

    void Enter(Phase next)
    {
        phase = next;
        switch (next)
        {
            case Phase.ClearGround:
            case Phase.DoorOpen:
            case Phase.RescueAndClear:
            case Phase.BossDoor:
                UnlockFullCombat();
                break;
            case Phase.ClearBoss:
                UnlockFullCombat();
                GameplaySfx.NotifyBossDialogStart();
                break;
            case Phase.Success:
                endPhaseEnter = Time.time;
                endLineHidden = false;
                endBody = SuccessCopy();
                GameplaySfx.NotifyLevelClear();
                if (!endLogged) { endLogged = true; Debug.Log("[Redline] Level 3 SUCCESS"); }
                break;
            case Phase.Defeat:
                endPhaseEnter = Time.time;
                endLineHidden = false;
                endBody = "Misión fallida. Reinicia el nivel para intentarlo de nuevo.";
                GameplaySfx.NotifyGameOver();
                if (!endLogged) { endLogged = true; Debug.Log("[Redline] Level 3 DEFEAT"); }
                break;
        }
    }

    string SuccessCopy()
    {
        bool upSaved = civUpstairs != null && civUpstairs.IsRescued;
        bool upLost = civUpstairs != null && civUpstairs.HasPerished;
        if (upSaved)
            return "Misión cumplida — piso despejado, jefe Clase A caído y el civil del mezanine a salvo.";
        if (upLost)
            return "Misión cumplida en el piso, pero el civil del mezanine no sobrevivió.";
        return "Misión cumplida — civiles del piso a salvo y jefe controlado.";
    }

    void OnGUI()
    {
        if (phase != Phase.Success && phase != Phase.Defeat) return;
        GUI.depth = -80;
        if (!string.IsNullOrEmpty(endBody))
            DrawEndPanel();
        DrawEndButtons();
    }

    void DrawEndPanel()
    {
        float w = Mathf.Min(520f, Screen.width - 240f);
        float pad = 12f;
        var bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            wordWrap = true,
            alignment = TextAnchor.MiddleCenter
        };
        float bodyH = Mathf.Max(40f, bodyStyle.CalcHeight(new GUIContent(endBody), w - pad * 2f) + 8f);
        float h = pad + 28f + bodyH + pad;
        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - 110f, w, h);
        RedlineUiCards.DrawCard(rect, accentLeft: true);
        GUI.color = Color.white;
        var titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        GUI.Label(new Rect(rect.x + pad, rect.y + 8f, w - pad * 2f, 22f),
            phase == Phase.Success ? "Misión cumplida" : "Derrota", titleStyle);
        GUI.Label(new Rect(rect.x + pad, rect.y + 32f, w - pad * 2f, bodyH), endBody, bodyStyle);
    }

    void DrawEndButtons()
    {
        var btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold
        };
        float cy = Screen.height * 0.5f + 40f;
        float bw = 220f;
        float gap = 14f;
        if (phase == Phase.Success)
        {
            var menu = new Rect(Screen.width * 0.5f - bw - gap * 0.5f, cy, bw, 44f);
            var restart = new Rect(Screen.width * 0.5f + gap * 0.5f, cy, bw, 44f);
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
            var btn = new Rect(Screen.width * 0.5f - bw * 0.5f, cy, bw, 44f);
            if (GUI.Button(btn, "Reiniciar", btnStyle))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
    }
}
