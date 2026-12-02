using UnityEngine;

/// <summary>
/// Dynamic fire-station menu diorama: parallax layers + lights / smoke / embers.
/// Inspired by title-screen-firefront concept; uses game procedural pixel style.
/// </summary>
public class MainMenuStationBackdrop : MonoBehaviour
{
    struct Layer
    {
        public Transform t;
        public float baseX;
        public float parallax;
    }

    struct Ember
    {
        public Transform t;
        public Vector2 vel;
        public float life;
        public float maxLife;
        public SpriteRenderer sr;
    }

    struct Smoke
    {
        public Transform t;
        public SpriteRenderer sr;
        public float age;
        public float phase;
    }

    Layer[] layers;
    Ember[] embers;
    Smoke[] smokes;
    SpriteRenderer flagSr;
    SpriteRenderer[] truckLights;
    Transform firefighter;
    float flagTimer;
    int flagFrame;
    float breathe;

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
        var cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 5.2f;
        cam.backgroundColor = EnvironmentArt.SkyFill;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(0.6f, 2.1f, -10f);

        // Disable follow if present (menu is static framing).
        var follow = cam.GetComponent<CameraFollow2D>();
        if (follow != null) follow.enabled = false;

        var list = new System.Collections.Generic.List<Layer>();

        // Sky band (far)
        var sky = MakeSprite("Sky", EnvironmentArt.SkyBand, new Vector3(0.5f, 3.2f, 0f),
            new Vector3(28f, 14f, 1f), Color.white, -40);
        list.Add(MakeLayer(sky.transform, 0.02f));

        // Soft clouds
        for (int i = 0; i < 3; i++)
        {
            float x = -4f + i * 4.2f;
            var c = MakeSprite("Cloud" + i, FireStationMenuArt.SoftCloud,
                new Vector3(x, 4.4f + (i % 2) * 0.35f, 0f), Vector3.one * (1.4f + i * 0.15f),
                new Color(1f, 1f, 1f, 0.9f), -35);
            list.Add(MakeLayer(c.transform, 0.06f + i * 0.02f));
        }

        // Distant trees
        var trees = MakeSprite("Trees", FireStationMenuArt.Trees, new Vector3(1.2f, 0.85f, 0f),
            Vector3.one * 1.15f, Color.white, -20);
        list.Add(MakeLayer(trees.transform, 0.12f));

        // Station
        var station = MakeSprite("Station", FireStationMenuArt.Station, new Vector3(1.8f, 0.55f, 0f),
            Vector3.one * 1.05f, Color.white, -10);
        list.Add(MakeLayer(station.transform, 0.22f));

        // Flag on tower
        var flagGo = MakeSprite("Flag", FireStationMenuArt.FlagFrame(0),
            new Vector3(3.55f, 4.55f, 0f), Vector3.one * 0.9f, Color.white, -8);
        flagSr = flagGo.GetComponent<SpriteRenderer>();
        list.Add(MakeLayer(flagGo.transform, 0.22f));

        // Ladder leaning left of bay
        var ladder = MakeSprite("Ladder", FireStationMenuArt.Ladder, new Vector3(-0.35f, 0.55f, 0f),
            new Vector3(0.85f, 0.95f, 1f), Color.white, -5);
        ladder.transform.rotation = Quaternion.Euler(0f, 0f, 12f);
        list.Add(MakeLayer(ladder.transform, 0.28f));

        // Pavement
        var pave = MakeSprite("Pavement", FireStationMenuArt.Pavement, new Vector3(0.8f, 0.55f, 0f),
            new Vector3(1.2f, 1f, 1f), Color.white, 0);
        list.Add(MakeLayer(pave.transform, 0.35f));

        // Cone
        var cone = MakeSprite("Cone", FireStationMenuArt.Cone, new Vector3(-0.9f, 0.55f, 0f),
            Vector3.one * 0.85f, Color.white, 2);
        list.Add(MakeLayer(cone.transform, 0.4f));

        // Truck (reuse game pixel truck)
        float truckScale = 0.95f;
        var truck = MakeSprite("Truck", FireTruckPixelArt.Side, new Vector3(0.15f, 0.55f, 0f),
            new Vector3(truckScale, truckScale, 1f), Color.white, 5);
        // Flip so cab faces station bay (right)
        // Side art already faces +X; keep as-is.
        list.Add(MakeLayer(truck.transform, 0.48f));

        // Blinking light orbs on truck roof
        truckLights = new SpriteRenderer[2];
        for (int i = 0; i < 2; i++)
        {
            var lg = MakeSprite("TruckLight" + i, FireStationMenuArt.LightOrb,
                truck.transform.position + new Vector3(1.15f + i * 0.35f, 1.55f, 0f),
                Vector3.one * 0.55f, Color.white, 6);
            lg.transform.SetParent(truck.transform, true);
            truckLights[i] = lg.GetComponent<SpriteRenderer>();
        }

