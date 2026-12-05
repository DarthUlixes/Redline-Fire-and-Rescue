using UnityEngine;

/// <summary>
/// Main menu / level select / pause UI SFX: soft hover tap + select click.
/// Hover only fires when entering a new highlighted control (no spam while held).
/// </summary>
public class MenuUiSfx : MonoBehaviour
{
    const string ResHover = "Audio/UI/ui-hover";
    const string ResSelect = "Audio/UI/ui-select";
    const float HoverVol = 0.55f;
    const float SelectVol = 0.7f;

    static MenuUiSfx instance;
    AudioSource source;
    AudioClip hoverClip;
    AudioClip selectClip;
    object lastHoverId;

    public static MenuUiSfx Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject("MenuUiSfx");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MenuUiSfx>();
        return instance;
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
        source.loop = false;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;

        hoverClip = Resources.Load<AudioClip>(ResHover);
        selectClip = Resources.Load<AudioClip>(ResSelect);
        if (hoverClip == null)
            Debug.LogWarning("[Redline] Menu UI hover clip missing at Resources/" + ResHover);
        if (selectClip == null)
            Debug.LogWarning("[Redline] Menu UI select clip missing at Resources/" + ResSelect);
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    /// <summary>
    /// Call each OnGUI pass for a menu button. Plays hover only when this control
    /// becomes newly highlighted; clears when the pointer leaves it.
    /// </summary>
    public static void TickHover(object controlId, bool isHovered)
    {
        var sfx = Ensure();
        if (!isHovered)
        {
            if (Equals(sfx.lastHoverId, controlId))
                sfx.lastHoverId = null;
            return;
        }

        if (Equals(sfx.lastHoverId, controlId))
            return;

        sfx.lastHoverId = controlId;
        sfx.PlayClip(sfx.hoverClip, HoverVol);
    }

    public static void PlaySelect()
    {
        var sfx = Ensure();
        sfx.PlayClip(sfx.selectClip, SelectVol);
    }

    void PlayClip(AudioClip clip, float volume)
    {
        if (clip == null || source == null) return;
        source.PlayOneShot(clip, volume);
    }
}
