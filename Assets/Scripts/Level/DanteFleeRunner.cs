using UnityEngine;

/// <summary>
/// Intro prop: Dante sprints off-screen to the right, then despawns (secret city).
/// </summary>
public class DanteFleeRunner : MonoBehaviour
{
    [SerializeField] float speed = 9.5f;
    [SerializeField] float despawnX = 28f;
    [SerializeField] float walkFps = 11f;

    SpriteRenderer sr;
    float walkTimer;
    int walkFrame;
    bool running;

    public void Begin()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        running = true;
        if (sr != null)
        {
            sr.flipX = false;
            sr.sprite = FirefighterPixelArt.Walk(0);
        }
    }

    void Update()
    {
        if (!running) return;
        transform.position += Vector3.right * (speed * Time.deltaTime);

        if (sr != null)
        {
            walkTimer += Time.deltaTime * walkFps;
            if (walkTimer >= 1f)
            {
                walkTimer -= 1f;
                walkFrame = (walkFrame + 1) % 5;
                sr.sprite = FirefighterPixelArt.Walk(walkFrame);
            }
            sr.flipX = false;
        }

        if (transform.position.x >= despawnX)
        {
            running = false;
            Destroy(gameObject);
        }
    }
}
