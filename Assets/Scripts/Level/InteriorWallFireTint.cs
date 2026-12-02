using UnityEngine;

/// <summary>
/// Level 2 house interior walls: reddish-white while any indoor fire is lit; white when all are out.
/// </summary>
public class InteriorWallFireTint : MonoBehaviour
{
    static readonly Color LitTint = new Color(1f, 0.78f, 0.72f, 1f);   // reddish-white
    static readonly Color ClearTint = new Color(1f, 1f, 1f, 1f);       // white

    [SerializeField] SpriteRenderer[] walls;
    [SerializeField] FireSource[] indoorFires;
    [SerializeField] float lerpSpeed = 2.4f;

    Color current = LitTint;

    public void Bind(SpriteRenderer[] wallRenderers, params FireSource[] fires)
    {
        walls = wallRenderers;
        indoorFires = fires;
        current = AnyIndoorLit() ? LitTint : ClearTint;
        Apply(current);
    }

    bool AnyIndoorLit()
    {
        if (indoorFires == null) return false;
        for (int i = 0; i < indoorFires.Length; i++)
        {
            if (indoorFires[i] == null) continue;
            if (!indoorFires[i].IsExtinguished) return true;
        }
        return false;
    }

    void Update()
    {
        if (walls == null || walls.Length == 0) return;
        Color target = AnyIndoorLit() ? LitTint : ClearTint;
        current = Color.Lerp(current, target, 1f - Mathf.Exp(-lerpSpeed * Time.deltaTime));
        Apply(current);
    }

    void Apply(Color c)
    {
        for (int i = 0; i < walls.Length; i++)
        {
            if (walls[i] == null) continue;
            walls[i].color = c;
        }
    }
}
