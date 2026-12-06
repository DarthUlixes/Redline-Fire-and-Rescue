using UnityEngine;

/// <summary>
/// Dante walks from off-screen to a stop point (Balada Virgilio praise beat).
/// </summary>
public class DanteWalkIn : MonoBehaviour
{
    [SerializeField] float speed = 7.5f;
    [SerializeField] float walkFps = 11f;
    [SerializeField] Vector3 target;
    [SerializeField] bool faceLeft;

    SpriteRenderer sr;
    float walkTimer;
    int walkFrame;
    bool running;
    bool arrived;

    public bool Arrived => arrived;

    public void Begin(Vector3 start, Vector3 stop, bool walkLeft)
    {
        transform.position = start;
        target = stop;
        faceLeft = walkLeft;
        sr = GetComponentInChildren<SpriteRenderer>();
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.flipX = walkLeft;
            sr.sprite = FirefighterPixelArt.Walk(0);
        }
        running = true;
        arrived = false;

        // Already at stop (or NaN) → arrive immediately so dialogue never hangs.
        float dx = stop.x - start.x;
        if (float.IsNaN(dx) || float.IsInfinity(dx) || Mathf.Abs(dx) < 0.2f)
            ForceArrive();
    }

    public void ForceArrive()
    {
        var p = transform.position;
        transform.position = new Vector3(target.x, target.y, p.z);
        running = false;
        arrived = true;
        if (sr != null) sr.sprite = FirefighterPixelArt.Walk(0);
    }

    void Update()
    {
        if (!running || arrived) return;

        Vector3 p = transform.position;
        float dx = target.x - p.x;
        float step = speed * Time.deltaTime;
        // Prefer unscaled time so DialogueFrozen / timescale quirks cannot stall the beat.
        if (Time.timeScale <= 0.01f)
            step = speed * Time.unscaledDeltaTime;

        if (Mathf.Abs(dx) <= step)
        {
            ForceArrive();
            return;
        }

        float dir = Mathf.Sign(dx);
        transform.position = new Vector3(p.x + dir * step, p.y, p.z);

        if (sr != null)
        {
            walkTimer += (Time.timeScale > 0.01f ? Time.deltaTime : Time.unscaledDeltaTime) * walkFps;
            if (walkTimer >= 1f)
            {
                walkTimer -= 1f;
                walkFrame = (walkFrame + 1) % 5;
                sr.sprite = FirefighterPixelArt.Walk(walkFrame);
            }
            sr.flipX = faceLeft;
        }
    }
}
