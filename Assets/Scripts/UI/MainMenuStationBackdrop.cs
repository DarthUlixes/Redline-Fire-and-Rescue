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
    Transform grassUnderTf;
    Transform stationTf;
    Transform clockHourTf;
    Transform clockMinuteTf;
    Camera cam;
    float flagTimer;
    int flagFrame;
    const float StationScale = 1.75f;

    // Road traffic pass (~6s event, random 10–30s gaps; SFX; BGM keeps playing).
    const float TrafficPassDuration = 6f;
    Transform trafficRoot;
    SpriteRenderer trafficBodySr;
    Transform trafficWheelL;
    Transform trafficWheelR;
    AudioSource trafficSfx;
    AudioClip carPassClip;
    bool trafficActive;
    float trafficAge;
    float trafficStartX;
    float trafficEndX;
    float trafficY;
    float nextTrafficAt;
    float trafficSpinDir = -1f;
    /// <summary>False until boot splash A+B ends — same gate as garden BGM / menu UI.</summary>
    bool ambientEventsArmed;

    static readonly Color[] TrafficColors =
    {
        new Color(0.85f, 0.18f, 0.16f), // red
        new Color(0.20f, 0.42f, 0.82f), // blue
        new Color(0.95f, 0.78f, 0.18f), // yellow
        new Color(0.22f, 0.62f, 0.32f), // green
        new Color(0.92f, 0.92f, 0.94f), // white
        new Color(0.95f, 0.48f, 0.12f), // orange
        new Color(0.45f, 0.22f, 0.62f), // purple
        new Color(0.35f, 0.38f, 0.42f), // grey
        new Color(0.12f, 0.72f, 0.68f), // teal
        new Color(0.55f, 0.32f, 0.18f), // brown
    };

    public static MainMenuStationBackdrop Ensure()
    {
        var existing = FindObjectOfType<MainMenuStationBackdrop>();
        if (existing != null) return existing;
        var go = new GameObject("MainMenuStationBackdrop");
        return go.AddComponent<MainMenuStationBackdrop>();
    }

    /// <summary>Allow traffic pass / SFX after splash (garden BGM starts on the same beat).</summary>
    public void ArmAmbientEvents()
    {
        if (ambientEventsArmed) return;
        ambientEventsArmed = true;
        trafficActive = false;
        if (trafficRoot != null)
            trafficRoot.gameObject.SetActive(false);
        if (trafficSfx != null && trafficSfx.isPlaying)
            trafficSfx.Stop();
        nextTrafficAt = Time.unscaledTime + Random.Range(10f, 30f);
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
        cam.orthographicSize = 5.6f;
        cam.backgroundColor = FireStationMenuArt.MenuSkyFill;
        cam.clearFlags = CameraClearFlags.SolidColor;
        // Raised so the taller station tower stays in frame.
        cam.transform.position = new Vector3(0.9f, 2.85f, -10f);

        var follow = cam.GetComponent<CameraFollow2D>();
        if (follow != null) follow.enabled = false;

        // Gaussian blur of the station when menu buttons are up (toggled by MainMenuController).
        MenuBackdropBlur.EnsureOn(cam);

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

        float groundY = 0.55f;

        // Round bush blobs (uniform XY scale only — never stretch flat).
        float[] bushXs = { -7.2f, -5.1f, -3.0f, -0.8f, 1.2f, 3.6f, 5.8f, 8.0f, 10.0f };
        float[] bushScales = { 1.55f, 1.85f, 1.65f, 1.95f, 1.75f, 2.05f, 1.7f, 1.9f, 1.6f };
        for (int i = 0; i < bushXs.Length; i++)
        {
            float sc = bushScales[i];
            var b = MakeSprite("Bush" + i, FireStationMenuArt.Bush,
                new Vector3(bushXs[i], groundY - 0.02f, 0f),
                new Vector3(sc, sc, 1f), Color.white, -20 - (i & 1));
            var bl = MakeLayer(b.transform, 0.1f + (i % 3) * 0.01f);
            bl.swayAmp = 0.03f + (i % 3) * 0.008f;
            bl.swaySpeed = 0.9f + (i % 4) * 0.08f;
            bl.swayPhase = i * 0.7f;
            list.Add(bl);
        }

        // Station — significantly larger
        var station = MakeSprite("Station", FireStationMenuArt.Station, new Vector3(2.1f, groundY, 0f),
            Vector3.one * StationScale, Color.white, -10);
        stationTf = station.transform;
        list.Add(MakeLayer(stationTf, 0.22f));

        // Mexico flag on station pole tip (2× prior size; same pole position).
        var flagGo = MakeSprite("Flag", FireStationMenuArt.MexicoFlagFrame(0),
            Vector3.zero, Vector3.one, Color.white, -8);
        flagGo.transform.SetParent(stationTf, false);
        flagGo.transform.localPosition = new Vector3((179f - 110f) / 32f, 142f / 32f, 0f);
        flagGo.transform.localScale = Vector3.one * 0.44f;
        flagSr = flagGo.GetComponent<SpriteRenderer>();

        // Live local-time clock hands on the tower face.
        var clockCenter = FireStationMenuArt.StationClockCenterLocal;
        var hourGo = MakeSprite("ClockHour", FireStationMenuArt.ClockHourHand,
            Vector3.zero, Vector3.one, Color.white, -7);
        hourGo.transform.SetParent(stationTf, false);
        hourGo.transform.localPosition = new Vector3(clockCenter.x, clockCenter.y, 0f);
        hourGo.transform.localScale = Vector3.one;
        clockHourTf = hourGo.transform;

        var minuteGo = MakeSprite("ClockMinute", FireStationMenuArt.ClockMinuteHand,
            Vector3.zero, Vector3.one, Color.white, -6);
        minuteGo.transform.SetParent(stationTf, false);
        minuteGo.transform.localPosition = new Vector3(clockCenter.x, clockCenter.y, 0f);
        minuteGo.transform.localScale = Vector3.one;
        clockMinuteTf = minuteGo.transform;

        var hubGo = MakeSprite("ClockHub", FireStationMenuArt.ClockHub,
            Vector3.zero, Vector3.one, Color.white, -5);
        hubGo.transform.SetParent(stationTf, false);
        hubGo.transform.localPosition = new Vector3(clockCenter.x, clockCenter.y, 0f);
        hubGo.transform.localScale = Vector3.one;

        UpdateClockHands();

        // Grass / césped strip behind the curb (above road)
        var grass = MakeSprite("Grass", FireStationMenuArt.GrassStrip, new Vector3(0.9f, groundY, 0f),
            new Vector3(2.2f, 1.35f, 1f), Color.white, -2);
        grassTf = grass.transform;
        list.Add(MakeLayer(grassTf, 0.32f));

        // Pavement / road
        var pave = MakeSprite("Pavement", FireStationMenuArt.Pavement, new Vector3(0.9f, groundY, 0f),
            new Vector3(2.2f, 1.15f, 1f), Color.white, 0);
        pavementTf = pave.transform;
        list.Add(MakeLayer(pavementTf, 0.35f));

        // Grass / césped BELOW the road (fills bottom of Game view)
        var grassUnder = MakeSprite("GrassUnder", FireStationMenuArt.GrassUnderRoad,
            new Vector3(0.9f, groundY - 1.2f, 0f), new Vector3(2.2f, 2.2f, 1f), Color.white, 1);
        grassUnderTf = grassUnder.transform;
        list.Add(MakeLayer(grassUnderTf, 0.38f));

        // Truck scaled with the larger station
        float truckScale = 1.45f;
        var truck = MakeSprite("Truck", FireTruckPixelArt.Side, new Vector3(0.05f, groundY, 0f),
            new Vector3(truckScale, truckScale, 1f), Color.white, 5);
        list.Add(MakeLayer(truck.transform, 0.48f));

        truckLights = new SpriteRenderer[2];
        for (int i = 0; i < 2; i++)
        {
            var lg = MakeSprite("TruckLight" + i, FireStationMenuArt.LightOrb,
                truck.transform.position + new Vector3(1.7f + i * 0.5f, 2.2f, 0f),
                Vector3.one * 0.55f, Color.white, 6);
            lg.transform.SetParent(truck.transform, true);
            truckLights[i] = lg.GetComponent<SpriteRenderer>();
        }

        SetupTraffic(groundY);

        layers = list.ToArray();
        FitFullBleed();
    }

    void SetupTraffic(float groundY)
    {
        trafficY = groundY - 0.52f;
        // Draw in front of parked fire truck (order 5) and station (-10).
        trafficRoot = MakeSprite("TrafficCar", FireStationMenuArt.TrafficCarBody,
            new Vector3(-20f, trafficY, 0f), Vector3.one * 3.45f, Color.white, 12).transform;
        trafficBodySr = trafficRoot.GetComponent<SpriteRenderer>();
        trafficRoot.gameObject.SetActive(false);

        var wL = MakeSprite("WheelL", FireStationMenuArt.TrafficWheel,
            Vector3.zero, Vector3.one, Color.white, 13);
        wL.transform.SetParent(trafficRoot, false);
        wL.transform.localPosition = new Vector3(-12f / 32f, 4f / 32f, 0f);
        trafficWheelL = wL.transform;

        var wR = MakeSprite("WheelR", FireStationMenuArt.TrafficWheel,
            Vector3.zero, Vector3.one, Color.white, 13);
        wR.transform.SetParent(trafficRoot, false);
        wR.transform.localPosition = new Vector3(12f / 32f, 4f / 32f, 0f);
        trafficWheelR = wR.transform;

        trafficSfx = gameObject.AddComponent<AudioSource>();
        trafficSfx.playOnAwake = false;
        trafficSfx.loop = false;
        trafficSfx.spatialBlend = 0f;
        trafficSfx.volume = 0.7f;
        carPassClip = Resources.Load<AudioClip>("Audio/car-passing");
        if (carPassClip == null)
            Debug.LogWarning("[Redline] Car pass SFX missing at Resources/Audio/car-passing");

        // Do not schedule passes until ArmAmbientEvents (post-splash).
        nextTrafficAt = float.PositiveInfinity;
        trafficActive = false;
    }

    void StartTrafficPass()
    {
        if (!ambientEventsArmed || BootSplashSequence.IsActive) return;
        if (trafficRoot == null || cam == null) return;

        float halfW = cam.orthographicSize * Mathf.Max(0.5f, cam.aspect);
        float margin = 3.5f;
        bool goRight = Random.value > 0.5f;
        float left = cam.transform.position.x - halfW - margin;
        float right = cam.transform.position.x + halfW + margin;
        trafficStartX = goRight ? left : right;
        trafficEndX = goRight ? right : left;
        trafficSpinDir = goRight ? -1f : 1f;

        trafficBodySr.color = TrafficColors[Random.Range(0, TrafficColors.Length)];
        float sx = Mathf.Abs(trafficRoot.localScale.x);
        trafficRoot.localScale = new Vector3(goRight ? sx : -sx, Mathf.Abs(trafficRoot.localScale.y), 1f);

        trafficRoot.position = new Vector3(trafficStartX, trafficY, 0f);
        trafficRoot.gameObject.SetActive(true);
        trafficAge = 0f;
        trafficActive = true;

        if (trafficSfx != null && carPassClip != null)
        {
            trafficSfx.clip = carPassClip;
            trafficSfx.Play(); // one-shot pass; garden BGM keeps looping
        }
    }

    void UpdateTraffic()
    {
        if (!ambientEventsArmed || BootSplashSequence.IsActive)
        {
            if (trafficActive)
            {
                trafficActive = false;
                if (trafficRoot != null)
                    trafficRoot.gameObject.SetActive(false);
                if (trafficSfx != null && trafficSfx.isPlaying)
                    trafficSfx.Stop();
            }
            return;
        }

        float now = Time.unscaledTime;
        if (!trafficActive)
        {
            if (now >= nextTrafficAt)
                StartTrafficPass();
            return;
        }

        float dt = Time.unscaledDeltaTime;
        trafficAge += dt;
        float u = Mathf.Clamp01(trafficAge / TrafficPassDuration);
        float x = Mathf.Lerp(trafficStartX, trafficEndX, u);
        trafficRoot.position = new Vector3(x, trafficY, 0f);

        // Spinning wheels (degrees/sec scaled to travel).
        float spin = trafficSpinDir * 420f * dt;
        if (trafficWheelL != null)
            trafficWheelL.Rotate(0f, 0f, spin);
        if (trafficWheelR != null)
            trafficWheelR.Rotate(0f, 0f, spin);

        if (u >= 1f)
        {
            trafficActive = false;
            trafficRoot.gameObject.SetActive(false);
            if (trafficSfx != null && trafficSfx.isPlaying)
                trafficSfx.Stop();
            nextTrafficAt = now + Random.Range(10f, 30f);
        }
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

        if (grassUnderTf != null && FireStationMenuArt.GrassUnderRoad != null && pavementTf != null)
        {
            float spriteW = FireStationMenuArt.GrassUnderRoad.bounds.size.x;
            float sx = need / Mathf.Max(0.01f, spriteW);
            // Hang from pavement bottom down past the camera floor.
            float roadBottom = pavementTf.position.y - pavementTf.GetComponent<SpriteRenderer>().bounds.size.y;
            float camBottom = cam.transform.position.y - halfH;
            float wantH = (roadBottom - camBottom) + 0.6f;
            float spriteH = FireStationMenuArt.GrassUnderRoad.bounds.size.y;
            float sy = wantH / Mathf.Max(0.01f, spriteH);
            grassUnderTf.position = new Vector3(cam.transform.position.x, roadBottom, 0f);
            grassUnderTf.localScale = new Vector3(sx, sy, 1f);
            for (int i = 0; i < layers.Length; i++)
            {
                if (layers[i].t == grassUnderTf)
                {
                    var L = layers[i];
                    L.baseX = grassUnderTf.localPosition.x;
                    L.baseY = grassUnderTf.localPosition.y;
                    layers[i] = L;
                }
            }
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
                    // Bushes: gentle bob only (no squash/stretch or heavy tilt — keep round).
                    y = L.baseY + Mathf.Sin(t * L.swaySpeed + L.swayPhase) * L.swayAmp;
                    float rot = Mathf.Sin(t * L.swaySpeed * 0.85f + L.swayPhase) * 0.6f;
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

        UpdateClockHands();
        UpdateTraffic();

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

    void UpdateClockHands()
    {
        if (clockHourTf == null && clockMinuteTf == null) return;
        var now = System.DateTime.Now;
        float seconds = now.Second + now.Millisecond / 1000f;
        float minutes = now.Minute + seconds / 60f;
        float hours = (now.Hour % 12) + minutes / 60f;
        // 12 o'clock = up; clockwise is negative Z in Unity 2D.
        if (clockHourTf != null)
            clockHourTf.localRotation = Quaternion.Euler(0f, 0f, -hours * 30f);
        if (clockMinuteTf != null)
            clockMinuteTf.localRotation = Quaternion.Euler(0f, 0f, -minutes * 6f);
    }
}
