using UnityEngine;

/// <summary>
/// Thin coordinator: wires Equipment, Nozzle, Oxygen, Heat, and water logistics.
/// Does not own tool/heat/O2 state — those live in their modules.
/// </summary>
[RequireComponent(typeof(EquipmentSystem))]
[RequireComponent(typeof(NozzleSystem))]
[RequireComponent(typeof(OxygenSystem))]
[RequireComponent(typeof(HeatSystem))]
public class FirefighterCombatController : MonoBehaviour
{
    [SerializeField] FirefighterController movement;
    [SerializeField] EquipmentSystem equipment;
    [SerializeField] NozzleSystem nozzle;
    [SerializeField] OxygenSystem oxygen;
    [SerializeField] HeatSystem heat;
    [SerializeField] TruckWaterSystem truck;
    [SerializeField] HydrantInteractable hydrant;
    [SerializeField] FireGateDoor fireGate;
    [SerializeField] float hoseBaseWaterPerSec = 28f;
    [SerializeField] float extinguisherConsumePerSec = 12f;
    /// <summary>Ext A / Class B damage + visual reach (was 2.4 / 1.9).</summary>
    const float ExtReach = 4.4f;
    const float ExtPlumeLen = 3.6f;
    [SerializeField] Transform sprayVisual;
    [SerializeField] Transform heldToolVisual;

    SpriteRenderer sprayRenderer;
    SpriteRenderer heldToolRenderer;
    BoxCollider2D sprayHitbox;
    string lastFeedback = "";
    float feedbackTimer;
    bool demoInteract;
    bool useDemoInteract;
    bool spanishFeedback;
    bool hoseAimEnabled = true;
    float aimPitch; // -1 (down) … +1 (up); W/S or Vertical
    ToolKind lastHeldTool = (ToolKind)(-1);
    float axeSwingTimer;
    float axeSwingCooldown;
    const float AxeSwingDuration = 0.28f;
    const float AxeSwingCooldown = 0.38f;
    const float AxeReach = 1.55f;

    public EquipmentSystem Equipment => equipment;
    public NozzleSystem Nozzle => nozzle;
    public OxygenSystem Oxygen => oxygen;
    public HeatSystem Heat => heat;
    public TruckWaterSystem Truck => truck;
    public string LastFeedback => lastFeedback;
    public float AimPitch => aimPitch;
    public bool IsSpraying { get; private set; }
    /// <summary>True while the Level 2 axe (ExtB / [3]) swing pose is active.</summary>
    public bool IsSwingingAxe => axeSwingTimer > 0f;
    public bool IsAxeEquipped => equipment != null && equipment.ActiveTool == ToolKind.ExtB;

    /// <summary>Director freeze: plant feet during Dante/boss dialogue (Enter still advances).</summary>
    public bool DialogueFrozen { get; set; }
    public AgentResult LastAgentResult { get; private set; }

    /// <summary>Enable W/S · ↑/↓ hose aim (Level 1 on; greybox can leave default).</summary>
    public void SetHoseAimEnabled(bool enabled) => hoseAimEnabled = enabled;

    public void Bind(TruckWaterSystem water, HydrantInteractable hydrantRef, FireGateDoor gate = null)
    {
        truck = water;
        hydrant = hydrantRef;
        if (gate != null) fireGate = gate;
    }

    public void BindFireGate(FireGateDoor gate) => fireGate = gate;

    public void SetDemoInteract(bool hold)
    {
        useDemoInteract = true;
        demoInteract = hold;
    }

    public void ClearDemoInteract()
    {
        useDemoInteract = false;
        demoInteract = false;
    }

    /// <summary>Level 1: player-facing combat feedback in Spanish.</summary>
    public void SetSpanishFeedback(bool enabled) => spanishFeedback = enabled;

