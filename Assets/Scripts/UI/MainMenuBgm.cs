using UnityEngine;

/// <summary>
/// Menu-only looping BGM. Plays while MainMenu is active; stops when leaving the scene.
/// </summary>
public class MainMenuBgm : MonoBehaviour
{
    const string ClipResource = "Audio/menu-small-town-garden";
    const float Volume = 0.55f;

    static MainMenuBgm instance;
    AudioSource source;

    public static MainMenuBgm Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject("MainMenuBgm");
        instance = go.AddComponent<MainMenuBgm>();
        return instance;
    }

    public static void StopNow()
    {
        if (instance == null) return;
        if (instance.source != null)
        {
            instance.source.Stop();
            instance.source.clip = null;
        }
        Destroy(instance.gameObject);
        instance = null;
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = Volume;

        var clip = Resources.Load<AudioClip>(ClipResource);
        if (clip == null)
        {
            Debug.LogWarning("[Redline] Menu BGM missing at Resources/" + ClipResource);
            return;
        }
        source.clip = clip;
        source.Play();
    }

    void OnDestroy()
    {
        if (source != null && source.isPlaying)
            source.Stop();
        if (instance == this)
            instance = null;
    }
}
