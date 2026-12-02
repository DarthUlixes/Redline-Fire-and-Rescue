using UnityEngine;

/// <summary>
/// Orthographic camera follow for Level 1/2. Tracks the firefighter across the runway.
/// </summary>
[DefaultExecutionOrder(-40)]
public class CameraFollow2D : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] Vector3 offset = new Vector3(1.2f, 1.35f, -10f);
    [SerializeField] float smoothTime = 0.1f;
    [SerializeField] Vector2 minBounds = new Vector2(2.8f, 2.0f);
    [SerializeField] Vector2 maxBounds = new Vector2(38f, 4.5f);
    [SerializeField] float lookAhead = 1.4f;

    Vector3 velocity;

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        enabled = true;
    }

    public void SetBounds(Vector2 min, Vector2 max)
    {
        minBounds = min;
        maxBounds = max;
    }

    public void SetOffset(Vector3 next) => offset = next;

    void LateUpdate()
    {
        if (target == null)
        {
            var player = FindObjectOfType<FirefighterController>();
            if (player != null) target = player.transform;
            if (target == null) return;
        }

        float face = 1f;
        var fc = target.GetComponent<FirefighterController>();
        if (fc != null) face = fc.Facing;

        Vector3 desired = target.position + offset;
        desired.x += face * lookAhead;
        desired.x = Mathf.Clamp(desired.x, minBounds.x, maxBounds.x);
        desired.y = Mathf.Clamp(desired.y, minBounds.y, maxBounds.y);
        desired.z = offset.z;
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
    }
}