    void Awake()
    {
        if (movement == null) movement = GetComponent<FirefighterController>();
        if (equipment == null) equipment = GetComponent<EquipmentSystem>();
        if (nozzle == null) nozzle = GetComponent<NozzleSystem>();
        if (oxygen == null) oxygen = GetComponent<OxygenSystem>();
        if (heat == null) heat = GetComponent<HeatSystem>();

        oxygen.OnOxygenEmpty += () => ShowFeedback(Fb("O2 EMPTY — RETREAT", "O2 VACÍO — DERROTA"), 2.5f);
        oxygen.OnLowOxygen += () => ShowFeedback(Fb("LOW O2 WARNING", "O2 BAJO"), 1.5f);
        heat.OnHeatMax += () => ShowFeedback(
            heat.IsCelsiusMode
                ? Fb("HEAT FATAL", $"PELIGRO ({heat.PeligroThreshold:0}°C+) — DERROTA")
                : Fb("HEAT MAX — STUNNED", "CALOR MÁX — ATURDIDO"),
            2.5f);

        EnsureSprayVisual();
        EnsureHeldToolVisual();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        Vector2 pos = transform.position;
        UpdateHoseAim(dt);
        UpdateHeldToolVisual();

        // Hydrant supply
        bool interact = useDemoInteract
            ? demoInteract
            : Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.F);

        // E is also nozzle fog — use Hold LeftShift/R for hydrant when not demo, OR allow E when in range
        if (!useDemoInteract)
            interact = Input.GetKey(KeyCode.R) || (Input.GetKey(KeyCode.E) && hydrant != null && hydrant.PlayerInRange);

        bool supplying = false;
        if (hydrant != null && truck != null)
        {
            supplying = hydrant.TryInteract(interact && hydrant.PlayerInRange);
            truck.TickSupply(dt);
            if (!supplying && !hydrant.PlayerInRange)
                truck.EndSupply();
        }

        // Scan fires for heat / smoke / distance ambient °C
        float heatGain = 0f;
        float ambientTarget = heat.IsCelsiusMode ? heat.BaselineCelsius : 0f;
        bool inSmoke = false;
        var fires = FindObjectsOfType<FireSource>();
        for (int i = 0; i < fires.Length; i++)
        {
            heatGain += fires[i].HeatAt(pos);
            if (fires[i].IsInsideSmoke(pos))
                inSmoke = true;
            if (heat.IsCelsiusMode)
                ambientTarget = Mathf.Max(ambientTarget, fires[i].AmbientCelsiusAt(pos, heat.BaselineCelsius));
        }

        bool wantUse = equipment.IsUsing && !supplying && !heat.IsStunned && !oxygen.Failed && !heat.Failed;
        IsSpraying = false;
        if (axeSwingTimer > 0f) axeSwingTimer = Mathf.Max(0f, axeSwingTimer - dt);
        if (axeSwingCooldown > 0f) axeSwingCooldown = Mathf.Max(0f, axeSwingCooldown - dt);

        // Niebla cools ambient °C strongly; chorro only a little.
        float coolCelsius = 0f;
        if (wantUse && equipment.ActiveTool == ToolKind.Hose)
        {
            bool nearFire = false;
            for (int i = 0; i < fires.Length; i++)
            {
                if (!fires[i].IsExtinguished &&
                    Vector2.Distance(pos, fires[i].transform.position) <= nozzle.Range + 0.75f)
                {
                    nearFire = true;
                    break;
                }
            }

            if (nearFire || heat.IsCelsiusMode)
            {
                if (nozzle.IsFog)
                    coolCelsius = Mathf.Max(nozzle.CoolingPerSecond * 3.2f, 70f); // clear °C drop
                else
                    coolCelsius = 12f; // chorro: weak cooling
            }
        }

        if (heat.IsCelsiusMode)
            heat.TickDistanceAmbient(dt, ambientTarget, coolCelsius);
        else
            heat.Tick(dt, heatGain, coolCelsius);

        if (!heat.IsStunned)
            heat.ClearFailAfterStun();

        bool usingAxe = equipment.ActiveTool == ToolKind.ExtB;
        oxygen.Tick(dt, inSmoke || heatGain > 1f || (heat.IsCelsiusMode && heat.CurrentZone >= HeatSystem.Zone.Medio),
            wantUse && !usingAxe);

        bool defeated = oxygen.Failed || heat.Failed;

