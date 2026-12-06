using UnityEngine;

/// <summary>
/// Balada-only looping BGM (sunset synths). Lives in the Level 4 scene; stops on unload.
/// </summary>
public class Level4BaladaBgm : MonoBehaviour
{
    const string ClipResource = "Audio/balada-hidden-reptile";
    const float Volume = 0.5f;

    AudioSource source;

    public static Level4BaladaBgm Ensure(Transform parent)
    {
        var existing = Object.FindObjectOfType<Level4BaladaBgm>();
        if (existing != null) return existing;
        var go = new GameObject("Level4BaladaBgm");
        if (parent != null)
            go.transform.SetParent(parent, false);
        return go.AddComponent<Level4BaladaBgm>();
    }

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = Volume;

        var clip = Resources.Load<AudioClip>(ClipResource);
        if (clip == null)
        {
            Debug.LogWarning("[Redline] Balada BGM missing at Resources/" + ClipResource);
            return;
        }
        source.clip = clip;
        source.Play();
    }

    void OnDestroy()
    {
        if (source != null && source.isPlaying)
            source.Stop();
    }
}
