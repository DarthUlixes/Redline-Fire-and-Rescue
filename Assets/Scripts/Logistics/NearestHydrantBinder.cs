using UnityEngine;

/// <summary>
/// Rebinds combat to the nearest <see cref="HydrantInteractable"/> each frame
/// (secret city has start + mid hydrants).
/// </summary>
public class NearestHydrantBinder : MonoBehaviour
{
    [SerializeField] FirefighterCombatController combat;
    [SerializeField] TruckWaterSystem water;

    public void Bind(FirefighterCombatController c, TruckWaterSystem w)
    {
        combat = c;
        water = w;
    }

    void LateUpdate()
    {
        if (combat == null || water == null) return;
        var all = FindObjectsOfType<HydrantInteractable>();
        if (all == null || all.Length == 0) return;

        HydrantInteractable best = null;
        float bestD = float.MaxValue;
        Vector3 p = transform.position;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null) continue;
            float d = (all[i].transform.position - p).sqrMagnitude;
            if (d < bestD)
            {
                bestD = d;
                best = all[i];
            }
        }
        if (best != null)
            combat.Bind(water, best);
    }
}
