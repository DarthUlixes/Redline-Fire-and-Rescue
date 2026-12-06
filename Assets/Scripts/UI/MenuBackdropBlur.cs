using UnityEngine;

/// <summary>
/// Real Gaussian desenfoque of the station camera behind main-menu buttons.
/// Soft separable blur — no milky frost wash. Built-in RP OnRenderImage.
/// </summary>
[RequireComponent(typeof(Camera))]
public class MenuBackdropBlur : MonoBehaviour
{
    static MenuBackdropBlur instance;

    [SerializeField] bool blurActive;
    [SerializeField] int downsample = 1;
    // Halved vs first ship (was iterations=3, blurSize=1.35).
    [SerializeField] int iterations = 2;
    [SerializeField] float blurSize = 0.675f;

    Material mat;
    Shader shader;

    public static MenuBackdropBlur EnsureOn(Camera cam)
    {
        if (cam == null) return null;
        var existing = cam.GetComponent<MenuBackdropBlur>();
        if (existing != null)
        {
            instance = existing;
            return existing;
        }
        instance = cam.gameObject.AddComponent<MenuBackdropBlur>();
        return instance;
    }

    public static void SetActive(bool on)
    {
        if (instance == null)
        {
            var cam = Camera.main;
            if (cam != null) EnsureOn(cam);
        }
        if (instance != null)
            instance.blurActive = on;
    }

    void Awake()
    {
        instance = this;
        EnsureMaterial();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
        if (mat != null)
        {
            if (Application.isPlaying)
                Destroy(mat);
            else
                DestroyImmediate(mat);
            mat = null;
        }
    }

    void EnsureMaterial()
    {
        if (mat != null) return;
        // Resources path keeps Hidden shader from being stripped in player builds.
        shader = Resources.Load<Shader>("Shaders/MenuGaussianBlur");
        if (shader == null)
            shader = Shader.Find("Hidden/Redline/MenuGaussianBlur");
        if (shader == null)
        {
            Debug.LogWarning("[Redline] MenuGaussianBlur shader missing — backdrop stays sharp.");
            return;
        }
        mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
    }

    void OnRenderImage(RenderTexture src, RenderTexture dest)
    {
        EnsureMaterial();
        if (!blurActive || mat == null)
        {
            Graphics.Blit(src, dest);
            return;
        }

        int ds = Mathf.Clamp(downsample, 0, 3);
        int w = Mathf.Max(1, src.width >> ds);
        int h = Mathf.Max(1, src.height >> ds);

        var rtA = RenderTexture.GetTemporary(w, h, 0, src.format);
        var rtB = RenderTexture.GetTemporary(w, h, 0, src.format);
        rtA.filterMode = FilterMode.Bilinear;
        rtB.filterMode = FilterMode.Bilinear;

        // Downsample first (cheap soft base).
        Graphics.Blit(src, rtA);

        int passes = Mathf.Max(1, iterations);
        for (int i = 0; i < passes; i++)
        {
            float size = blurSize * (1f + i * 0.35f);
            mat.SetFloat("_BlurSize", size);
            Graphics.Blit(rtA, rtB, mat, 0); // horizontal
            Graphics.Blit(rtB, rtA, mat, 1); // vertical
        }

        Graphics.Blit(rtA, dest);
        RenderTexture.ReleaseTemporary(rtA);
        RenderTexture.ReleaseTemporary(rtB);
    }
}
