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
    [SerializeField] float hoseBaseWaterPerSec = 28f;
    [SerializeField] float extinguisherConsumePerSec = 12f;
    [SerializeField] Transform sprayVisual;

    SpriteRenderer sprayRenderer;
    string lastFeedback = "";
    float feedbackTimer;
    bool demoInteract;
    bool useDemoInteract;

    public EquipmentSystem Equipment => equipment;
    public NozzleSystem Nozzle => nozzle;
    public OxygenSystem Oxygen => oxygen;
    public HeatSystem Heat => heat;
    public TruckWaterSystem Truck => truck;
    public string LastFeedback => lastFeedback;
    public bool IsSpraying { get; private set; }
    public AgentResult LastAgentResult { get; private set; }

    public void Bind(TruckWaterSystem water, HydrantInteractable hydrantRef)
    {
        truck = water;
        hydrant = hydrantRef;
    }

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

    void Awake()
    {
        if (movement == null) movement = GetComponent<FirefighterController>();
        if (equipment == null) equipment = GetComponent<EquipmentSystem>();
        if (nozzle == null) nozzle = GetComponent<NozzleSystem>();
        if (oxygen == null) oxygen = GetComponent<OxygenSystem>();
        if (heat == null) heat = GetComponent<HeatSystem>();

        oxygen.OnOxygenEmpty += () => ShowFeedback("O2 EMPTY — RETREAT", 2.5f);
        oxygen.OnLowOxygen += () => ShowFeedback("LOW O2 WARNING", 1.5f);
        heat.OnHeatMax += () => ShowFeedback("HEAT MAX — STUNNED", 2f);

        EnsureSprayVisual();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        Vector2 pos = transform.position;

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

        // Scan fires for heat / smoke
        float heatGain = 0f;
        bool inSmoke = false;
        var fires = FindObjectsOfType<FireSource>();
        for (int i = 0; i < fires.Length; i++)
        {
            heatGain += fires[i].HeatAt(pos);
            if (fires[i].IsInsideSmoke(pos))
                inSmoke = true;
        }

        bool wantUse = equipment.IsUsing && !supplying && !heat.IsStunned && !oxygen.Failed;
        IsSpraying = false;

        float fogCool = 0f;
        if (wantUse && equipment.ActiveTool == ToolKind.Hose && nozzle.IsFog)
        {
            // Fog cooling only when aiming near fire
            for (int i = 0; i < fires.Length; i++)
            {
                if (Vector2.Distance(pos, fires[i].transform.position) <= nozzle.Range + 0.5f && !fires[i].IsExtinguished)
                {
                    fogCool = nozzle.CoolingPerSecond;
                    break;
                }
            }
        }

        heat.Tick(dt, heatGain, fogCool);
        if (!heat.IsStunned)
            heat.ClearFailAfterStun();

        oxygen.Tick(dt, inSmoke || heatGain > 1f, wantUse);

        if (movement != null)
            movement.MovementLocked = heat.IsStunned || oxygen.Failed;

        if (wantUse)
            TrySpray(fires, dt);

        UpdateSprayVisual(wantUse && IsSpraying);

        if (feedbackTimer > 0f)
            feedbackTimer -= dt;
    }

    void TrySpray(FireSource[] fires, float dt)
    {
        var tool = equipment.ActiveTool;
        float facing = movement != null ? movement.Facing : 1f;
        Vector2 origin = (Vector2)transform.position + new Vector2(facing * 0.45f, 0.35f);

        if (tool == ToolKind.Hose)
        {
            if (truck == null || truck.IsEmpty)
            {
                ShowFeedback("TANK EMPTY", 0.8f);
                return;
            }

            float waterUse = hoseBaseWaterPerSec * nozzle.WaterUseMultiplier;
            if (!truck.TryConsume(waterUse, dt))
            {
                ShowFeedback("TANK EMPTY", 0.8f);
                return;
            }

            IsSpraying = true;
            float strength = nozzle.StrengthPerSecond * dt;
            ApplyToNearest(fires, tool, nozzle.Mode, strength, origin);
        }
        else
        {
            if (!equipment.HasCharge())
            {
                ShowFeedback("EXT EMPTY", 0.8f);
                return;
            }

            if (!equipment.TryConsume(extinguisherConsumePerSec * dt))
                return;

            IsSpraying = true;
            float strength = 28f * dt;
            ApplyToNearest(fires, tool, NozzleMode.Straight, strength, origin);
        }
    }

    void ApplyToNearest(FireSource[] fires, ToolKind tool, NozzleMode mode, float strength, Vector2 origin)
    {
        FireSource best = null;
        float bestDist = float.MaxValue;
        float range = tool == ToolKind.Hose ? nozzle.Range : 2.4f;

        for (int i = 0; i < fires.Length; i++)
        {
            float d = Vector2.Distance(origin, fires[i].transform.position);
            if (d < bestDist && d <= range + 0.35f)
            {
                bestDist = d;
                best = fires[i];
            }
        }

        if (best == null)
        {
            LastAgentResult = AgentResult.OutOfRange;
            return;
        }

        // strength is already damage for this frame (rate * dt).
        var result = best.ApplyAgent(tool, mode, strength, origin);
        LastAgentResult = result;

        switch (result)
        {
            case AgentResult.Worsened:
                ShowFeedback("WATER SPREADS CLASS B!", 1.2f);
                break;
            case AgentResult.ShockHazard:
                ShowFeedback("SHOCK HAZARD — WRONG AGENT", 1.4f);
                break;
            case AgentResult.WrongAgent:
                ShowFeedback("WRONG AGENT", 1f);
                break;
            case AgentResult.Extinguished:
                ShowFeedback("FIRE OUT", 1.2f);
                break;
        }
    }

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
            return;
        }

        var go = new GameObject("SprayVisual");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0.6f, 0.35f, 0f);
        sprayVisual = go.transform;
        sprayRenderer = go.AddComponent<SpriteRenderer>();
        sprayRenderer.sprite = GreyboxSpriteUtil.White;
        sprayRenderer.color = new Color(0.55f, 0.8f, 1f, 0.65f);
        sprayRenderer.sortingOrder = 12;
        go.SetActive(false);
    }

    void UpdateSprayVisual(bool on)
    {
        if (sprayVisual == null) return;
        sprayVisual.gameObject.SetActive(on);
        if (!on) return;

        float facing = movement != null ? movement.Facing : 1f;
        float len = equipment.ActiveTool == ToolKind.Hose ? nozzle.Range * 0.55f : 1.2f;
        float thick = equipment.ActiveTool == ToolKind.Hose && nozzle.IsFog ? 1.1f : 0.25f;
        sprayVisual.localPosition = new Vector3(facing * (0.4f + len * 0.5f), 0.35f, 0f);
        sprayVisual.localScale = new Vector3(len, thick, 1f);
        if (sprayRenderer != null)
        {
            if (equipment.ActiveTool == ToolKind.Hose)
                sprayRenderer.color = nozzle.IsFog
                    ? new Color(0.75f, 0.88f, 1f, 0.45f)
                    : new Color(0.45f, 0.75f, 1f, 0.75f);
            else if (equipment.ActiveTool == ToolKind.ExtA)
                sprayRenderer.color = new Color(0.9f, 0.9f, 0.95f, 0.7f);
            else if (equipment.ActiveTool == ToolKind.ExtB)
                sprayRenderer.color = new Color(0.95f, 0.85f, 0.35f, 0.7f);
            else
                sprayRenderer.color = new Color(0.85f, 0.95f, 1f, 0.55f);
        }
    }
}