        // Firefighter idle (walk frame 0)
        firefighter = MakeSprite("Firefighter", FirefighterPixelArt.Walk(0),
            new Vector3(-1.55f, 0.55f, 0f), Vector3.one * 0.55f, Color.white, 8).transform;
        list.Add(MakeLayer(firefighter, 0.55f));

        layers = list.ToArray();

        // Smoke from bay
        smokes = new Smoke[5];
        for (int i = 0; i < smokes.Length; i++)
        {
            var s = MakeSprite("Smoke" + i, FireStationMenuArt.SmokePuff,
                new Vector3(1.0f + i * 0.15f, 1.4f, 0f), Vector3.one * (0.6f + i * 0.08f),
                Color.white, -6);
            smokes[i] = new Smoke
            {
                t = s.transform,
                sr = s.GetComponent<SpriteRenderer>(),
                age = i * 0.7f,
                phase = i * 1.3f
            };
        }

        // Embers
        embers = new Ember[18];
        for (int i = 0; i < embers.Length; i++)
            SpawnEmber(i, Random.value * 3f);
    }

    Layer MakeLayer(Transform t, float parallax) =>
        new Layer { t = t, baseX = t.localPosition.x, parallax = parallax };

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

    void SpawnEmber(int i, float lifeOffset)
    {
        if (embers[i].t == null)
        {
            var go = MakeSprite("Ember" + i, FireStationMenuArt.EmberDot,
                Vector3.zero, Vector3.one * Random.Range(0.35f, 0.7f), Color.white, 12);
            embers[i].t = go.transform;
            embers[i].sr = go.GetComponent<SpriteRenderer>();
        }

        float x = Random.Range(-0.2f, 2.4f);
        float y = Random.Range(0.8f, 2.2f);
        embers[i].t.position = new Vector3(x, y, 0f);
        embers[i].vel = new Vector2(Random.Range(-0.15f, 0.25f), Random.Range(0.35f, 0.9f));
        embers[i].maxLife = Random.Range(2.2f, 4.5f);
        embers[i].life = embers[i].maxLife - lifeOffset;
        if (embers[i].life < 0.2f) embers[i].life = embers[i].maxLife;
    }

    void Update()
    {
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
                var p = L.t.localPosition;
                p.x = L.baseX + (mx * 0.35f + drift) * L.parallax;
                L.t.localPosition = p;
            }
        }

        // Flag wave
        if (flagSr != null)
        {
            flagTimer += Time.unscaledDeltaTime;
            if (flagTimer > 0.18f)
            {
                flagTimer = 0f;
                flagFrame = (flagFrame + 1) % FireStationMenuArt.FlagFrameCount;
                flagSr.sprite = FireStationMenuArt.FlagFrame(flagFrame);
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

        // Firefighter idle breathe (parallax already set X).
        if (firefighter != null)
        {
            breathe += Time.unscaledDeltaTime;
            var p = firefighter.localPosition;
            p.y = 0.55f + Mathf.Sin(breathe * 1.6f) * 0.025f;
            firefighter.localPosition = p;
        }

        AnimateSmoke(t);
        AnimateEmbers();
    }

    void AnimateSmoke(float t)
    {
        if (smokes == null) return;
        for (int i = 0; i < smokes.Length; i++)
        {
            var s = smokes[i];
            if (s.t == null) continue;
            s.age += Time.unscaledDeltaTime * 0.35f;
            if (s.age > 4f) s.age = 0f;
            float u = s.age / 4f;
            float x = 1.05f + Mathf.Sin(t * 0.7f + s.phase) * 0.2f + i * 0.12f;
            float y = 1.35f + u * 1.8f;
            s.t.position = new Vector3(x, y, 0f);
            float scale = 0.55f + u * 0.9f;
            s.t.localScale = Vector3.one * scale;
            if (s.sr != null)
            {
                float a = (u < 0.2f ? u / 0.2f : 1f - (u - 0.2f) / 0.8f) * 0.55f;
                s.sr.color = new Color(0.82f, 0.84f, 0.88f, Mathf.Clamp01(a));
            }
            smokes[i] = s;
        }
    }

    void AnimateEmbers()
    {
        if (embers == null) return;
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < embers.Length; i++)
        {
            var e = embers[i];
            if (e.t == null) continue;
            e.life -= dt;
            if (e.life <= 0f)
            {
                SpawnEmber(i, 0f);
                continue;
            }
            var p = e.t.position;
            p.x += e.vel.x * dt;
            p.y += e.vel.y * dt;
            e.vel.x += Mathf.Sin(Time.unscaledTime * 3f + i) * 0.15f * dt;
            e.t.position = p;
            float u = e.life / e.maxLife;
            if (e.sr != null)
                e.sr.color = Color.Lerp(new Color(1f, 0.2f, 0.05f, 0f), new Color(1f, 0.75f, 0.25f, 1f), u);
            embers[i] = e;
        }
    }
}