        // Axe reads Space directly (AllowUse gate) so order vs EquipmentSystem Update does not matter.
        if (!defeated && usingAxe && equipment.AllowUse)
            TryAxeSwing();
        else if (wantUse && !defeated && !usingAxe)
            TrySpray(fires, dt);
        else
            IsSpraying = false;

        // Sync spray sprite + hitbox to the visible stream (overlap uses this next frame / cone same frame).
        UpdateSprayVisual(IsSpraying && !defeated);

        // Boss sparks: hose + extinguisher destroy projectiles; plume never takes spark damage.
        if (IsSpraying && !defeated)
            DestroySparksHitBySpray();

        // Plant feet while spraying, mid-axe-swing, or dialogue-frozen.
        if (movement != null)
            movement.MovementLocked = defeated || heat.IsStunned || IsSpraying || IsSwingingAxe || DialogueFrozen;

        if (feedbackTimer > 0f)
            feedbackTimer -= dt;
    }

    void UpdateHoseAim(float dt)
    {
        // Space alone = forward. Aim up/down ONLY while holding Space + W/S (or ↑/↓).
        // Gate on Space key (not AllowUse) so tutorial Aim step can practice without spraying.
        bool holdingSpray = hoseAimEnabled
            ? (Input.GetKey(KeyCode.Space) || RedlineGamepad.ToolUseHeld())
            : (equipment != null && equipment.IsUsing);
        if (!hoseAimEnabled || !holdingSpray)
        {
            aimPitch = 0f;
            return;
        }

        float v = 0f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v = 1f;
        else if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v = -1f;
        else
        {
            // Gamepad: stick / D-pad up-down only while tool-use held (same gate as Space+W/S).
            float pad = RedlineGamepad.AimVertical();
            if (Mathf.Abs(pad) > 0.01f) v = pad;
        }
        // Do not use raw Vertical alone without Space — avoids changing aim while walking.

        if (Mathf.Abs(v) > 0.01f)
            aimPitch = Mathf.Clamp(aimPitch + v * 2.4f * dt, -0.85f, 0.85f);
        else
            aimPitch = Mathf.MoveTowards(aimPitch, 0f, 2.8f * dt); // release W/S → return forward while still spraying
    }

    public Vector2 GetAimDirection()
    {
        float facing = movement != null ? movement.Facing : 1f;
        Vector2 dir = new Vector2(facing, aimPitch);
        if (dir.sqrMagnitude < 0.0001f)
            return new Vector2(facing, 0f);
        return dir.normalized;
    }

    void TryAxeSwing()
    {
        // Edge-trigger on Space while axe equipped; cooldown prevents spray-like spam.
        if (axeSwingCooldown > 0f || !(Input.GetKeyDown(KeyCode.Space) || RedlineGamepad.ToolUseDown())) return;

        axeSwingTimer = AxeSwingDuration;
        axeSwingCooldown = AxeSwingCooldown;
        LevelMedals.NotifyToolUsed(ToolKind.ExtB);

        float facing = movement != null ? movement.Facing : 1f;
        Vector2 origin = (Vector2)transform.position + new Vector2(facing * 0.55f, 0.85f);
        Vector2 center = origin + new Vector2(facing * AxeReach * 0.45f, 0f);
        Vector2 box = new Vector2(AxeReach, 1.35f);
        var hits = Physics2D.OverlapBoxAll(center, box, 0f);

        DestructibleObstacle best = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] == null) continue;
            var obs = hits[i].GetComponentInParent<DestructibleObstacle>();
            if (obs == null || obs.IsDestroyed) continue;
            float d = Vector2.Distance(origin, obs.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = obs;
            }
        }

        if (best == null)
        {
            GameplaySfx.NotifyAxeMiss();
            return; // No miss/hit floating labels.
        }

        GameplaySfx.NotifyAxeHit();
        bool destroyed = best.TryAxeHit();
        if (destroyed)
            LevelMedals.NotifyDresserDestroyed();
        // Only the first teach dresser announces break; later dressers stay silent.
        if (destroyed && best.AnnounceBreakToast)
            ShowFeedback("se rompió la cómoda", 1.1f);
    }

    void TrySpray(FireSource[] fires, float dt)
    {
        var tool = equipment.ActiveTool;
        // ExtB is the Level 2 axe — melee only (see TryAxeSwing).
        if (tool == ToolKind.ExtB) return;

        float facing = movement != null ? movement.Facing : 1f;
        Vector2 tip = FirefighterPixelArt.NozzleTipLocal(facing, aimPitch, tool == ToolKind.Hose);
        Vector2 origin = (Vector2)transform.position + tip;

        if (tool == ToolKind.Hose)
        {
            if (truck == null || truck.IsEmpty)
            {
                ShowFeedback(Fb("TANK EMPTY", "TANQUE VACÍO"), 0.8f);
                return;
            }

            float waterUse = hoseBaseWaterPerSec * nozzle.WaterUseMultiplier;
            if (!truck.TryConsume(waterUse, dt))
            {
                ShowFeedback(Fb("TANK EMPTY", "TANQUE VACÍO"), 0.8f);
                return;
            }

            IsSpraying = true;
            LevelMedals.NotifyToolUsed(ToolKind.Hose);
            float strength = nozzle.StrengthPerSecond * dt;
            ApplyAlongAim(fires, tool, nozzle.Mode, strength, origin);
        }
        else
        {
            if (!equipment.HasCharge())
            {
                ShowFeedback(Fb("EXT EMPTY", "EXT VACÍO"), 0.8f);
                return;
            }

            if (!equipment.TryConsume(extinguisherConsumePerSec * dt))
                return;

            IsSpraying = true;
            LevelMedals.NotifyToolUsed(tool);
            float strength = 28f * dt;
            ApplyAlongAim(fires, tool, NozzleMode.Straight, strength, origin);
        }
    }

    void ApplyAlongAim(FireSource[] fires, ToolKind tool, NozzleMode mode, float strength, Vector2 origin)
    {
        // Prefer overlap with the spray hitbox (sized to the visible stream), then bounds, then cone.
        FireSource best = FindFireHitBySprayCollider(fires);
        if (best == null && tool == ToolKind.Hose && mode == NozzleMode.Straight)
            best = FindFireHitBySpraySpriteBounds(fires);
        if (best == null)
            best = FindFireHitByCone(fires, tool, mode, origin);

        if (best == null)
        {
            LastAgentResult = AgentResult.OutOfRange;
            if (tool == ToolKind.Hose && Time.frameCount % 45 == 0)
                ShowFeedback(Fb("AIM: Space+W/S", "APUNTA: Espacio + W/S"), 0.7f);
            return;
        }

        // Closed Level 2 door: hose/chorro (and any agent) cannot hit through into the house.
        if (IsBlockedByClosedDoor(origin, best.transform.position))
        {
            LastAgentResult = AgentResult.OutOfRange;
            if (Time.frameCount % 40 == 0)
                ShowFeedback(Fb("DOOR BLOCKS STREAM", "La puerta bloquea el chorro"), 0.85f);
            return;
        }

        float applyReach = tool == ToolKind.Hose
            ? nozzle.Range + (mode == NozzleMode.Straight ? 2.2f : 0.4f)
            : ExtReach;
        var result = best.ApplyAgent(tool, mode, strength, origin, applyReach);
        LastAgentResult = result;
        if (result == AgentResult.OutOfRange && tool == ToolKind.Hose && mode == NozzleMode.Straight &&
            Time.frameCount % 60 == 0)
        {
            float d = Vector2.Distance(origin, best.transform.position);
            Debug.Log($"[Chorro] ApplyAgent OutOfRange dist={d:0.00} reach={applyReach:0.00} nozzle.Range={nozzle.Range:0.00}");
        }

        switch (result)
        {
            case AgentResult.Worsened:
                ShowFeedback(Fb("WATER SPREADS CLASS B!", "¡EL AGUA EMPEORA CLASE B!"), 1.2f);
                break;
            case AgentResult.ShockHazard:
                ShowFeedback(Fb("SHOCK HAZARD — WRONG AGENT", "PELIGRO DE CHOQUE — AGENTE INCORRECTO"), 1.4f);
                break;
            case AgentResult.WrongAgent:
                ShowFeedback(Fb("WRONG AGENT", "AGENTE INCORRECTO"), 1f);
                break;
            case AgentResult.Extinguished:
                if (tool == ToolKind.Hose && mode == NozzleMode.Fog)
                    LevelMedals.NotifyFogExtinguishedFire();
                ShowFeedback(Fb("FIRE OUT", "FUEGO APAGADO"), 1.2f);
                break;
            case AgentResult.Effective:
                if (tool == ToolKind.Hose && mode == NozzleMode.Fog && spanishFeedback && Time.frameCount % 90 == 0)
                    ShowFeedback("Niebla: enfría · sigue hasta apagar", 0.9f);
                break;
        }
    }

    /// <summary>
    /// Snuff boss sparks overlapping the active hose/extinguisher spray hitbox (or stream bounds).
    /// </summary>
    void DestroySparksHitBySpray()
    {
        if (sprayVisual == null || !sprayVisual.gameObject.activeSelf) return;

        // Prefer the live spray trigger; fall back to visible stream bounds.
        if (sprayHitbox != null && sprayHitbox.enabled)
        {
            var filter = new ContactFilter2D { useTriggers = true, useLayerMask = false };
            var results = new Collider2D[24];
            int n = sprayHitbox.OverlapCollider(filter, results);
            for (int i = 0; i < n; i++)
            {
                if (results[i] == null) continue;
                var spark = results[i].GetComponent<SparkProjectile>()
                            ?? results[i].GetComponentInParent<SparkProjectile>();
                if (spark != null && spark.ExtinguishByAgent())
                    LevelMedals.NotifySparkDestroyed();
            }
        }

        if (sprayRenderer == null || sprayRenderer.sprite == null) return;
        Bounds stream = sprayRenderer.bounds;
        var sparks = FindObjectsOfType<SparkProjectile>();
        for (int i = 0; i < sparks.Length; i++)
        {
            if (sparks[i] == null) continue;
            var col = sparks[i].GetComponent<Collider2D>();
            if (col != null && stream.Intersects(col.bounds) && sparks[i].ExtinguishByAgent())
                LevelMedals.NotifySparkDestroyed();
        }
    }

    FireSource FindFireHitBySprayCollider(FireSource[] fires)
    {
        if (sprayHitbox == null || !sprayHitbox.enabled || sprayVisual == null || !sprayVisual.gameObject.activeSelf)
            return null;

        var filter = new ContactFilter2D { useTriggers = true, useLayerMask = false };
        var results = new Collider2D[16];
        int n = sprayHitbox.OverlapCollider(filter, results);
        FireSource best = null;
        float bestDist = float.MaxValue;
        Vector2 origin = sprayHitbox.bounds.center;
        for (int i = 0; i < n; i++)
        {
            if (results[i] == null) continue;
            var fire = results[i].GetComponentInParent<FireSource>();
            if (fire == null || fire.IsExtinguished) continue;
            float d = Vector2.Distance(origin, fire.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = fire;
            }
        }
        return best;
    }

    /// <summary>Chorro: if the visible jet sprite overlaps the fire collider/sprite, count as a hit.</summary>
    FireSource FindFireHitBySpraySpriteBounds(FireSource[] fires)
    {
        if (sprayRenderer == null || sprayVisual == null || !sprayVisual.gameObject.activeSelf)
            return null;
        Bounds sprayBounds = sprayRenderer.bounds;
        // Slight inflate so tip overlap with flame registers.
        sprayBounds.Expand(new Vector3(0.35f, 0.55f, 0f));

        FireSource best = null;
        float bestDist = float.MaxValue;
        Vector2 origin = sprayBounds.center;
        for (int i = 0; i < fires.Length; i++)
        {
            var fire = fires[i];
            if (fire == null || fire.IsExtinguished) continue;
            Bounds fireBounds;
            var col = fire.GetComponent<Collider2D>();
            if (col != null) fireBounds = col.bounds;
            else
            {
                var sr = fire.GetComponentInChildren<SpriteRenderer>();
                fireBounds = sr != null ? sr.bounds : new Bounds(fire.transform.position, Vector3.one * 1.5f);
            }
            if (!sprayBounds.Intersects(fireBounds)) continue;
            float d = Vector2.Distance(origin, fire.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = fire;
            }
        }
        return best;
    }

    FireSource FindFireHitByCone(FireSource[] fires, ToolKind tool, NozzleMode mode, Vector2 origin)
    {
        FireSource best = null;
        float bestScore = float.MaxValue;
        float range = tool == ToolKind.Hose ? nozzle.Range : ExtReach;
        // Fog cone unchanged; Chorro wider + longer slack so visual overlap can damage.
        float coneHalf = tool == ToolKind.Hose
            ? (mode == NozzleMode.Fog ? 32f : 28f)
            : 22f;
        Vector2 aim = tool == ToolKind.Hose
            ? GetAimDirection()
            : new Vector2(movement != null ? movement.Facing : 1f, 0f);

        for (int i = 0; i < fires.Length; i++)
        {
            // Prefer collider center so short dresser-top fires need aim-down (Space+S).
            Vector2 aimPoint;
            var col = fires[i].GetComponent<Collider2D>();
            if (col != null) aimPoint = col.bounds.center;
            else aimPoint = (Vector2)fires[i].transform.position + new Vector2(0f, 1.05f);
            Vector2 toFire = aimPoint - origin;
            float dist = toFire.magnitude;
            float rangeSlack = tool == ToolKind.Hose && mode == NozzleMode.Straight ? 2.2f : 0.4f;
            if (dist > range + rangeSlack) continue;
            float angle = Vector2.Angle(aim, toFire);
            if (angle > coneHalf) continue;
            float score = dist + angle * 0.04f;
            if (score < bestScore)
            {
                bestScore = score;
                best = fires[i];
            }
        }
        return best;
    }

    bool IsBlockedByClosedDoor(Vector2 from, Vector2 to)
    {
        // Any closed Level 2 gate (entry or boss) can block the stream.
        var gates = FindObjectsOfType<FireGateDoor>();
        for (int i = 0; i < gates.Length; i++)
        {
            if (gates[i] != null && gates[i].BlocksLineTo(from, to))
                return true;
        }
        return false;
    }

    string Fb(string english, string spanish) => spanishFeedback ? spanish : english;

    void ShowFeedback(string msg, float seconds)
    {
        lastFeedback = msg;
        feedbackTimer = seconds;
    }

    public bool HasFeedback => feedbackTimer > 0f && !string.IsNullOrEmpty(lastFeedback);

    public int CountExtinguished()
    {
        int n = 0;
        var fires = FindObjectsOfType<FireSource>();
        for (int i = 0; i < fires.Length; i++)
            if (fires[i].IsExtinguished) n++;
        return n;
    }

    public int CountFires() => FindObjectsOfType<FireSource>().Length;

    public float TotalFireRemaining01()
    {
        var fires = FindObjectsOfType<FireSource>();
        if (fires.Length == 0) return 0f;
        float sum = 0f;
        for (int i = 0; i < fires.Length; i++)
            sum += fires[i].NormalizedIntensity;
        return sum / fires.Length;
    }

    void EnsureSprayVisual()
    {
        if (sprayVisual != null)
        {
            sprayRenderer = sprayVisual.GetComponent<SpriteRenderer>();
            sprayHitbox = sprayVisual.GetComponent<BoxCollider2D>();
            return;
        }

        var go = new GameObject("SprayVisual");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0.85f, 0.4f, 0f);
        sprayVisual = go.transform;
        sprayRenderer = go.AddComponent<SpriteRenderer>();
        sprayRenderer.sprite = FirefighterPixelArt.WaterStream;
        sprayRenderer.color = Color.white;
        sprayRenderer.sortingOrder = 15; // above hydrant (13) when near supply
        // Hitbox matches visible spray (not a leftover 1×1); updated each frame in UpdateSprayVisual.
        // Trigger-only query target for fire overlap — sparks ignore non-capsule colliders so
        // the plume cannot apply suit damage when it overlaps fire/sparks.
        sprayHitbox = go.AddComponent<BoxCollider2D>();
        sprayHitbox.isTrigger = true;
        sprayHitbox.size = new Vector2(1f, 0.35f);
        sprayHitbox.offset = new Vector2(0.5f, 0f);
        go.SetActive(false);
    }

    void EnsureHeldToolVisual()
    {
        if (heldToolVisual != null)
        {
            heldToolRenderer = heldToolVisual.GetComponent<SpriteRenderer>();
            return;
        }

        var go = new GameObject("HeldTool");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0.55f, 0.28f, 0f);
        heldToolVisual = go.transform;
        heldToolRenderer = go.AddComponent<SpriteRenderer>();
        heldToolRenderer.sprite = TutorialSpriteFactory.HeldHose;
        heldToolRenderer.color = Color.white;
        heldToolRenderer.sortingOrder = 11;
        // Pixel poses already include hose/extinguisher.
        go.SetActive(false);
    }

    void UpdateHeldToolVisual()
    {
        if (heldToolVisual == null) return;
        heldToolVisual.gameObject.SetActive(false);
    }

    void UpdateSprayVisual(bool on)
    {
        if (sprayVisual == null) return;
        sprayVisual.gameObject.SetActive(on);
        if (!on)
        {
            sprayVisual.localRotation = Quaternion.identity;
            if (sprayHitbox != null) sprayHitbox.enabled = false;
            return;
        }

        if (sprayHitbox != null) sprayHitbox.enabled = true;

        float facing = movement != null ? movement.Facing : 1f;
        var tool = equipment.ActiveTool;

        // Origin at nozzle tip (matches procedural pose + W/S aim).
        Vector2 tip = FirefighterPixelArt.NozzleTipLocal(facing, aimPitch, tool == ToolKind.Hose);
        sprayVisual.localPosition = new Vector3(tip.x, tip.y, 0f);
        float sx = facing >= 0f ? 1f : -1f;
        float angleDeg = tool == ToolKind.Hose ? Mathf.Atan2(aimPitch, 1f) * Mathf.Rad2Deg : 0f;
        sprayVisual.localRotation = Quaternion.Euler(0f, 0f, facing >= 0f ? angleDeg : -angleDeg);

        float len;
        float thick;
        bool fog = tool == ToolKind.Hose && nozzle.IsFog;
        if (tool == ToolKind.Hose)
        {
            if (fog)
            {
                sprayRenderer.sprite = FirefighterPixelArt.WaterFog;
                len = nozzle.Range * 0.55f;
                thick = 1.85f;
            }
            else
            {
                sprayRenderer.sprite = FirefighterPixelArt.WaterStream;
                // Chorro: longer reach (visual+hit); thickness unchanged. Niebla path untouched.
                len = nozzle.Range * 1.0f;
                thick = 0.85f;
            }
        }
        else
        {
            sprayRenderer.sprite = FirefighterPixelArt.ExtPlume;
            len = ExtPlumeLen;
            thick = 1.2f;
        }

        sprayVisual.localScale = new Vector3(sx * len, thick, 1f);
        sprayRenderer.color = Color.white;

        if (sprayHitbox != null)
        {
            float absLen = Mathf.Abs(len);
            if (fog)
            {
                // Niebla: keep previous hitbox (do not expand).
                sprayHitbox.size = new Vector2(absLen * 0.92f, thick * 0.5f);
                sprayHitbox.offset = new Vector2(absLen * 0.46f, 0f);
            }
            else if (tool == ToolKind.Hose)
            {
                // Local size = sprite bounds; localScale already applies len/thick (was double-multiplying len).
                float spriteH = sprayRenderer.sprite != null ? sprayRenderer.sprite.bounds.size.y : 1f;
                float spriteW = sprayRenderer.sprite != null ? sprayRenderer.sprite.bounds.size.x : 1f;
                sprayHitbox.size = new Vector2(spriteW * 0.98f, Mathf.Max(spriteH * 0.96f, 1.35f / Mathf.Max(0.01f, thick)));
                sprayHitbox.offset = new Vector2(spriteW * 0.49f, 0f);
            }
            else
            {
                sprayHitbox.size = new Vector2(absLen * 0.92f, thick * 0.5f);
                sprayHitbox.offset = new Vector2(absLen * 0.46f, 0f);
            }
        }
    }
}
