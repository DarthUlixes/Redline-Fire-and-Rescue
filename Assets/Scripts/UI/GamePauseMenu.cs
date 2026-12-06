using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Esc / Circle pause overlay: Continuar / Salir al menú. Spanish. Freezes Time.timeScale.
/// Gamepad: stick/D-pad moves focus; Cross confirms; mouse still works.
/// </summary>
public class GamePauseMenu : MonoBehaviour
{
    bool paused;
    float savedTimeScale = 1f;
    Texture2D whiteTex;
    int focus;

    void Awake()
    {
        whiteTex = Texture2D.whiteTexture;
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape) && !RedlineGamepad.PauseDown()) return;

        if (paused)
            Resume();
        else
            Pause();
    }

    void Pause()
    {
        if (paused) return;
        paused = true;
        focus = 0;
        savedTimeScale = Time.timeScale <= 0.01f ? 1f : Time.timeScale;
        Time.timeScale = 0f;
    }

    void Resume()
    {
        if (!paused) return;
        paused = false;
        Time.timeScale = savedTimeScale > 0.01f ? savedTimeScale : 1f;
    }

    void OnGUI()
    {
        if (!paused) return;
        GUI.depth = -120;

        GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.78f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), whiteTex);
        GUI.color = Color.white;

        float w = 360f;
        float h = 220f;
        var panel = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);
        RedlineUiCards.DrawCard(panel, accentLeft: false);

        RedlineUiCards.DrawSectionHeader(
            new Rect(panel.x + 20f, panel.y + 28f, panel.width - 40f, 28f), "Pausa", 20);

        var btn = new GUIStyle(GUI.skin.button)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        RedlineMenuFocus.BeginGroup(2, ref focus);
        var r0 = new Rect(panel.x + 40f, panel.y + 90f, panel.width - 80f, 44f);
        var r1 = new Rect(panel.x + 40f, panel.y + 148f, panel.width - 80f, 44f);
        if (RedlineMenuFocus.IsFocused(0)) RedlineMenuFocus.DrawFocusFrame(r0);
        if (RedlineMenuFocus.IsFocused(1)) RedlineMenuFocus.DrawFocusFrame(r1);

        bool cont = RedlineUiCards.Button(r0, "Continuar", btn) || RedlineMenuFocus.Activated(0);
        bool quit = RedlineUiCards.Button(r1, "Salir al menú", btn) || RedlineMenuFocus.Activated(1);
        RedlineMenuFocus.EndGroup();

        if (cont)
        {
            if (RedlineMenuFocus.Activated(0)) MenuUiSfx.PlaySelect();
            Resume();
        }

        if (quit)
        {
            if (RedlineMenuFocus.Activated(1)) MenuUiSfx.PlaySelect();
            Resume();
            MainMenuController.GoToMainMenu();
        }
    }

    void OnDisable()
    {
        if (paused)
            Time.timeScale = savedTimeScale > 0.01f ? savedTimeScale : 1f;
        paused = false;
    }
}
