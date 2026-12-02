using UnityEngine;

/// <summary>
/// Quiet fire-station menu diorama: full-bleed cheerful sky + road,
/// drifting clouds, swaying bushes, Mexico flag wave. No firefighter / bay fire.
/// </summary>
public class MainMenuStationBackdrop : MonoBehaviour
{
    struct Layer
    {
        public Transform t;
        public float baseX;
        public float baseY;
        public float parallax;
        public float swayAmp;
        public float swaySpeed;
        public float swayPhase;
        public bool driftCloud;
        public float cloudSpeed;
    }

    Layer[] layers;
    SpriteRenderer flagSr;
    SpriteRenderer[] truckLights;
    Transform skyTf;
    Transform pavementTf;
    Transform grassTf;
    Camera cam;
    float flagTimer;
    int flagFrame;

    public static MainMenuStationBackdrop Ensure()
    {
        var existing = FindObjectOfType<MainMenuStationBackdrop>();
        if (existing != null) return existing;
        var go = new GameObject("MainMenuStationBackdrop");
        return go.AddComponent<MainMenuStationBackdrop>();
    }

    void Awake()
    {
        BuildScene();
    }

    void BuildScene()
    {
        cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 5.2f;
        cam.backgroundColor = FireStationMenuArt.MenuSkyFill;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(0.6f, 2.1f, -10f);

        var follow = cam.GetComponent<CameraFollow2D>();
        if (follow != null) follow.enabled = false;

        // Full-bleed sky fill behind everything (kills grey Game-view pillars).
        var fillGo = new GameObject("MenuViewportFill");
        var fill = fillGo.AddComponent<CameraViewportFill>();
        fill.Bind(cam, FireStationMenuArt.MenuSkyFill);

        var list = new System.Collections.Generic.List<Layer>();

        // Sky band (far) — resized each frame to cover aspect.
        var sky = MakeSprite("Sky", FireStationMenuArt.MenuSkyBand, new Vector3(0.6f, 3.0f, 0f),
            new Vector3(40f, 16f, 1f), Color.white, -40);
        skyTf = sky.transform;
        list.Add(MakeLayer(skyTf, 0.02f));

        // Soft drifting clouds
        for (int i = 0; i < 4; i++)
        {
            float x = -6f + i * 4.0f;
            float y = 4.2f + (i % 2) * 0.45f + (i % 3) * 0.1f;
            float sc = 1.35f + i * 0.12f;
            var c = MakeSprite("Cloud" + i, FireStationMenuArt.SoftCloud,
                new Vector3(x, y, 0f), Vector3.one * sc,
                new Color(1f, 1f, 1f, 0.92f), -35);
            var L = MakeLayer(c.transform, 0.05f + i * 0.015f);
            L.driftCloud = true;
            L.cloudSpeed = 0.12f + i * 0.03f;
            L.swayAmp = 0.04f;
            L.swaySpeed = 0.35f + i * 0.05f;
            L.swayPhase = i * 1.1f;
            list.Add(L);
        }

        // Distant bushes / trees (gentle sway)
        var trees = MakeSprite("Trees", FireStationMenuArt.Trees, new Vector3(1.2f, 0.85f, 0f),
            Vector3.one * 1.15f, Color.white, -20);
        var treesLayer = MakeLayer(trees.transform, 0.12f);
        treesLayer.swayAmp = 0.035f;
        treesLayer.swaySpeed = 1.1f;
        treesLayer.swayPhase = 0.4f;
        list.Add(treesLayer);

        // Extra left/right bush strips for fuller horizon
        var treesL = MakeSprite("TreesL", FireStationMenuArt.Trees, new Vector3(-5.5f, 0.8f, 0f),
            new Vector3(-1.05f, 1.05f, 1f), Color.white, -21);
        var tl = MakeLayer(treesL.transform, 0.1f);
        tl.swayAmp = 0.03f; tl.swaySpeed = 0.95f; tl.swayPhase = 1.7f;
        list.Add(tl);

        var treesR = MakeSprite("TreesR", FireStationMenuArt.Trees, new Vector3(7.2f, 0.82f, 0f),
            Vector3.one * 1.08f, Color.white, -21);
        var tr = MakeLayer(treesR.transform, 0.1f);
        tr.swayAmp = 0.032f; tr.swaySpeed = 1.05f; tr.swayPhase = 2.4f;
        list.Add(tr);

        // Station
        var station = MakeSprite("Station", FireStationMenuArt.Station, new Vector3(1.8f, 0.55f, 0f),
            Vector3.one * 1.05f, Color.white, -10);
        list.Add(MakeLayer(station.transform, 0.22f));

        // Mexico flag REPLACES the old roof flag (same pole tip; one flag only, small).
        var flagGo = MakeSprite("Flag", FireStationMenuArt.MexicoFlagFrame(0),
            new Vector3(3.55f, 4.55f, 0f), Vector3.one * 0.72f, Color.white, -8);
        flagSr = flagGo.GetComponent<SpriteRenderer>();
        list.Add(MakeLayer(flagGo.transform, 0.22f));

        // Grass / césped strip behind the curb (full-bleed with road)
        var grass = MakeSprite("Grass", FireStationMenuArt.GrassStrip, new Vector3(0.6f, 0.55f, 0f),
            new Vector3(2.2f, 1.1f, 1f), Color.white, -2);
        grassTf = grass.transform;
        list.Add(MakeLayer(grassTf, 0.32f));

        // Pavement / road — resized to full camera width
        var pave = MakeSprite("Pavement", FireStationMenuArt.Pavement, new Vector3(0.6f, 0.55f, 0f),
            new Vector3(2.2f, 1.05f, 1f), Color.white, 0);
        pavementTf = pave.transform;
        list.Add(MakeLayer(pavementTf, 0.35f));

        // Truck only (no firefighter)
        float truckScale = 0.95f;
        var truck = MakeSprite("Truck", FireTruckPixelArt.Side, new Vector3(0.15f, 0.55f, 0f),
            new Vector3(truckScale, truckScale, 1f), Color.white, 5);
        list.Add(MakeLayer(truck.transform, 0.48f));

        // Soft truck light blink (station vibe, not bay fire)
        truckLights = new SpriteRenderer[2];
        for (int i = 0; i < 2; i++)
        {
            var lg = MakeSprite("TruckLight" + i, FireStationMenuArt.LightOrb,
                truck.transform.position + new Vector3(1.15f + i * 0.35f, 1.55f, 0f),
                Vector3.one * 0.55f, Color.white, 6);
            lg.transform.SetParent(truck.transform, true);
            truckLights[i] = lg.GetComponent<SpriteRenderer>();
        }

        layers = list.ToArray();
        FitFullBleed();
    }

