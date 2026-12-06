using UnityEngine;

/// <summary>
/// When the cafeteria FireSource is out: hide live flame sprites and swap body to intact diner art
/// so baked interior window fire disappears.
/// </summary>
public class VirgilioDinerExtinguishVisual : MonoBehaviour
{
    [SerializeField] FireSource fire;
    [SerializeField] SpriteRenderer body;
    [SerializeField] Sprite intactSprite;
    [SerializeField] GameObject[] flameRoots;

    bool applied;

    public void Bind(FireSource source, SpriteRenderer dinerBody, Sprite intact, params GameObject[] flames)
    {
        fire = source;
        body = dinerBody;
        intactSprite = intact;
        flameRoots = flames;
    }

    void LateUpdate()
    {
        if (applied || fire == null || !fire.IsExtinguished) return;
        applied = true;

        if (flameRoots != null)
        {
            for (int i = 0; i < flameRoots.Length; i++)
            {
                if (flameRoots[i] != null)
                    flameRoots[i].SetActive(false);
            }
        }

        if (body != null && intactSprite != null)
            body.sprite = intactSprite;

        enabled = false;
    }
}
