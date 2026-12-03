using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Esc pause overlay: Continuar / Salir al menú. Spanish. Freezes Time.timeScale.
/// </summary>
public class GamePauseMenu : MonoBehaviour
{
    bool paused;
    float savedTimeScale = 1f;
    Texture2D whiteTex;

    void Awake()
    {
        whiteTex = Texture2D.whiteTexture;
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;

        if (paused)
            Resume();
        else
            Pause();
    }

    void Pause()
    {
        if (paused) return;
        paused = true;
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
        // Transparent orange card (match main menu).
        GUI.color = new Color(0.95f, 0.48f, 0.12f, 0.55f);
        GUI.DrawTexture(panel, whiteTex);
        GUI.color = new Color(1f, 0.62f, 0.18f, 0.92f);
        GUI.DrawTexture(new Rect(panel.x, panel.y, panel.width, 4f), whiteTex);
        GUI.color = Color.white;

        var title = new GUIStyle(GUI.skin.label)
        {
            fontSize = 26,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        GUI.Label(new Rect(panel.x, panel.y + 24f, panel.width, 36f), "Pausa", title);

        var btn = new GUIStyle(GUI.skin.button)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        if (GUI.Button(new Rect(panel.x + 40f, panel.y + 90f, panel.width - 80f, 44f), "Continuar", btn))
            Resume();

        if (GUI.Button(new Rect(panel.x + 40f, panel.y + 148f, panel.width - 80f, 44f), "Salir al menú", btn))
        {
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
