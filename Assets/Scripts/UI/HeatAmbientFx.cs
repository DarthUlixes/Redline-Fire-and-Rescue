using UnityEngine;

/// <summary>
/// Lightweight Level 1 heat FX: edge vignette by zone + simple PASS-like beep in Peligro.
/// No external art required.
/// </summary>
public class HeatAmbientFx : MonoBehaviour
{
    [SerializeField] FirefighterCombatController combat;
    AudioSource beep;
    float beepTimer;

    public void Bind(FirefighterCombatController c) => combat = c;

    void Awake()
    {
        beep = gameObject.AddComponent<AudioSource>();
        beep.playOnAwake = false;
        beep.loop = false;
        beep.spatialBlend = 0f;
        beep.volume = 0.35f;
        // Tiny procedural beep clip (one-shot sine).
        int sampleRate = 22050;
        float secs = 0.08f;
        int n = Mathf.CeilToInt(sampleRate * secs);
        var clip = AudioClip.Create("PassBeep", n, 1, sampleRate, false);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sampleRate;
            data[i] = Mathf.Sin(2f * Mathf.PI * 880f * t) * (1f - t / secs);
        }
        clip.SetData(data, 0);
        beep.clip = clip;
    }

    void Update()
    {
        if (combat == null || combat.Heat == null || !combat.Heat.IsCelsiusMode)
            return;

        var z = combat.Heat.CurrentZone;
        if (z >= HeatSystem.Zone.Peligro)
        {
            beepTimer -= Time.unscaledDeltaTime;
            if (beepTimer <= 0f)
            {
                beepTimer = 0.55f;
                if (beep != null && beep.clip != null)
                    beep.Play();
            }
        }
        else
        {
            beepTimer = 0f;
        }
    }

    void OnGUI()
    {
        if (combat == null)
            combat = FindObjectOfType<FirefighterCombatController>();
        if (combat == null || combat.Heat == null || !combat.Heat.IsCelsiusMode)
            return;

        var z = combat.Heat.CurrentZone;
        if (z <= HeatSystem.Zone.Seguro)
            return;

        Color edge;
        float thickness;
        switch (z)
        {
            case HeatSystem.Zone.Entrando:
                edge = new Color(1f, 0.92f, 0.55f, 0.12f);
                thickness = 28f;
                break;
            case HeatSystem.Zone.Medio:
                edge = new Color(1f, 0.7f, 0.25f, 0.2f);
                thickness = 40f;
                break;
            case HeatSystem.Zone.Alto:
                edge = new Color(1f, 0.4f, 0.12f, 0.32f);
                thickness = 54f;
                break;
            default: // Peligro
                float pulse = 0.35f + 0.2f * Mathf.Sin(Time.unscaledTime * 8f);
                edge = new Color(1f, 0.15f, 0.05f, pulse);
                thickness = 72f;
                break;
        }

        DrawVignette(edge, thickness);
    }

    static void DrawVignette(Color c, float t)
    {
        Color prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, t), Texture2D.whiteTexture); // top
        GUI.DrawTexture(new Rect(0, Screen.height - t, Screen.width, t), Texture2D.whiteTexture); // bottom
        GUI.DrawTexture(new Rect(0, 0, t, Screen.height), Texture2D.whiteTexture); // left
        GUI.DrawTexture(new Rect(Screen.width - t, 0, t, Screen.height), Texture2D.whiteTexture); // right
        GUI.color = prev;
    }
}
