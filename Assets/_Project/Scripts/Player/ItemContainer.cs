using System;
using System.Collections.Generic;
using Invasion.Core;
using Invasion.Data;
using UnityEngine;

namespace Invasion.Player
{
    /// <summary>
    /// MEC-02 / UI-BASE-01: dãy ô vật phẩm gộp chồng theo ItemConfig.maxStack, dùng chung cho túi đồ (Inventory)
    /// và kho đồ trạm (StationStorage). Mọi thay đổi ghi ngay vào danh sách ItemStack của bản lưu (saved).
    /// Thêm vật phẩm là "tất cả hoặc không" (GDD 9.6).
    /// </summary>
    public class ItemContainer
    {
        private readonly InventorySlot[] slots;
        private readonly Func<List<ItemStack>> saved;
        private readonly ItemDatabase database;
        private readonly string label;

        /// <summary>Nội dung thay đổi (UI vẽ lại).</summary>
        public event Action Changed;

        /// <param name="savedList">Danh sách trong GameProgress.Data (gọi lại mỗi lần vì Data đổi khi tải game).</param>
        public ItemContainer(int slotCount, ItemDatabase database, Func<List<ItemStack>> savedList, string label)
        {
            slots = new InventorySlot[Mathf.Max(1, slotCount)];
            this.database = database;
            saved = savedList;
            this.label = label;
        }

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

        /// <summary>Số lượng tối đa của item còn nhét vừa.</summary>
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

        /// <summary>Bỏ đi count vật phẩm (vd trả chi phí nâng cấp). Không đủ thì không bỏ gì, trả false.</summary>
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

        /// <summary>Lấy ra tối đa count vật phẩm từ đúng một ô (chuyển đồ giữa túi và kho). Trả số đã lấy.</summary>
        public int TakeAt(int index, int count)
        {
            if (index < 0 || index >= slots.Length || slots[index].IsEmpty || count <= 0) return 0;
            int take = Mathf.Min(count, slots[index].count);
            slots[index].count -= take;
            if (slots[index].count <= 0) slots[index] = default;
            Commit();
            return take;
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
            var list = saved();
            list.Clear();
            for (int i = 0; i < slots.Length; i++)
                if (!slots[i].IsEmpty)
                    list.Add(new ItemStack { itemId = slots[i].item.id, count = slots[i].count, slot = i });
            Changed?.Invoke();
        }

        /// <summary>Dựng lại từ bản lưu (sau khi tải game).</summary>
        public void LoadFromProgress()
        {
            Array.Clear(slots, 0, slots.Length);
            var list = saved();
            var leftovers = new List<(ItemConfig item, int count)>(); // bản lưu cũ không có số ô, ô trùng hoặc vượt maxStack
            foreach (var stack in list)
            {
                if (stack == null || stack.count <= 0) continue;
                var item = database != null ? database.Get(stack.itemId) : null;
                if (item == null)
                {
                    Debug.LogWarning($"[{label}] Bản lưu có vật phẩm lạ \"{stack.itemId}\" – bỏ qua.");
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
                    Debug.LogWarning($"[{label}] Không đủ chỗ cho {item.id} x{count} từ bản lưu.");
            Commit();
        }

        /// <summary>Đổ đầy mọi ô trống bằng các vật phẩm trong database (debug).</summary>
        public void FillAll()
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

        public void Clear()
        {
            Array.Clear(slots, 0, slots.Length);
            Commit();
        }
    }
}
