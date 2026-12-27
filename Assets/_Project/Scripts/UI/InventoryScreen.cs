using System.Collections.Generic;
using System.Text;
using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// UI-BASE-01 (GDD 9.1): màn hành trang. Tab mở/đóng, Esc cũng đóng.
    /// Mở = tạm dừng game (timeScale 0) nhưng không hiện màn "TẠM DỪNG"; oxy, quái, hồi chiêu đều đứng yên,
    /// bấm chuột trong màn này không bắn vì PlayerCombat bỏ qua input khi timeScale = 0.
    /// Các trang: Vật phẩm (lưới 100 ô + chi tiết), Nhân vật, Kỹ năng (SkillPanel, nâng ở trạm), Mục tiêu và
    /// Tàu ngầm (SubmarinePanel, gọi tàu tới rước).
    /// </summary>
    public class InventoryScreen : MonoBehaviour, ISlotGridOwner
    {
        [SerializeField] private GameObject root;

        [Header("Tab")]
        [SerializeField] private Button itemsTab;
        [SerializeField] private Button objectivesTab;
        [SerializeField] private Button skillsTab;
        [SerializeField] private Button characterTab;
        [SerializeField] private GameObject itemsPage;
        [SerializeField] private GameObject objectivesPage;
        [SerializeField] private GameObject skillsPage;
        [Tooltip("Tab Nhân vật: bảng tổng chỉ số (CharacterStatsPanel, dùng chung với máy nâng cấp).")]
        [SerializeField] private GameObject characterPage;
        [SerializeField] private Button submarineTab;
        [SerializeField] private GameObject submarinePage;

        [Header("Lưới ô")]
        [SerializeField] private RectTransform grid;
        [SerializeField] private InventorySlotView slotTemplate;
        [SerializeField] private Sprite slotNormal;
        [SerializeField] private Sprite slotSelected;
        [SerializeField] private TMP_Text capacityText;
        [Tooltip("Số cột của lưới, dùng cho phím mũi tên.")]
        [SerializeField] private int columns = 10;

        [Header("Chi tiết vật phẩm")]
        [SerializeField] private Image detailIcon;
        [SerializeField] private Image detailGlow;
        [SerializeField] private TMP_Text detailName;
        [SerializeField] private TMP_Text detailKind;
        [SerializeField] private TMP_Text detailCount;
        [SerializeField] private TMP_Text detailDescription;

        [Header("Mục tiêu")]
        [SerializeField] private TMP_Text objectivesText;

        private readonly List<InventorySlotView> views = new List<InventorySlotView>();
        private PlayerInputReader input;
        private PlayerHealth health;
        private Inventory inventory;
        private int selected;
        private Page page;

        private enum Page { Items, Skills, Objectives, Character, Submarine }

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            root.SetActive(false);
            slotTemplate.gameObject.SetActive(false);
            itemsTab.onClick.AddListener(() => ShowTab(Page.Items));
            objectivesTab.onClick.AddListener(() => ShowTab(Page.Objectives));
            if (skillsTab != null) skillsTab.onClick.AddListener(() => ShowTab(Page.Skills));
            if (characterTab != null) characterTab.onClick.AddListener(() => ShowTab(Page.Character));
            if (submarineTab != null) submarineTab.onClick.AddListener(() => ShowTab(Page.Submarine));
        }

        private void Start()
        {
            input = FindAnyObjectByType<PlayerInputReader>();
            if (input != null)
            {
                inventory = input.GetComponent<Inventory>();
                health = input.GetComponent<PlayerHealth>();
            }
            if (inventory == null)
            {
                Debug.LogWarning("[InventoryScreen] Không tìm thấy Inventory trên Player – chạy menu Invasion/B/3.");
                enabled = false;
                return;
            }
            inventory.Changed += OnInventoryChanged;
            BuildSlots();
            EnsureEventSystem();
        }

        private void OnEnable()
        {
            GameEvents.PauseChanged += OnPauseChanged;
            Objectives.Changed += RefreshObjectives;
        }

        private void OnDisable()
        {
            GameEvents.PauseChanged -= OnPauseChanged;
            Objectives.Changed -= RefreshObjectives;
        }

        private void OnDestroy()
        {
            if (inventory != null) inventory.Changed -= OnInventoryChanged;
        }

        private void Update()
        {
            if (input == null) return;
            if (input.InventoryPressed)
            {
                if (IsOpen) Close();
                else Open();
            }
            if (IsOpen && page == Page.Items) Navigate();
        }

        public void Open()
        {
            var gm = GameManager.Instance;
            if (IsOpen || gm == null || gm.IsPaused) return; // đang ở màn tạm dừng thì không mở chồng
            if (health != null && health.IsDead) return;
            IsOpen = true;
            root.SetActive(true);
            gm.SetPaused(true, showPauseMenu: false);
            ShowTab(Page.Items);
        }

        /// <summary>Mở thẳng trang Kỹ năng (vd từ trạm).</summary>
        public void OpenSkills()
        {
            Open();
            if (IsOpen && skillsPage != null) ShowTab(Page.Skills);
        }

        public void Close()
        {
            if (!IsOpen) return;
            if (GameManager.Instance != null) GameManager.Instance.SetPaused(false); // → OnPauseChanged(false) ẩn màn
            else Hide();
        }

        // Esc (GameManager bỏ tạm dừng) cũng đóng màn này.
        private void OnPauseChanged(bool paused)
        {
            if (!paused) Hide();
        }

        private void Hide()
        {
            IsOpen = false;
            root.SetActive(false);
        }

        private void ShowTab(Page target)
        {
            if (target == Page.Skills && skillsPage == null) target = Page.Items; // prefab cũ chưa có trang kỹ năng
            if (target == Page.Character && characterPage == null) target = Page.Items;
            if (target == Page.Submarine && submarinePage == null) target = Page.Items;
            page = target;
            itemsPage.SetActive(page == Page.Items);
            objectivesPage.SetActive(page == Page.Objectives);
            if (skillsPage != null) skillsPage.SetActive(page == Page.Skills);
            if (characterPage != null) characterPage.SetActive(page == Page.Character);
            if (submarinePage != null) submarinePage.SetActive(page == Page.Submarine);
            itemsTab.image.sprite = page == Page.Items ? slotSelected : slotNormal;
            objectivesTab.image.sprite = page == Page.Objectives ? slotSelected : slotNormal;
            if (skillsTab != null) skillsTab.image.sprite = page == Page.Skills ? slotSelected : slotNormal;
            if (characterTab != null) characterTab.image.sprite = page == Page.Character ? slotSelected : slotNormal;
            if (submarineTab != null) submarineTab.image.sprite = page == Page.Submarine ? slotSelected : slotNormal;
            RefreshAll();
        }

        public void Select(int index)
        {
            index = Mathf.Clamp(index, 0, views.Count - 1);
            if (index == selected) return;
            int old = selected;
            selected = index;
            RefreshSlot(old);
            RefreshSlot(selected);
            RefreshDetail();
        }

        public void ClickSlot(int index, PointerEventData eventData) => Select(index);

        private void Navigate()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            int step = 0;
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) step = 1;
            else if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) step = -1;
            else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) step = columns;
            else if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) step = -columns;
            if (step != 0) Select(selected + step);
        }

        private void BuildSlots()
        {
            for (int i = 0; i < inventory.SlotCount; i++)
            {
                var view = Instantiate(slotTemplate, grid);
                view.name = $"Slot_{i:000}";
                view.gameObject.SetActive(true);
                view.Bind(this, i);
                views.Add(view);
            }
        }

        private void OnInventoryChanged()
        {
            if (IsOpen) RefreshAll();
        }

        private void RefreshAll()
        {
            if (inventory == null) return;
            for (int i = 0; i < views.Count; i++) RefreshSlot(i);
            RefreshDetail();
            capacityText.text = $"{inventory.UsedSlots}/{inventory.SlotCount} ô";
            RefreshObjectives();
        }

        private void RefreshSlot(int index)
        {
            if (index < 0 || index >= views.Count) return;
            views[index].Show(inventory[index], index == selected, slotNormal, slotSelected);
        }

        private void RefreshDetail()
        {
            var slot = inventory[selected];
            if (slot.IsEmpty)
            {
                detailIcon.enabled = false;
                if (detailGlow != null) detailGlow.enabled = false;
                detailName.text = "Ô trống";
                detailKind.text = "";
                detailCount.text = "";
                detailDescription.text = "Chọn một ô có vật phẩm để xem chi tiết.";
                return;
            }
            ItemConfig item = slot.item;
            detailIcon.enabled = item.icon != null;
            detailIcon.sprite = item.icon;
            if (detailGlow != null)
            {
                detailGlow.enabled = true;
                Color c = item.accentColor;
                c.a = 0.7f;
                detailGlow.color = c;
            }
            detailName.text = item.displayName;
            detailKind.text = ItemConfig.KindName(item.kind);
            int total = inventory.Count(item.id);
            detailCount.text = item.maxStack > 1
                ? $"Ô này: {slot.count}/{item.maxStack}   ·   Tổng: {total}"
                : $"Số lượng: {total}";
            detailDescription.text = item.description;
        }

        private void RefreshObjectives()
        {
            if (objectivesText == null) return;
            var sb = new StringBuilder();
            sb.Append("<b>MỤC TIÊU CHÍNH</b>\n");
            sb.Append(string.IsNullOrEmpty(Objectives.Main) ? "Chưa có mục tiêu" : Objectives.Main);
            sb.Append("\n\n<b>NHIỆM VỤ PHỤ</b>\n");
            if (Objectives.Side.Count == 0) sb.Append("Chưa phát hiện nhiệm vụ phụ");
            else foreach (var side in Objectives.Side) sb.Append("• ").Append(side).Append('\n');
            objectivesText.text = sb.ToString();
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }
}
