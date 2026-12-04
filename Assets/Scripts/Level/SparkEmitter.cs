using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Boss fire hazard: directed spark shots (original) plus a 3-spark rise-then-fall dodge volley.
/// While a volley is live, no other spark attacks fire.
/// </summary>
public class SparkEmitter : MonoBehaviour
{
    [SerializeField] FireSource hostFire;
    [SerializeField] float directedInterval = 1.6f;
    [SerializeField] float volleyInterval = 4.2f;
    [SerializeField] float sparkSpeed = 7.5f;
    [SerializeField] float sparkDamageHeat = 18f;
    [SerializeField] float range = 14f;
    /// <summary>Horizontal spacing between the three volley sparks (gap to dodge through).</summary>
    [SerializeField] float volleyGap = 3.0f;

    float directedTimer;
    float volleyTimer = 2.0f;
    readonly List<GameObject> liveVolleySparks = new List<GameObject>(4);

    public void Bind(FireSource fire)
    {
        hostFire = fire;
    }

    bool VolleyLive
    {
        get
        {
            PruneVolleyList();
            return liveVolleySparks.Count > 0;
        }
    }

    void PruneVolleyList()
    {
        for (int i = liveVolleySparks.Count - 1; i >= 0; i--)
        {
            if (liveVolleySparks[i] == null)
                liveVolleySparks.RemoveAt(i);
        }
    }

    void Update()
    {
        if (hostFire == null || hostFire.IsExtinguished) return;

        var player = FindObjectOfType<FirefighterCombatController>();
        if (player == null) return;
        Vector2 from = transform.position;
        Vector2 to = player.transform.position;
        if (Vector2.Distance(from, to) > range) return;

        float dt = Time.deltaTime;

        // Exclusive: while rise/fall volley sparks exist, suppress all other spark attacks.
        if (VolleyLive)
        {
            directedTimer = Mathf.Max(directedTimer, 0.35f);
            volleyTimer = Mathf.Max(volleyTimer, 0.8f);
            return;
        }

        directedTimer -= dt;
        volleyTimer -= dt;

        if (directedTimer <= 0f)
        {
            directedTimer = directedInterval + Random.Range(-0.25f, 0.35f);
            LaunchDirectedSpark(from, (to - from).normalized);
        }

        if (volleyTimer <= 0f)
        {
            volleyTimer = volleyInterval + Random.Range(-0.4f, 0.5f);
            LaunchDodgeVolley(from, to.x);
        }
    }

    void LaunchDirectedSpark(Vector2 from, Vector2 dir)
    {
        var go = new GameObject("Spark");
        go.transform.position = from + dir * 0.4f;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GreyboxSpriteUtil.White;
        sr.color = new Color(1f, 0.55f, 0.12f, 0.95f);
        sr.sortingOrder = 14;
        go.transform.localScale = new Vector3(0.35f, 0.22f, 1f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0.35f;
        rb.velocity = dir * sparkSpeed + Vector2.up * Random.Range(0.5f, 2.2f);

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.25f;

        var spark = go.AddComponent<SparkProjectile>();
        spark.Configure(sparkDamageHeat, 3.5f);
    }

    /// <summary>
    /// Three sparks rise, then fall slowly with wide horizontal gaps to dodge through.
    /// </summary>
    void LaunchDodgeVolley(Vector2 origin, float playerX)
    {
        liveVolleySparks.Clear();

        // Wide gaps (~3.0u) so the player can clearly step between columns.
        float midX = Mathf.Clamp(playerX, origin.x - 8f, origin.x - 1.2f);
        float g = Mathf.Max(2.4f, volleyGap);
        float[] xs = { midX - g, midX, midX + g };
        for (int i = 0; i < xs.Length; i++)
        {
            float x = xs[i];
            var go = new GameObject("SparkVolley");
            go.transform.position = new Vector3(x, origin.y + 0.2f, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GreyboxSpriteUtil.White;
            sr.color = new Color(1f, 0.45f, 0.08f, 0.95f);
            sr.sortingOrder = 14;
            go.transform.localScale = new Vector3(0.4f, 0.4f, 1f);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.28f;

            var spark = go.AddComponent<SparkProjectile>();
            spark.Configure(sparkDamageHeat * 0.9f, 6.5f);

            var arc = go.AddComponent<RisingFallingSpark>();
            arc.Configure(
                riseHeight: 3.4f + i * 0.15f,
                riseSeconds: 0.55f,
                hangSeconds: 0.18f,
                fallSpeed: 2.1f);

            liveVolleySparks.Add(go);
        }
    }
}

/// <summary>Scripted rise → brief hang → slow fall (dodgeable boss volley spark).</summary>
public class RisingFallingSpark : MonoBehaviour
{
    float riseHeight = 3.4f;
    float riseSeconds = 0.55f;
    float hangSeconds = 0.18f;
    float fallSpeed = 2.1f;

    Vector3 start;
    float t;
    enum Phase { Rise, Hang, Fall }
    Phase phase = Phase.Rise;

    public void Configure(float riseHeight, float riseSeconds, float hangSeconds, float fallSpeed)
    {
        this.riseHeight = riseHeight;
        this.riseSeconds = Mathf.Max(0.1f, riseSeconds);
        this.hangSeconds = Mathf.Max(0f, hangSeconds);
        this.fallSpeed = Mathf.Max(0.4f, fallSpeed);
    }

    void Start()
    {
        start = transform.position;
    }

    void Update()
    {
        t += Time.deltaTime;
        switch (phase)
        {
            case Phase.Rise:
            {
                float u = Mathf.Clamp01(t / riseSeconds);
                float eased = 1f - (1f - u) * (1f - u);
                transform.position = start + Vector3.up * (riseHeight * eased);
                if (u >= 1f)
                {
                    phase = Phase.Hang;
                    t = 0f;
                    start = transform.position;
                }
                break;
            }
            case Phase.Hang:
                if (t >= hangSeconds)
                {
                    phase = Phase.Fall;
                    t = 0f;
                    start = transform.position;
                }
                break;
            case Phase.Fall:
                transform.position = start + Vector3.down * (fallSpeed * t);
                // Despawn when well below ground.
                if (transform.position.y < -2f)
                    Destroy(gameObject);
                break;
        }
    }
}

public class SparkProjectile : MonoBehaviour
{
    float heatDamage = 18f;
    float life = 3.5f;
    bool dead;

    public void Configure(float damage, float lifetime)
    {
        heatDamage = damage;
        life = lifetime;
    }

    /// <summary>Hose / extinguisher stream snuffed this spark — no suit damage. True if newly destroyed.</summary>
    public bool ExtinguishByAgent()
    {
        if (dead) return false;
        dead = true;
        Destroy(gameObject);
        return true;
    }

    void Update()
    {
        if (dead) return;
        life -= Time.deltaTime;
        if (life <= 0f) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (dead || other == null) return;

        // Body hitbox only — never the spray plume / tool child colliders.
        // Require the player's root CapsuleCollider2D (same GO as FirefighterController).
        var fighter = other.GetComponent<FirefighterController>()
                      ?? other.GetComponentInParent<FirefighterController>();
        if (fighter == null) return;
        var body = fighter.GetComponent<CapsuleCollider2D>();
        if (body == null || other != body) return;

        var heat = fighter.GetComponent<HeatSystem>();
        if (heat == null) return;

        heat.ApplySparkHit(heatDamage);
        dead = true;
        Destroy(gameObject);
    }
}
