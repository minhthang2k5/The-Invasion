using UnityEngine;

namespace Invasion.Data
{
    // MEC-02 / GDD 9.1: túi đồ.
    [CreateAssetMenu(menuName = "Invasion/Inventory Config", fileName = "InventoryConfig")]
    public class InventoryConfig : ScriptableObject
    {
        [Tooltip("Số ô túi đồ. GDD: 100.")]
        [Min(1)] public int slotCount = 100;
    }
}
