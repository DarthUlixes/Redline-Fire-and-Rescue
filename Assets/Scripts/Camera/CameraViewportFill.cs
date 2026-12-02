using UnityEngine;

/// <summary>
/// Stretches a far-back quad to cover the orthographic camera view (kills grey letterbox sides).
/// </summary>
public class CameraViewportFill : MonoBehaviour
{
    [SerializeField] Camera cam;
    [SerializeField] Color fillColor = new Color(0.88f, 0.84f, 0.76f, 1f);
    SpriteRenderer sr;

    public void Bind(Camera camera, Color color)
    {
        cam = camera;
        fillColor = color;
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
        sr.sortingOrder = -20;
        transform.position = new Vector3(0f, 2.5f, 5f);
    }

    void Resize()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || sr == null) return;

        float h = cam.orthographicSize * 2.2f;
        float w = h * cam.aspect * 1.15f;
        transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 5f);
        transform.localScale = new Vector3(w, h, 1f);
        sr.color = fillColor;
    }
}
