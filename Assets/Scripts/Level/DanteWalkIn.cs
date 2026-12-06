using UnityEngine;

/// <summary>
/// Dante walks from off-screen to a stop point (Balada Virgilio praise beat).
/// </summary>
public class DanteWalkIn : MonoBehaviour
{
    [SerializeField] float speed = 6.2f;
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
            sr.flipX = walkLeft; // art faces +X by default; flip when walking left
            sr.sprite = FirefighterPixelArt.Walk(0);
        }
        running = true;
        arrived = false;
    }

    void Update()
    {
        if (!running) return;

        Vector3 p = transform.position;
        Vector3 to = target - p;
        to.z = 0f;
        float step = speed * Time.deltaTime;
        if (to.magnitude <= step)
        {
            transform.position = new Vector3(target.x, target.y, p.z);
            running = false;
            arrived = true;
            if (sr != null) sr.sprite = FirefighterPixelArt.Walk(0);
            return;
        }

        transform.position = p + to.normalized * step;

        if (sr != null)
        {
            walkTimer += Time.deltaTime * walkFps;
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
