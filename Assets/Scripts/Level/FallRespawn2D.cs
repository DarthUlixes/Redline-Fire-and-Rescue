using UnityEngine;

/// <summary>
/// Soft death: if the player falls below a Y threshold, snap back to spawn.
/// Used by Level 1 tutorial so a void fall does not soft-lock Play Mode.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class FallRespawn2D : MonoBehaviour
{
    [SerializeField] Vector3 spawnPosition;
    [SerializeField] float fallY = -6f;
    [SerializeField] float respawnCooldown = 0.35f;

    Rigidbody2D rb;
    float lastRespawnTime = -999f;

    public void Configure(Vector3 spawn, float voidY = -6f)
    {
        spawnPosition = spawn;
        fallY = voidY;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        if (transform.position.y > fallY)
            return;
        if (Time.time - lastRespawnTime < respawnCooldown)
            return;

        lastRespawnTime = Time.time;
        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.position = spawnPosition;
        }
        transform.position = spawnPosition;
    }
}
