using System;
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
    /// MEC-02 / UI-BASE-01: túi đồ 100 ô, gộp chồng theo ItemConfig.maxStack (logic ô nằm ở ItemContainer).
    /// Thêm vật phẩm là "tất cả hoặc không": túi không đủ chỗ thì không nhận gì, vật phẩm nằm lại chỗ cũ (GDD 9.6).
    /// Mọi thay đổi ghi ngay vào GameProgress.Data.items; ra đĩa cùng lúc lưu checkpoint.
    /// </summary>
    public class Inventory : MonoBehaviour
    {
        [SerializeField] private InventoryConfig config;
        [SerializeField] private ItemDatabase database;

        private ItemContainer container;

        /// <summary>Gọi khi nội dung túi thay đổi (UI vẽ lại).</summary>
        public event Action Changed;

        public ItemContainer Container => container;
        public int SlotCount => container.SlotCount;
        public ItemDatabase Database => database;
        public InventorySlot this[int index] => container[index];
        public int UsedSlots => container.UsedSlots;

        private void Awake()
        {
            if (config == null) Debug.LogWarning("[Inventory] Chưa gán InventoryConfig, dùng 100 ô.");
            container = new ItemContainer(config != null ? config.slotCount : 100, database, () => GameProgress.Data.items, "Inventory");
            container.Changed += () => Changed?.Invoke();
        }

        // Start: GameManager đã đọc bản lưu trong Awake.
        private void Start() => LoadFromProgress();

        public int SpaceFor(ItemConfig item) => container.SpaceFor(item);
        public bool CanAdd(ItemConfig item, int count) => container.CanAdd(item, count);
        /// <summary>Thêm đủ count hoặc không thêm gì. Gộp vào ô cùng loại trước, rồi mới dùng ô trống.</summary>
        public bool TryAdd(ItemConfig item, int count) => container.TryAdd(item, count);
        public int Count(string itemId) => container.Count(itemId);
        /// <summary>Bỏ đi count vật phẩm (vd dùng để nâng cấp). Không đủ thì không bỏ gì, trả false.</summary>
        public bool Remove(string itemId, int count) => container.Remove(itemId, count);

        /// <summary>Dựng lại túi từ GameProgress (sau khi tải bản lưu).</summary>
        public void LoadFromProgress() => container.LoadFromProgress();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Debug: đổ đầy mọi ô trống bằng các vật phẩm trong database (mỗi ô đầy chồng).</summary>
        public void DebugFill() => container.FillAll();
        public void DebugClear() => container.Clear();
#endif
    }
}
