using UnityEngine;

/// <summary>
/// Simple orthographic camera follow for the greybox slice.
/// </summary>
public class CameraFollow2D : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] Vector3 offset = new Vector3(0f, 1.2f, -10f);
    [SerializeField] float smoothTime = 0.12f;
    [SerializeField] Vector2 minBounds = new Vector2(-2f, -1f);
    [SerializeField] Vector2 maxBounds = new Vector2(28f, 12f);

    Vector3 velocity;

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    public void SetBounds(Vector2 min, Vector2 max)
    {
        minBounds = min;
        maxBounds = max;
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 desired = target.position + offset;
        desired.x = Mathf.Clamp(desired.x, minBounds.x, maxBounds.x);
        desired.y = Mathf.Clamp(desired.y, minBounds.y, maxBounds.y);
        desired.z = offset.z;
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
    }
}
