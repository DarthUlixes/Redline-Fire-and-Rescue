using UnityEngine;

/// <summary>
/// Child of the follow camera: local-space fill quad so letterbox is gone without breaking CameraFollow2D.
/// </summary>
[DefaultExecutionOrder(50)]
public class CameraViewportFill : MonoBehaviour
{
    [SerializeField] Camera cam;
    [SerializeField] Color fillColor = new Color(0.48f, 0.58f, 0.70f, 1f); // EnvironmentArt.SkyFill
    SpriteRenderer sr;

    public void Bind(Camera camera, Color color)
    {
        cam = camera;
        fillColor = color;
        if (cam != null)
            transform.SetParent(cam.transform, false);
        EnsureVisual();
        Resize();
    }

    void Awake() => EnsureVisual();

    void LateUpdate() => Resize();

    void EnsureVisual()
    {
        if (sr != null) return;
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = GreyboxSpriteUtil.White;
        sr.color = fillColor;
        sr.sortingOrder = -40;
        // Sit in front of far clip clutter but behind gameplay (camera looks down -Z).
        transform.localPosition = new Vector3(0f, 0f, 10f);
        transform.localRotation = Quaternion.identity;
    }

    void Resize()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || sr == null) return;

        // Local scale only — never overwrite camera world position (follow owns that).
        float h = cam.orthographicSize * 2.4f;
        float w = h * Mathf.Max(0.5f, cam.aspect) * 1.2f;
        transform.localPosition = new Vector3(0f, 0f, 10f);
        transform.localScale = new Vector3(w, h, 1f);
        sr.color = fillColor;
    }
}
