using UnityEngine;

/// <summary>
/// Cycles BeatrizRepairPixelArt idle frames: subtle breathe bob + ponytail sway.
/// Faces the truck until Dante walks past, then tracks player X.
/// Sprite art faces +X; flipX=true faces the truck (left).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class BeatrizIdleAnimator : MonoBehaviour
{
    [SerializeField] float fps = 1.6f; // slow breathe / ponytail sway
    [SerializeField] float pastSlack = 0.15f; // require clear pass before tracking

    SpriteRenderer sr;
    Transform player;
    float timer;
    int frame;
    bool trackingPlayer;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        sr.sprite = BeatrizRepairPixelArt.Idle(0);
        sr.flipX = true; // start facing the truck cab
    }

    void Update()
    {
        if (sr == null) return;

        timer += Time.deltaTime * fps;
        if (timer >= 1f)
        {
            timer -= 1f;
            frame = (frame + 1) % BeatrizRepairPixelArt.FrameCount;
            sr.sprite = BeatrizRepairPixelArt.Idle(frame);
        }

        UpdateFacing();
    }

    void UpdateFacing()
    {
        if (player == null)
        {
            var fc = FindObjectOfType<FirefighterController>();
            if (fc == null) return;
            player = fc.transform;
        }

        float px = player.position.x;
        float bx = transform.position.x;

        if (!trackingPlayer)
        {
            // Dante starts left of Beatriz; once he walks past her toward the fire, unlock.
            if (px > bx + pastSlack)
                trackingPlayer = true;
            else
            {
                sr.flipX = true; // keep looking at the truck
                return;
            }
        }

        // Track Dante: face his side of the runway.
        sr.flipX = px < bx;
    }
}
