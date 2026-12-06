using UnityEngine;

/// <summary>
/// Cycles BeatrizRepairPixelArt idle frames: subtle breathe bob + ponytail sway.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class BeatrizIdleAnimator : MonoBehaviour
{
    [SerializeField] float fps = 1.6f; // slow breathe / ponytail sway

    SpriteRenderer sr;
    float timer;
    int frame;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        sr.sprite = BeatrizRepairPixelArt.Idle(0);
    }

    void Update()
    {
        if (sr == null) return;
        timer += Time.deltaTime * fps;
        if (timer < 1f) return;
        timer -= 1f;
        frame = (frame + 1) % BeatrizRepairPixelArt.FrameCount;
        sr.sprite = BeatrizRepairPixelArt.Idle(frame);
    }
}
