using UnityEngine;

/// <summary>
/// Equipment system: hose + extinguishers A/B/C.
/// Owns hotkeys, active tool selection, and remaining charges.
/// </summary>
public class EquipmentSystem : MonoBehaviour
{
    [System.Serializable]
    public class ToolState
    {
        public ToolKind kind;
        public string displayName;
        public float maxCharge = 100f;
        public float charge = 100f;
        public bool infiniteWhileSupplied; // hose draws from truck tank instead
    }

    [SerializeField] ToolState[] tools =
    {
        new ToolState { kind = ToolKind.Hose, displayName = "Hose", maxCharge = 100f, charge = 100f, infiniteWhileSupplied = true },
        new ToolState { kind = ToolKind.ExtA, displayName = "Ext A", maxCharge = 200f, charge = 100f },
        new ToolState { kind = ToolKind.ExtB, displayName = "Ext B", maxCharge = 40f, charge = 40f },
        new ToolState { kind = ToolKind.ExtC, displayName = "Ext C", maxCharge = 40f, charge = 40f },
    };

    [SerializeField] int activeIndex;

    // Demo override
    bool useDemoInput;
    int? demoSelectIndex;
    bool demoUseHeld;

    /// <summary>When true, hold Space to use the tool (Level 1). Greybox keeps LMB/F.</summary>
    bool useSpaceToFire;

    public ToolKind ActiveTool => tools[Mathf.Clamp(activeIndex, 0, tools.Length - 1)].kind;
    public int ActiveIndex => activeIndex;
    public ToolState[] Tools => tools;
    public bool IsUsing { get; private set; }
    public string ActiveDisplayName => tools[Mathf.Clamp(activeIndex, 0, tools.Length - 1)].displayName;

    /// <summary>When false, tool use (spray) is ignored — used by tutorial step gating.</summary>
    public bool AllowUse { get; set; } = true;

    /// <summary>When false, number hotkeys are ignored (tutorial can still call Select).</summary>
    public bool AllowHotkeys { get; set; } = true;

    /// <summary>
    /// Bitmask of tool indices selectable via hotkeys. -1 = all.
    /// Bit 0 = key 1, bit 1 = key 2, etc.
    /// </summary>
    public int AllowedSelectMask { get; set; } = -1;

    /// <summary>Level 1: Space fires the active tool instead of left mouse / Fire1 / F.</summary>
    public void SetUseSpaceToFire(bool enabled) => useSpaceToFire = enabled;

    /// <summary>Spanish tool labels for Level 1 HUD (does not change ToolKind ids).</summary>
    public void ApplySpanishDisplayNames()
    {
        for (int i = 0; i < tools.Length; i++)
        {
            switch (tools[i].kind)
            {
                case ToolKind.Hose: tools[i].displayName = "Manguera"; break;
                case ToolKind.ExtA: tools[i].displayName = "Extintor"; break;
                case ToolKind.ExtB: tools[i].displayName = "Hacha"; break;
                case ToolKind.ExtC: tools[i].displayName = "Clase B"; break;
            }
        }
    }

    bool CanHotkeySelect(int index)
    {
        if (!AllowHotkeys) return false;
        if (AllowedSelectMask < 0) return true;
        return (AllowedSelectMask & (1 << index)) != 0;
    }

    public float GetCharge(ToolKind kind)
    {
        for (int i = 0; i < tools.Length; i++)
            if (tools[i].kind == kind)
                return tools[i].charge;
        return 0f;
    }

    public float GetMaxCharge(ToolKind kind)
    {
        for (int i = 0; i < tools.Length; i++)
            if (tools[i].kind == kind)
                return tools[i].maxCharge;
        return 0f;
    }

    public void Select(int index)
    {
        if (index < 0 || index >= tools.Length) return;
        activeIndex = index;
    }

    public void Select(ToolKind kind)
    {
        for (int i = 0; i < tools.Length; i++)
        {
            if (tools[i].kind == kind)
            {
                activeIndex = i;
                return;
            }
        }
    }

    public void SetDemoInput(int? selectIndex, bool useHeld)
    {
        useDemoInput = true;
        demoSelectIndex = selectIndex;
        demoUseHeld = useHeld;
    }

    public void ClearDemoInput()
    {
        useDemoInput = false;
        demoSelectIndex = null;
        demoUseHeld = false;
    }

    void Update()
    {
        if (useDemoInput)
        {
            if (demoSelectIndex.HasValue)
                Select(demoSelectIndex.Value);
            IsUsing = AllowUse && demoUseHeld;
            return;
        }

        if ((Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1) || RedlineGamepad.Tool1Down())
            && CanHotkeySelect(0)) Select(0);
        if ((Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2) || RedlineGamepad.Tool2Down())
            && CanHotkeySelect(1)) Select(1);
        if ((Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) && CanHotkeySelect(2)) Select(2);
        // Hide/lock [4] until Class B (ExtC) has charge from the room pickup.
        if ((Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) && CanHotkeySelect(3)
            && GetCharge(ToolKind.ExtC) > 0.01f)
            Select(3);

        // Shoulders cycle tools (reaches axe / slot 3+ without eating Cross/A).
        if (AllowHotkeys && RedlineGamepad.ToolPrevDown())
            CycleTool(-1);
        if (AllowHotkeys && RedlineGamepad.ToolNextDown())
            CycleTool(+1);

        if (useSpaceToFire)
            IsUsing = AllowUse && (Input.GetKey(KeyCode.Space) || RedlineGamepad.ToolUseHeld());
        else
            IsUsing = AllowUse && (Input.GetButton("Fire1") || Input.GetMouseButton(0) || Input.GetKey(KeyCode.F)
                                   || RedlineGamepad.ToolUseHeld());
    }

    void CycleTool(int delta)
    {
        if (tools == null || tools.Length == 0) return;
        int start = activeIndex;
        for (int n = 0; n < tools.Length; n++)
        {
            int i = (start + delta * (n + 1) + tools.Length * 8) % tools.Length;
            if (!CanHotkeySelect(i)) continue;
            if (i == 3 && GetCharge(ToolKind.ExtC) <= 0.01f) continue;
            Select(i);
            return;
        }
    }

    /// <summary>
    /// Try to spend charge for extinguishers. Hose returns true without spending (truck handles water).
    /// </summary>
    public bool TryConsume(float amount)
    {
        var tool = tools[activeIndex];
        if (tool.infiniteWhileSupplied)
            return true;

        if (tool.charge <= 0f)
            return false;

        tool.charge = Mathf.Max(0f, tool.charge - amount);
        return true;
    }

    public bool HasCharge()
    {
        var tool = tools[activeIndex];
        if (tool.infiniteWhileSupplied)
            return true;
        return tool.charge > 0.01f;
    }

    public void RefillAll(float amount = 999f)
    {
        for (int i = 0; i < tools.Length; i++)
        {
            if (tools[i].infiniteWhileSupplied) continue;
            tools[i].charge = Mathf.Min(tools[i].maxCharge, tools[i].charge + amount);
        }
    }
}
