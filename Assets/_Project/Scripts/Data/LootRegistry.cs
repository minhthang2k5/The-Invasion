using System;
using System.Collections.Generic;
using UnityEngine;

namespace Invasion.Data
{
    // MEC-07: ghép id loại quái (EnemyConfig.id) với bảng rơi đồ. Tách riêng để không phải sửa EnemyConfig.
    [CreateAssetMenu(menuName = "Invasion/Loot Registry", fileName = "LootRegistry")]
    public class LootRegistry : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            [Tooltip("Trùng EnemyConfig.id, vd \"fish_red\".")]
            public string enemyId;
            public LootTable table;
        }

        public List<Entry> enemies = new List<Entry>();

        public LootTable Get(string enemyId)
        {
            foreach (var e in enemies)
                if (e != null && e.enemyId == enemyId) return e.table;
            return null;
        }
    }
}
