using System.Collections.Generic;
using System.Text;
using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using Invasion.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// MEC-08 / UI-BASE-01: máy nâng cấp trong trạm. Bốn trang: Kỹ năng (điểm XP, dùng lại SkillPanel), Giáp (mở khóa,
    /// nâng bậc, thay giáp), Súng (1/2/3 tia), Đá đột biến (oxy, bứt tốc, sát thương, tốc bắn).
    /// Dải dưới cùng cho biết số nguyên liệu đang có (túi + hòm đồ trạm). Thiếu thì bấm vẫn được, chỉ hiện lý do.
    /// Mở = tạm dừng game; Esc hoặc nút Đóng để đóng.
    /// </summary>
    public class UpgradeScreen : MonoBehaviour
    {
        private enum Page { Skills, Armor, Gun, Gems }

        [SerializeField] private GameObject root;
        [SerializeField] private StationInterior interior;

        [Header("Tab")]
        [SerializeField] private Button skillsTab;
        [SerializeField] private Button armorTab;
        [SerializeField] private Button gunTab;
        [SerializeField] private Button gemsTab;
        [SerializeField] private Sprite tabNormal;
        [SerializeField] private Sprite tabSelected;
        [SerializeField] private Button closeButton;

        [Header("Trang")]
        [SerializeField] private GameObject skillsPage;
        [SerializeField] private GameObject equipmentPage;
        [SerializeField] private TMP_Text pageTitle;
        [SerializeField] private TMP_Text pageNote;
        [SerializeField] private RectTransform rowContainer;
        [SerializeField] private UpgradeRowView rowTemplate;

        [Header("Nguyên liệu")]
        [SerializeField] private RectTransform materialContainer;
        [SerializeField] private GameObject materialTemplate;

        private readonly List<UpgradeRowView> rows = new List<UpgradeRowView>();
        private readonly List<(ItemConfig item, TMP_Text text)> materials = new List<(ItemConfig, TMP_Text)>();
        private PlayerEquipment equipment;
        private Inventory inventory;
        private Page page;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            root.SetActive(false);
            rowTemplate.gameObject.SetActive(false);
            materialTemplate.SetActive(false);
            skillsTab.onClick.AddListener(() => ShowPage(Page.Skills));
            armorTab.onClick.AddListener(() => ShowPage(Page.Armor));
            gunTab.onClick.AddListener(() => ShowPage(Page.Gun));
            gemsTab.onClick.AddListener(() => ShowPage(Page.Gems));
            if (closeButton != null) closeButton.onClick.AddListener(Close);
        }

        private void OnEnable() => GameEvents.PauseChanged += OnPauseChanged;

        private void OnDisable()
        {
            GameEvents.PauseChanged -= OnPauseChanged;
            Unsubscribe();
        }

        public void Open()
        {
            var gm = GameManager.Instance;
            if (IsOpen || gm == null || gm.IsPaused) return;
            if (equipment == null)
            {
                equipment = FindAnyObjectByType<PlayerEquipment>();
                if (equipment == null || equipment.Config == null)
                {
                    GameEvents.RaiseToast("Máy nâng cấp chưa sẵn sàng (thiếu PlayerEquipment)", ToastKind.Warning);
                    return;
                }
                inventory = equipment.GetComponent<Inventory>();
                BuildMaterials();
            }
            equipment.Changed += Refresh;
            inventory.Changed += Refresh;

            IsOpen = true;
            root.SetActive(true);
            gm.SetPaused(true, showPauseMenu: false);
            UIHelpers.EnsureEventSystem();
            ShowPage(page);
        }

        public void Close()
        {
            if (!IsOpen) return;
            if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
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
            Unsubscribe();
        }

        private void Unsubscribe()
        {
            if (equipment != null) equipment.Changed -= Refresh;
            if (inventory != null) inventory.Changed -= Refresh;
        }

        private void ShowPage(Page target)
        {
            page = target;
            skillsPage.SetActive(page == Page.Skills);
            equipmentPage.SetActive(page != Page.Skills);
            skillsTab.image.sprite = page == Page.Skills ? tabSelected : tabNormal;
            armorTab.image.sprite = page == Page.Armor ? tabSelected : tabNormal;
            gunTab.image.sprite = page == Page.Gun ? tabSelected : tabNormal;
            gemsTab.image.sprite = page == Page.Gems ? tabSelected : tabNormal;
            Refresh();
        }

        // ------------------------------------------------------------ nguyên liệu

        private void BuildMaterials()
        {
            var db = inventory != null ? inventory.Database : null;
            if (db == null) return;
            foreach (var item in db.items)
            {
                if (item == null || (item.kind != ItemKind.Metal && item.kind != ItemKind.Gem && item.kind != ItemKind.BossItem)) continue;
                var go = Instantiate(materialTemplate, materialContainer);
                go.name = $"Mat_{item.id}";
                go.SetActive(true);
                var iconTf = go.transform.Find("Icon");
                var image = iconTf != null ? iconTf.GetComponent<Image>() : null;
                if (image != null)
                {
                    image.sprite = item.icon;
                    image.enabled = item.icon != null;
                }
                materials.Add((item, go.GetComponentInChildren<TMP_Text>()));
            }
        }

        private void RefreshMaterials()
        {
            foreach (var (item, text) in materials)
                if (text != null) text.text = equipment.Owned(item).ToString();
        }

        // ------------------------------------------------------------ vẽ

        private void Refresh()
        {
            if (!IsOpen || equipment == null) return;
            RefreshMaterials();
            if (page == Page.Skills) return; // SkillPanel tự vẽ
            var config = equipment.Config;
            switch (page)
            {
                case Page.Armor:
                    pageTitle.text = "GIÁP LẶN";
                    pageNote.text = "Kim loại bạc / vàng / kim cương dùng để chế và nâng giáp. Chỉ mặc được một bộ.";
                    EnsureRows(config.armors.Length);
                    for (int i = 0; i < config.armors.Length; i++) ShowArmor(rows[i], config.armors[i]);
                    break;
                case Page.Gun:
                    pageTitle.text = "SÚNG";
                    pageNote.text = "Nâng súng để bắn nhiều tia cùng lúc. Mỗi phát vẫn chỉ tốn một viên đạn.";
                    EnsureRows(1);
                    ShowGun(rows[0], config);
                    break;
                case Page.Gems:
                    pageTitle.text = "ĐÁ ĐỘT BIẾN";
                    pageNote.text = "Gắn đá cùng màu để tăng chỉ số. Vật phẩm lấy từ túi trước, thiếu thì lấy trong hòm đồ trạm.";
                    EnsureRows(config.gems.Length);
                    for (int i = 0; i < config.gems.Length; i++) ShowGem(rows[i], config.gems[i]);
                    break;
            }
        }

        private void Upgraded(bool success)
        {
            if (success && interior != null && interior.Config != null) interior.PlaySound(interior.Config.upgradeSound);
        }

        private void EnsureRows(int count)
        {
            while (rows.Count < count)
            {
                var row = Instantiate(rowTemplate, rowContainer);
                row.name = $"Row_{rows.Count}";
                rows.Add(row);
            }
            for (int i = 0; i < rows.Count; i++) rows[i].gameObject.SetActive(i < count);
        }

        private List<CostLine> Costs(IEnumerable<ItemCost> cost)
        {
            var list = new List<CostLine>();
            if (cost == null) return list;
            foreach (var c in cost)
            {
                if (c == null || c.item == null || c.count <= 0) continue;
                var same = list.FindIndex(l => l.item == c.item);
                if (same >= 0)
                {
                    var l = list[same];
                    l.need += c.count;
                    list[same] = l;
                }
                else list.Add(new CostLine { item = c.item, have = equipment.Owned(c.item), need = c.count });
            }
            return list;
        }

        private static bool Affordable(List<CostLine> costs)
        {
            foreach (var c in costs) if (c.have < c.need) return false;
            return true;
        }

        private void ShowArmor(UpgradeRowView row, EquipmentConfig.Armor armor)
        {
            int tier = equipment.ArmorTier(armor);
            bool worn = armor.id == equipment.EquippedArmorId;
            bool max = tier >= armor.MaxTier;
            row.Bind(() => Upgraded(equipment.TryUpgradeArmor(armor)), () => equipment.Equip(armor));
            row.ShowHeader(armor.icon, armor.accent, armor.displayName,
                worn ? "<color=#7CF29A>ĐANG MẶC</color>" : tier == 0 ? "<color=#A0AAB8>CHƯA CHẾ</color>" : "",
                "Bậc", tier, armor.MaxTier);

            string effect = tier == 0 ? $"Bậc 1: {ArmorEffect(armor.Tier(1))}"
                : max ? ArmorEffect(armor.Tier(tier))
                : $"{ArmorEffect(armor.Tier(tier))}{Next}{ArmorEffect(armor.Tier(tier + 1))}";
            var costs = max ? null : Costs(armor.tiers[tier].cost);
            row.ShowBody(effect, armor.description, costs);
            bool ready = !max && Affordable(costs);
            row.ShowButtons(max ? "Tối đa" : tier == 0 ? "Chế tạo" : "Nâng cấp", ready,
                tier == 0 ? null : worn ? "Đang mặc" : "Mặc", tier > 0 && !worn);
        }

        // hiệu ứng bậc kế tiếp xuống dòng riêng để dòng không dài tràn sang ô chi phí
        private const string Next = "\n» ";

        private static string ArmorEffect(EquipmentConfig.ArmorTier t)
        {
            if (t == null) return "";
            var sb = new StringBuilder();
            void Part(string s)
            {
                if (sb.Length > 0) sb.Append(" · ");
                sb.Append(s);
            }
            if (t.bonusOxygen > 0f) Part($"Oxy +{t.bonusOxygen:0}");
            if (t.bonusHealth > 0f) Part($"Máu +{t.bonusHealth:0}");
            if (t.dashCooldownMultiplier < 0.999f) Part($"Hồi dash −{1f - t.dashCooldownMultiplier:P0}");
            if (t.speedMultiplier > 1.001f) Part($"Tốc bơi +{t.speedMultiplier - 1f:P0}");
            return sb.Length > 0 ? sb.ToString() : "Chỉ số cơ bản";
        }

        private void ShowGun(UpgradeRowView row, EquipmentConfig config)
        {
            int tier = equipment.GunTier;
            int maxTier = config.gunTiers.Length;
            bool max = tier >= maxTier;
            row.Bind(() => Upgraded(equipment.TryUpgradeGun()), null);
            var current = config.GetGunTier(tier);
            var icon = current != null && current.icon != null ? current.icon : config.gunIcon; // hình súng đúng bậc đang có
            row.ShowHeader(icon, new Color(0.45f, 0.85f, 1f), config.gunDisplayName, "", "Bậc", tier, maxTier);
            string effect = max ? GunEffect(config.GetGunTier(tier)) : $"{GunEffect(config.GetGunTier(tier))}{Next}{GunEffect(config.GetGunTier(tier + 1))}";
            var costs = max ? null : Costs(config.gunTiers[tier].cost);
            row.ShowBody(effect, config.gunDescription, costs);
            row.ShowButtons(max ? "Tối đa" : "Nâng cấp", !max && Affordable(costs), null, false);
        }

        private static string GunEffect(EquipmentConfig.GunTier t)
        {
            if (t == null) return "";
            return t.beams <= 1 ? "1 tia" : $"{t.beams} tia · mỗi tia {t.damagePerBeam:P0} sát thương";
        }

        private void ShowGem(UpgradeRowView row, EquipmentConfig.Gem gem)
        {
            int level = equipment.GemLevel(gem.stat);
            bool max = level >= gem.MaxLevel;
            row.Bind(() => Upgraded(equipment.TryUpgradeGem(gem.stat)), null);
            row.ShowHeader(gem.item != null ? gem.item.icon : null, gem.item != null ? gem.item.accentColor : Color.white,
                gem.displayName, "", "Cấp", level, gem.MaxLevel);
            string effect = max ? gem.Effect(level)
                : level == 0 ? $"Cấp 1: {gem.Effect(1)}"
                : $"{gem.Effect(level)}{Next}{gem.Effect(level + 1)}";
            var costs = max ? null : Costs(equipment.GemCost(gem, level + 1));
            row.ShowBody(effect, gem.description, costs);
            row.ShowButtons(max ? "Tối đa" : "Gắn đá", !max && Affordable(costs), null, false);
        }
    }
}
