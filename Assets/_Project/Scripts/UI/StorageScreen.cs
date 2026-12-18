using System.Collections.Generic;
using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using Invasion.World;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// UI-BASE-01: màn hòm đồ trong trạm. Trái: túi đồ (100 ô), phải: kho chung mọi trạm.
    /// Bấm một ô = chuyển cả chồng sang bên kia, Shift + bấm = chuyển 1, chuột phải = chuyển một nửa.
    /// Nút "Cất nguyên liệu" dồn mọi kim loại/đá vào kho; "Lấy hết" lấy về túi những gì còn vừa.
    /// Bên kia đầy thì chuyển phần vừa, phần còn lại giữ nguyên chỗ cũ (không bao giờ mất đồ).
    /// Mở = tạm dừng game; Esc hoặc nút Đóng để đóng (không dùng Tab để khỏi mở nhầm hành trang cùng lúc).
    /// </summary>
    public class StorageScreen : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform bagGrid;
        [SerializeField] private RectTransform storageGrid;
        [SerializeField] private InventorySlotView slotTemplate;
        [SerializeField] private Sprite slotNormal;
        [SerializeField] private Sprite slotSelected;
        [SerializeField] private TMP_Text bagCapacity;
        [SerializeField] private TMP_Text storageCapacity;
        [SerializeField] private Button storeMaterialsButton;
        [SerializeField] private Button takeAllButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Image detailIcon;
        [SerializeField] private TMP_Text detailName;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private StationInterior interior;

        private class Grid : ISlotGridOwner
        {
            public StorageScreen screen;
            public bool isBag;
            public readonly List<InventorySlotView> views = new List<InventorySlotView>();
            public void Select(int index) => screen.Hover(isBag, index);
            public void ClickSlot(int index, PointerEventData e) => screen.Click(isBag, index, e);
        }

        private readonly Grid bag = new Grid { isBag = true };
        private readonly Grid store = new Grid { isBag = false };
        private ItemContainer bagItems;
        private ItemContainer storeItems;
        private StorageLocker locker;
        private bool hoverBag = true;
        private int hoverIndex = -1;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            root.SetActive(false);
            slotTemplate.gameObject.SetActive(false);
            bag.screen = this;
            store.screen = this;
            if (storeMaterialsButton != null) storeMaterialsButton.onClick.AddListener(StoreMaterials);
            if (takeAllButton != null) takeAllButton.onClick.AddListener(TakeAll);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
        }

        private void OnEnable() => GameEvents.PauseChanged += OnPauseChanged;
        private void OnDisable() => GameEvents.PauseChanged -= OnPauseChanged;

        public void Open(Inventory inventory, ItemContainer storage, StorageLocker from)
        {
            var gm = GameManager.Instance;
            if (IsOpen || inventory == null || storage == null || gm == null || gm.IsPaused) return;
            Unsubscribe();
            bagItems = inventory.Container;
            storeItems = storage;
            locker = from;
            bagItems.Changed += Refresh;
            storeItems.Changed += Refresh;
            Build(bag, bagGrid, bagItems.SlotCount);
            Build(store, storageGrid, storeItems.SlotCount);

            IsOpen = true;
            root.SetActive(true);
            gm.SetPaused(true, showPauseMenu: false);
            UIHelpers.EnsureEventSystem();
            hoverIndex = -1;
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            if (GameManager.Instance != null) GameManager.Instance.SetPaused(false); // → OnPauseChanged(false) ẩn màn
            else Hide();
        }

        private void OnPauseChanged(bool paused)
        {
            if (!paused && IsOpen) Hide();
        }

        private void Hide()
        {
            IsOpen = false;
            root.SetActive(false);
            if (locker != null) locker.SetOpen(false);
            Unsubscribe();
        }

        private void Unsubscribe()
        {
            if (bagItems != null) bagItems.Changed -= Refresh;
            if (storeItems != null) storeItems.Changed -= Refresh;
        }

        private void Build(Grid grid, RectTransform parent, int count)
        {
            while (grid.views.Count < count)
            {
                var view = Instantiate(slotTemplate, parent);
                view.name = $"Slot_{grid.views.Count:000}";
                view.gameObject.SetActive(true);
                view.Bind(grid, grid.views.Count);
                grid.views.Add(view);
            }
        }

        // ------------------------------------------------------------ thao tác

        private void Hover(bool isBag, int index)
        {
            hoverBag = isBag;
            hoverIndex = index;
            Refresh();
        }

        private void Click(bool isBag, int index, PointerEventData e)
        {
            ItemContainer from = isBag ? bagItems : storeItems;
            ItemContainer to = isBag ? storeItems : bagItems;
            if (from == null || index < 0 || index >= from.SlotCount) return;
            InventorySlot slot = from[index];
            if (slot.IsEmpty) return;

            bool shift = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            int want = shift ? 1 : e != null && e.button == PointerEventData.InputButton.Right ? Mathf.CeilToInt(slot.count * 0.5f) : slot.count;
            int moved = Move(from, to, index, want);
            if (moved == 0)
                GameEvents.RaiseToast(isBag ? "Hòm đồ đã đầy" : "Túi đồ đã đầy", ToastKind.Warning);
            else PlayStoreSound();
        }

        // Chuyển tối đa want vật phẩm từ ô index; chỉ chuyển phần bên kia còn chứa vừa.
        private static int Move(ItemContainer from, ItemContainer to, int index, int want)
        {
            InventorySlot slot = from[index];
            if (slot.IsEmpty) return 0;
            ItemConfig item = slot.item;
            int n = Mathf.Min(want, slot.count, to.SpaceFor(item));
            if (n <= 0) return 0;
            int taken = from.TakeAt(index, n);
            if (!to.TryAdd(item, taken))
            {
                from.TryAdd(item, taken); // không xảy ra vì đã kiểm tra chỗ; phòng hờ để không mất đồ
                return 0;
            }
            return taken;
        }

        /// <summary>Dồn mọi kim loại và đá đột biến trong túi vào kho.</summary>
        private void StoreMaterials()
        {
            int moved = 0;
            bool full = false;
            for (int i = 0; i < bagItems.SlotCount; i++)
            {
                InventorySlot s = bagItems[i];
                if (s.IsEmpty || (s.item.kind != ItemKind.Metal && s.item.kind != ItemKind.Gem)) continue;
                int n = Move(bagItems, storeItems, i, s.count);
                moved += n;
                if (n < s.count) full = true;
            }
            Report(moved, full, "Đã cất {0} nguyên liệu vào hòm", "Hòm đồ đã đầy", "Túi không có kim loại hay đá để cất");
        }

        /// <summary>Lấy hết đồ trong kho về túi (phần không vừa giữ lại trong kho).</summary>
        private void TakeAll()
        {
            int moved = 0;
            bool full = false;
            for (int i = 0; i < storeItems.SlotCount; i++)
            {
                InventorySlot s = storeItems[i];
                if (s.IsEmpty) continue;
                int n = Move(storeItems, bagItems, i, s.count);
                moved += n;
                if (n < s.count) full = true;
            }
            Report(moved, full, "Đã lấy {0} vật phẩm về túi", "Túi đồ đã đầy", "Hòm đồ đang trống");
        }

        private void Report(int moved, bool full, string doneFormat, string fullText, string emptyText)
        {
            if (moved > 0)
            {
                PlayStoreSound();
                GameEvents.RaiseToast(full ? $"{string.Format(doneFormat, moved)} – {fullText.ToLower()}" : string.Format(doneFormat, moved),
                    full ? ToastKind.Warning : ToastKind.Success);
            }
            else GameEvents.RaiseToast(full ? fullText : emptyText, ToastKind.Warning);
        }

        private void PlayStoreSound()
        {
            if (interior != null && interior.Config != null) interior.PlaySound(interior.Config.storeSound);
        }

        // ------------------------------------------------------------ vẽ

        private void Refresh()
        {
            if (!IsOpen || bagItems == null || storeItems == null) return;
            Paint(bag, bagItems);
            Paint(store, storeItems);
            bagCapacity.text = $"{bagItems.UsedSlots}/{bagItems.SlotCount} ô";
            storageCapacity.text = $"{storeItems.UsedSlots}/{storeItems.SlotCount} ô";
            RefreshDetail();
        }

        private void Paint(Grid grid, ItemContainer items)
        {
            for (int i = 0; i < grid.views.Count; i++)
            {
                bool selected = grid.isBag == hoverBag && i == hoverIndex;
                grid.views[i].gameObject.SetActive(i < items.SlotCount);
                if (i < items.SlotCount) grid.views[i].Show(items[i], selected, slotNormal, slotSelected);
            }
        }

        private void RefreshDetail()
        {
            ItemContainer items = hoverBag ? bagItems : storeItems;
            InventorySlot slot = hoverIndex >= 0 && hoverIndex < items.SlotCount ? items[hoverIndex] : default;
            if (slot.IsEmpty)
            {
                detailIcon.enabled = false;
                detailName.text = "";
                detailText.text = "Rê chuột lên một ô để xem. Bấm: chuyển cả ô · Shift + bấm: chuyển 1 · Chuột phải: chuyển một nửa";
                return;
            }
            detailIcon.enabled = slot.item.icon != null;
            detailIcon.sprite = slot.item.icon;
            detailName.text = $"{slot.item.displayName}  <size=70%><color=#8FD9F0>{ItemConfig.KindName(slot.item.kind)}</color></size>";
            int inBag = bagItems.Count(slot.item.id), inStore = storeItems.Count(slot.item.id);
            detailText.text = $"Trong túi: {inBag}   ·   Trong hòm: {inStore}   ·   {(hoverBag ? "Bấm để cất vào hòm" : "Bấm để lấy về túi")}";
        }
    }
}
