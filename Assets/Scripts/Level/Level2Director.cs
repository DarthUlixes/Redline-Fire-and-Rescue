using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Short Spanish Beatriz beats for Level 2 objectives + win/lose.
/// </summary>
public class Level2Director : MonoBehaviour
{
    enum Phase
    {
        Intro,
        ClearSmall,
        DoorOpen,
        RescueCivilian,
        ClearMid,
        ClearBoss,
        Success,
        Defeat
    }

    [SerializeField] FirefighterCombatController combat;
    [SerializeField] FireSource smallFire;
    [SerializeField] FireSource midFire;
    [SerializeField] FireSource bossFire;
    [SerializeField] FireGateDoor door;
    [SerializeField] CivilianRescue civilian;
    [SerializeField] Texture2D beatrizPortrait;

    Phase phase = Phase.Intro;
    string title = "Beatriz";
    string body = "";
    bool showDialogue = true;
    float phaseEnter;
    bool endLogged;

    public void Bind(FirefighterCombatController c, FireSource small, FireSource mid, FireSource boss,
        FireGateDoor gate, CivilianRescue civ)
    {
        combat = c;
        smallFire = small;
        midFire = mid;
        bossFire = boss;
        door = gate;
        civilian = civ;
    }

    void Awake()
    {
        if (beatrizPortrait == null)
            beatrizPortrait = Resources.Load<Texture2D>("UI/BeatrizPortrait");
    }

    void Start()
    {
        if (combat == null) combat = FindObjectOfType<FirefighterCombatController>();
        Enter(Phase.Intro);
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
            case Phase.Intro:
                if (Time.time - phaseEnter > 3.2f || Input.GetKeyDown(KeyCode.Return))
                    Enter(Phase.ClearSmall);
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
                // Allow extinguishing mid fire before/during rescue without soft-lock.
                if (midFire != null && midFire.IsExtinguished && (civilian == null || civilian.IsRescued))
                    Enter(Phase.ClearBoss);
                break;
            case Phase.ClearMid:
                if (midFire != null && midFire.IsExtinguished)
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

    void Enter(Phase next)
    {
        phase = next;
        phaseEnter = Time.time;
        showDialogue = true;
        title = "Beatriz";

        switch (next)
        {
            case Phase.Intro:
                body = "Nivel 2 — casa habitación. Hay varios focos y un civil atrapado. Empieza por el fuego pequeño frente a la puerta.";
                break;
            case Phase.ClearSmall:
                body = "Apaga el foco pequeño para desbloquear la puerta.";
                break;
            case Phase.DoorOpen:
                body = "¡Puerta libre! Avanza con cuidado: hay obstáculos y más fuego adentro.";
                break;
            case Phase.RescueCivilian:
                body = "Rescata al civil ([E] cerca) y controla el incendio de la sala.";
                break;
            case Phase.ClearMid:
                body = "Extingue el fuego de la sala y prepárate: detrás hay un foco grande que lanza chispas.";
                break;
            case Phase.ClearBoss:
                body = "¡Cuidado con las chispas! Usa niebla para enfriar y apaga el foco grande.";
                break;
            case Phase.Success:
                body = "¡Casa asegurada! Civil a salvo y focos controlados. Buen trabajo, Dante.";
                if (!endLogged) { endLogged = true; Debug.Log("[Redline] Level 2 SUCCESS"); }
                break;
            case Phase.Defeat:
                title = "Derrota";
                body = "Misión fallida. Reinicia el nivel para intentarlo de nuevo.";
                if (!endLogged) { endLogged = true; Debug.Log("[Redline] Level 2 DEFEAT"); }
                break;
        }
    }

    void OnGUI()
    {
        GUI.depth = -80;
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

    void DrawPanel()
    {
        float w = Mathf.Min(520f, Screen.width - 280f);
        float h = 100f;
        var rect = new Rect(Screen.width * 0.5f - w * 0.5f, 12f, w, h);
        GUI.color = new Color(0.05f, 0.07f, 0.1f, 0.92f);
        GUI.Box(rect, GUIContent.none);
        GUI.color = Color.white;

        float textLeft = rect.x + 12f;
        if (beatrizPortrait != null && title == "Beatriz")
        {
            GUI.DrawTexture(new Rect(rect.x + 10f, rect.y + 12f, 56f, 56f), beatrizPortrait, ScaleMode.ScaleToFit, true);
            textLeft = rect.x + 76f;
        }

        var titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
        var bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
        GUI.Label(new Rect(textLeft, rect.y + 8f, rect.width - (textLeft - rect.x) - 12f, 20f), title, titleStyle);
        GUI.Label(new Rect(textLeft, rect.y + 30f, rect.width - (textLeft - rect.x) - 12f, 60f), body, bodyStyle);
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