    Layer MakeLayer(Transform t, float parallax) =>
        new Layer
        {
            t = t,
            baseX = t.localPosition.x,
            baseY = t.localPosition.y,
            parallax = parallax
        };

    GameObject MakeSprite(string name, Sprite sp, Vector3 pos, Vector3 scale, Color tint, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.color = tint;
        sr.sortingOrder = order;
        if (sr.sprite != null && sr.sprite.texture != null)
            sr.sprite.texture.filterMode = FilterMode.Point;
        return go;
    }

    void FitFullBleed()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        float halfH = cam.orthographicSize;
        float halfW = halfH * Mathf.Max(0.5f, cam.aspect);

        if (skyTf != null)
        {
            // Sprite unit size ≈ 0.5 x 8; scale to cover with margin.
            float worldW = halfW * 2.6f;
            float worldH = halfH * 2.8f;
            skyTf.localScale = new Vector3(worldW / 0.5f, worldH / 8f, 1f);
        }

        float need = halfW * 2.4f;

        if (pavementTf != null && FireStationMenuArt.Pavement != null)
        {
            float spriteW = FireStationMenuArt.Pavement.bounds.size.x;
            float sx = need / Mathf.Max(0.01f, spriteW);
            var ls = pavementTf.localScale;
            pavementTf.localScale = new Vector3(sx, ls.y, 1f);
        }

        if (grassTf != null && FireStationMenuArt.GrassStrip != null)
        {
            float spriteW = FireStationMenuArt.GrassStrip.bounds.size.x;
            float sx = need / Mathf.Max(0.01f, spriteW);
            var ls = grassTf.localScale;
            grassTf.localScale = new Vector3(sx, ls.y, 1f);
        }
    }

    void Update()
    {
        FitFullBleed();

        float t = Time.unscaledTime;
        float mx = 0f;
        if (Application.isFocused)
        {
            mx = (Input.mousePosition.x / Mathf.Max(1f, Screen.width) - 0.5f) * 2f;
            mx = Mathf.Clamp(mx, -1f, 1f);
        }
        float drift = Mathf.Sin(t * 0.25f) * 0.08f;

        if (layers != null)
        {
            for (int i = 0; i < layers.Length; i++)
            {
                var L = layers[i];
                if (L.t == null) continue;

                float x = L.baseX + (mx * 0.35f + drift) * L.parallax;
                float y = L.baseY;

                if (L.driftCloud)
                {
                    // Continuous horizontal drift; wrap across a wide band.
                    x = L.baseX + Mathf.Repeat(t * L.cloudSpeed + L.swayPhase * 3f, 22f) - 11f;
                    y = L.baseY + Mathf.Sin(t * L.swaySpeed + L.swayPhase) * L.swayAmp;
                }
                else if (L.swayAmp > 0f)
                {
                    // Bushes: gentle bob + tiny rotation sway.
                    y = L.baseY + Mathf.Sin(t * L.swaySpeed + L.swayPhase) * L.swayAmp;
                    float rot = Mathf.Sin(t * L.swaySpeed * 0.85f + L.swayPhase) * 1.8f;
                    L.t.localRotation = Quaternion.Euler(0f, 0f, rot);
                }

                L.t.localPosition = new Vector3(x, y, L.t.localPosition.z);
            }
        }

        // Mexico flag wave
        if (flagSr != null)
        {
            flagTimer += Time.unscaledDeltaTime;
            if (flagTimer > 0.16f)
            {
                flagTimer = 0f;
                flagFrame = (flagFrame + 1) % FireStationMenuArt.MexicoFlagFrameCount;
                flagSr.sprite = FireStationMenuArt.MexicoFlagFrame(flagFrame);
            }
        }

        // Truck lights flash
        if (truckLights != null)
        {
            bool on = (Mathf.FloorToInt(t * 3.2f) % 2) == 0;
            for (int i = 0; i < truckLights.Length; i++)
            {
                if (truckLights[i] == null) continue;
                bool lit = on ^ (i == 1 && (Mathf.FloorToInt(t * 3.2f) % 4) > 1);
                truckLights[i].enabled = lit;
                truckLights[i].color = lit
                    ? new Color(1f, 0.35f + (i * 0.2f), 0.15f, 0.95f)
                    : Color.clear;
            }
        }
    }
}
