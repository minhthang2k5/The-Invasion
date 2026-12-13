using System;
using System.Collections.Generic;
using Invasion.Core;
using Invasion.Data;
using UnityEngine;

namespace Invasion.Player
{
    /// <summary>Một ô túi đồ. item == null nghĩa là ô trống.</summary>
    [Serializable]
    public struct InventorySlot
    {
        public ItemConfig item;
        public int count;

        public bool IsEmpty => item == null || count <= 0;
    }

    /// <summary>
    /// MEC-02 / UI-BASE-01: túi đồ 100 ô, gộp chồng theo ItemConfig.maxStack.
    /// Thêm vật phẩm là "tất cả hoặc không": túi không đủ chỗ thì không nhận gì, vật phẩm nằm lại chỗ cũ (GDD 9.6).
    /// Mọi thay đổi ghi ngay vào GameProgress.Data.items; ra đĩa cùng lúc lưu checkpoint.
    /// </summary>
    public class Inventory : MonoBehaviour
    {
        [SerializeField] private InventoryConfig config;
        [SerializeField] private ItemDatabase database;

        private InventorySlot[] slots;

        /// <summary>Gọi khi nội dung túi thay đổi (UI vẽ lại).</summary>
        public event Action Changed;

        public int SlotCount => slots.Length;
        public ItemDatabase Database => database;
        public InventorySlot this[int index] => slots[index];

        public int UsedSlots
        {
            get
            {
                int used = 0;
                foreach (var s in slots) if (!s.IsEmpty) used++;
                return used;
            }
        }

        private void Awake()
        {
            slots = new InventorySlot[config != null ? config.slotCount : 100];
            if (config == null) Debug.LogWarning("[Inventory] Chưa gán InventoryConfig, dùng 100 ô.");
        }

        // Start: GameManager đã đọc bản lưu trong Awake.
        private void Start() => LoadFromProgress();

        /// <summary>Số lượng tối đa của item còn nhét vừa túi.</summary>
        public int SpaceFor(ItemConfig item)
        {
            if (item == null) return 0;
            int space = 0;
            foreach (var s in slots)
            {
                if (s.IsEmpty) space += item.maxStack;
                else if (s.item == item) space += Mathf.Max(0, item.maxStack - s.count);
            }
            return space;
        }

        public bool CanAdd(ItemConfig item, int count) => item != null && count > 0 && SpaceFor(item) >= count;

        /// <summary>Thêm đủ count hoặc không thêm gì. Gộp vào ô cùng loại trước, rồi mới dùng ô trống.</summary>
        public bool TryAdd(ItemConfig item, int count)
        {
            if (!CanAdd(item, count)) return false;
            int left = Place(item, count);
            Debug.Assert(left == 0);
            Commit();
            return true;
        }

        public int Count(string itemId)
        {
            int total = 0;
            foreach (var s in slots)
                if (!s.IsEmpty && s.item.id == itemId) total += s.count;
            return total;
        }

        /// <summary>Bỏ đi count vật phẩm (vd dùng để nâng cấp). Không đủ thì không bỏ gì, trả false.</summary>
        public bool Remove(string itemId, int count)
        {
            if (count <= 0 || Count(itemId) < count) return false;
            for (int i = slots.Length - 1; i >= 0 && count > 0; i--)
            {
                if (slots[i].IsEmpty || slots[i].item.id != itemId) continue;
                int take = Mathf.Min(count, slots[i].count);
                slots[i].count -= take;
                count -= take;
                if (slots[i].count <= 0) slots[i] = default;
            }
            Commit();
            return true;
        }

        private int Place(ItemConfig item, int count)
        {
            for (int i = 0; i < slots.Length && count > 0; i++)
            {
                if (slots[i].IsEmpty || slots[i].item != item) continue;
                int add = Mathf.Min(count, item.maxStack - slots[i].count);
                if (add <= 0) continue;
                slots[i].count += add;
                count -= add;
            }
            for (int i = 0; i < slots.Length && count > 0; i++)
            {
                if (!slots[i].IsEmpty) continue;
                int add = Mathf.Min(count, item.maxStack);
                slots[i] = new InventorySlot { item = item, count = add };
                count -= add;
            }
            return count;
        }

        private void Commit()
        {
            var list = GameProgress.Data.items;
            list.Clear();
            for (int i = 0; i < slots.Length; i++)
                if (!slots[i].IsEmpty)
                    list.Add(new ItemStack { itemId = slots[i].item.id, count = slots[i].count, slot = i });
            Changed?.Invoke();
        }

        /// <summary>Dựng lại túi từ GameProgress (sau khi tải bản lưu).</summary>
        public void LoadFromProgress()
        {
            Array.Clear(slots, 0, slots.Length);
            var saved = GameProgress.Data.items;
            var leftovers = new List<(ItemConfig item, int count)>(); // bản lưu cũ không có số ô, ô trùng hoặc vượt maxStack
            foreach (var stack in saved)
            {
                if (stack == null || stack.count <= 0) continue;
                var item = database != null ? database.Get(stack.itemId) : null;
                if (item == null)
                {
                    Debug.LogWarning($"[Inventory] Bản lưu có vật phẩm lạ \"{stack.itemId}\" – bỏ qua.");
                    continue;
                }
                int placed = 0;
                if (stack.slot >= 0 && stack.slot < slots.Length && slots[stack.slot].IsEmpty)
                {
                    placed = Mathf.Min(stack.count, item.maxStack);
                    slots[stack.slot] = new InventorySlot { item = item, count = placed };
                }
                if (stack.count > placed) leftovers.Add((item, stack.count - placed));
            }
            foreach (var (item, count) in leftovers)
                if (Place(item, count) > 0)
                    Debug.LogWarning($"[Inventory] Túi không đủ chỗ cho {item.id} x{count} từ bản lưu.");
            Commit();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Debug: đổ đầy mọi ô trống bằng các vật phẩm trong database (mỗi ô đầy chồng).</summary>
        public void DebugFill()
        {
            if (database == null || database.items.Count == 0) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty) continue;
                var item = database.items[i % database.items.Count];
                if (item != null) slots[i] = new InventorySlot { item = item, count = item.maxStack };
            }
            Commit();
        }

        public void DebugClear()
        {
            Array.Clear(slots, 0, slots.Length);
            Commit();
        }
#endif
    }
}
