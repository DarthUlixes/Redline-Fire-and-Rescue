using UnityEngine;

/// <summary>
/// Large fire hazard: periodically launches damaging sparks toward the player.
/// </summary>
public class SparkEmitter : MonoBehaviour
{
    [SerializeField] FireSource hostFire;
    [SerializeField] float interval = 1.6f;
    [SerializeField] float sparkSpeed = 7.5f;
    [SerializeField] float sparkDamageHeat = 18f;
    [SerializeField] float range = 14f;

    float timer;

    public void Bind(FireSource fire)
    {
        hostFire = fire;
    }

    void Update()
    {
        if (hostFire == null || hostFire.IsExtinguished) return;
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = interval + Random.Range(-0.25f, 0.35f);

        var player = FindObjectOfType<FirefighterCombatController>();
        if (player == null) return;
        Vector2 from = transform.position;
        Vector2 to = player.transform.position;
        if (Vector2.Distance(from, to) > range) return;

        LaunchSpark(from, (to - from).normalized);
    }

    void LaunchSpark(Vector2 from, Vector2 dir)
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
}

public class SparkProjectile : MonoBehaviour
{
    float heatDamage = 18f;
    float life = 3.5f;

    public void Configure(float damage, float lifetime)
    {
        heatDamage = damage;
        life = lifetime;
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var heat = other.GetComponent<HeatSystem>() ?? other.GetComponentInParent<HeatSystem>();
        if (heat == null) return;

        // Instant suit / heat punch via ambient spike helper if available.
        if (heat.IsCelsiusMode)
            heat.ApplySparkHit(heatDamage);
        else
            heat.ApplySparkHit(heatDamage);

        Destroy(gameObject);
    }
}
