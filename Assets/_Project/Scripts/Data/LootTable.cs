using System;
using System.Collections.Generic;
using UnityEngine;

namespace Invasion.Data
{
    /// <summary>Một món trong kết quả tung bảng rơi đồ.</summary>
    public struct LootDrop
    {
        public ItemConfig item;
        public int count;
    }

    /// <summary>
    /// MEC-07 / GDD 4.11: bảng rơi đồ của một loại quái hoặc rương.
    /// guaranteed luôn rơi (phần thưởng bắt buộc không phụ thuộc may rủi); random tung độc lập từng dòng theo chance.
    /// </summary>
    [CreateAssetMenu(menuName = "Invasion/Loot Table", fileName = "Loot")]
    public class LootTable : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public ItemConfig item;
            [Min(1)] public int min = 1;
            [Min(1)] public int max = 1;
            [Tooltip("Xác suất rơi (chỉ dùng cho danh sách random).")]
            [Range(0f, 1f)] public float chance = 1f;
        }

        [Tooltip("Luôn rơi, số lượng ngẫu nhiên trong [min, max].")]
        public List<Entry> guaranteed = new List<Entry>();
        [Tooltip("Mỗi dòng tung riêng theo chance.")]
        public List<Entry> random = new List<Entry>();
        [Tooltip("Tối đa bao nhiêu món từ danh sách random trong một lần. 0 = không giới hạn.")]
        [Min(0)] public int maxRandomDrops;

        [Header("Kinh nghiệm (MEC-07)")]
        [Tooltip("XP nhận khi hạ quái / mở rương này. Quái hồi lại không cho XP lần 2.")]
        [Min(0)] public int xp;

        /// <summary>Tung bảng, thêm kết quả vào result. Dùng rng riêng để rương có thể tung lại ra đúng kết quả cũ.</summary>
        public void Roll(System.Random rng, List<LootDrop> result)
        {
            foreach (var e in guaranteed)
                Add(e, rng, result);

            int randomDrops = 0;
            foreach (var e in random)
            {
                if (maxRandomDrops > 0 && randomDrops >= maxRandomDrops) break;
                if (e == null || e.item == null || rng.NextDouble() >= e.chance) continue;
                Add(e, rng, result);
                randomDrops++;
            }
        }

        private static void Add(Entry e, System.Random rng, List<LootDrop> result)
        {
            if (e == null || e.item == null) return;
            int lo = Mathf.Max(1, e.min);
            int hi = Mathf.Max(lo, e.max);
            result.Add(new LootDrop { item = e.item, count = rng.Next(lo, hi + 1) });
        }

        /// <summary>Seed ổn định theo chuỗi (FNV-1a) – string.GetHashCode có thể khác giữa các lần chạy.</summary>
        public static int StableSeed(string text)
        {
            unchecked
            {
                uint hash = 2166136261;
                foreach (char c in text ?? "")
                {
                    hash ^= c;
                    hash *= 16777619;
                }
                return (int)hash;
            }
        }
    }
}
