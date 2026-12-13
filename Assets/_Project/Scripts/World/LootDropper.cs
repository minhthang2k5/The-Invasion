using System.Collections.Generic;
using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    /// <summary>
    /// MEC-07: quái chết (GameEvents.EnemyKilledAt) → tra LootRegistry → vật phẩm bay ra quanh xác, nhặt bằng E (ItemPickup),
    /// và cộng LootTable.xp cho người chơi – chỉ lần đầu với mỗi chỗ spawn (quái hồi lại không cho XP lần 2).
    /// Đồ quái rơi không lưu qua lần tải game. Một LootDropper cho mỗi scene gameplay.
    /// </summary>
    public class LootDropper : MonoBehaviour
    {
        [SerializeField] private LootRegistry registry;
        [SerializeField] private ItemPickup pickupPrefab;
        [Tooltip("Vật phẩm tản ra quanh chỗ quái chết trong bán kính này.")]
        [SerializeField] private float scatterRadius = 0.9f;
        [Tooltip("Layer chặn vật phẩm (tường): chỗ rơi nằm trong tường thì dời về vị trí quái chết.")]
        [SerializeField] private LayerMask solidLayers = ~0;

        private readonly System.Random rng = new System.Random();
        private readonly List<LootDrop> drops = new List<LootDrop>();
        private PlayerProgression progression;

        private void OnEnable() => GameEvents.EnemyKilledAt += OnEnemyKilled;
        private void OnDisable() => GameEvents.EnemyKilledAt -= OnEnemyKilled;

        private void OnEnemyKilled(string enemyId, string spawnKey, Vector2 position)
        {
            var table = registry != null ? registry.Get(enemyId) : null;
            if (table == null || pickupPrefab == null)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.LogWarning($"[LootDropper] {enemyId} chết nhưng không rơi đồ: " +
                                 (registry == null ? "chưa gán LootRegistry" : pickupPrefab == null ? "chưa gán pickupPrefab" : "LootRegistry chưa có dòng cho id này"));
#endif
                return;
            }

            if (table.xp > 0)
            {
                if (progression == null) progression = FindAnyObjectByType<PlayerProgression>();
                // Không có khóa spawn (quái do script sinh ra) thì không chống farm được → không cho XP.
                if (progression != null && !string.IsNullOrEmpty(spawnKey)) progression.AddXp(table.xp, position, spawnKey);
            }

            drops.Clear();
            table.Roll(rng, drops);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"[LootDropper] {enemyId} chết tại {position} → {drops.Count} món ({table.name})");
#endif
            for (int i = 0; i < drops.Count; i++)
            {
                // Rải đều quanh vòng tròn, bắt đầu từ phía trên.
                float angle = Mathf.PI * 0.5f + i * Mathf.PI * 2f / Mathf.Max(1, drops.Count);
                Vector2 rest = position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (drops.Count > 1 ? scatterRadius : 0f);
                if (IsInsideWall(rest)) rest = position;
                ItemPickup.Spawn(pickupPrefab, drops[i].item, drops[i].count, rest, null, (Vector3)position);
            }
        }

        private bool IsInsideWall(Vector2 point)
        {
            foreach (var hit in Physics2D.OverlapPointAll(point, solidLayers))
            {
                if (hit.isTrigger) continue;
                var body = hit.attachedRigidbody;
                if (body == null || body.bodyType == RigidbodyType2D.Static) return true; // tường/tilemap, không phải Player/quái
            }
            return false;
        }
    }
}
