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
        [SerializeField] private RectTransform rowContainer;
        [SerializeField] private UpgradeRowView rowTemplate;
        [Tooltip("Bảng tổng chỉ số nhân vật bên phải (dùng chung với tab Nhân vật ở Hành trang). Rê chuột lên nút để xem trước.")]
        [SerializeField] private CharacterStatsPanel statsPanel;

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
            ClearPreview(); // vừa nâng/mặc xong: bỏ bản xem trước cũ, bảng hiện chỉ số mới
            RefreshMaterials();
            if (page == Page.Skills) return; // SkillPanel tự vẽ
            var config = equipment.Config;
            switch (page)
            {
                case Page.Armor:
                    EnsureRows(config.armors.Length);
                    for (int i = 0; i < config.armors.Length; i++) ShowArmor(rows[i], config.armors[i]);
                    break;
                case Page.Gun:
                    EnsureRows(1);
                    ShowGun(rows[0], config);
                    break;
                case Page.Gems:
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
            row.SetHover(
                max ? null : Preview(new GearPreview { title = $"{armor.displayName} bậc {tier + 1}", armor = armor, armorTier = tier + 1 }),
                tier == 0 || worn ? null : Preview(new GearPreview { title = $"Mặc {armor.displayName}", armor = armor, armorTier = tier }),
                ClearPreview);
            row.ShowHeader(armor.icon, armor.accent, armor.displayName,
                worn ? "<color=#7CF29A>ĐANG MẶC</color>" : tier == 0 ? "<color=#A0AAB8>CHƯA CHẾ</color>" : "",
                "Bậc", tier, armor.MaxTier);

            string effect = tier == 0 ? $"Bậc 1: {ArmorEffect(armor.Tier(1))}"
                : max ? ArmorEffect(armor.Tier(tier))
                : $"{ArmorEffect(armor.Tier(tier))}{Next}{ArmorEffect(armor.Tier(tier + 1))}";
            var costs = max ? null : Costs(armor.tiers[tier].cost);
            row.ShowBody(effect, armor.description, costs);
            row.ShowStats(ArmorStats(armor, tier, max));
            bool ready = !max && Affordable(costs);
            row.ShowButtons(max ? "Tối đa" : tier == 0 ? "Chế tạo" : "Nâng cấp", ready,
                tier == 0 ? null : worn ? "Đang mặc" : "Mặc", tier > 0 && !worn);
        }

        // ---------------------------------------------------------------- xem trước chỉ số (bảng bên phải)
        private System.Action Preview(GearPreview p) => () =>
        {
            if (statsPanel != null) statsPanel.ShowPreview(p);
        };

        private void ClearPreview()
        {
            if (statsPanel != null) statsPanel.ShowPreview(null);
        }

        // ---------------------------------------------------------------- thanh chỉ số (MEC-08)
        private static readonly List<StatLine> Stats = new List<StatLine>();
        private const string GainColor = "#7CF29A";

        /// <summary>Chữ cạnh thanh: "30" hoặc "30 » 40" (phần kế tiếp màu xanh như phần tăng trên thanh).</summary>
        private static string Value(float current, float next, string format, bool showNext)
        {
            string cur = string.Format(format, current);
            return showNext && !Mathf.Approximately(current, next)
                ? $"{cur} <color={GainColor}>» {string.Format(format, next)}</color>" : cur;
        }

        private static void AddStat(string label, float current, float next, float max, string format, bool showNext)
        {
            Stats.Add(new StatLine { label = label, current = current, next = next, max = max, value = Value(current, next, format, showNext) });
        }

        /// <summary>4 chỉ số giáp, cùng thang cho mọi bộ (mức cao nhất của mọi giáp) để so sánh giữa các giáp.</summary>
        private List<StatLine> ArmorStats(EquipmentConfig.Armor armor, int tier, bool max)
        {
            Stats.Clear();
            var config = equipment.Config;
            float maxOxy = 0f, maxHp = 0f, maxDash = 0f, maxSpeed = 0f;
            foreach (var a in config.armors)
            {
                if (a == null) continue;
                foreach (var t in a.tiers)
                {
                    maxOxy = Mathf.Max(maxOxy, t.bonusOxygen);
                    maxHp = Mathf.Max(maxHp, t.bonusHealth);
                    maxDash = Mathf.Max(maxDash, 1f - t.dashCooldownMultiplier);
                    maxSpeed = Mathf.Max(maxSpeed, t.speedMultiplier - 1f);
                }
            }
            var cur = armor.Tier(tier);
            var next = max ? cur : armor.Tier(tier + 1);
            float Oxy(EquipmentConfig.ArmorTier t) => t != null ? t.bonusOxygen : 0f;
            float Hp(EquipmentConfig.ArmorTier t) => t != null ? t.bonusHealth : 0f;
            float Dash(EquipmentConfig.ArmorTier t) => t != null ? 1f - t.dashCooldownMultiplier : 0f;
            float Speed(EquipmentConfig.ArmorTier t) => t != null ? t.speedMultiplier - 1f : 0f;
            AddStat("Oxy", Oxy(cur), Oxy(next), maxOxy, "+{0:0}", !max);
            AddStat("Máu", Hp(cur), Hp(next), maxHp, "+{0:0}", !max);
            AddStat("Hồi dash", Dash(cur), Dash(next), maxDash, "−{0:0%}", !max);
            AddStat("Tốc bơi", Speed(cur), Speed(next), maxSpeed, "+{0:0%}", !max);
            return Stats;
        }

        /// <summary>
        /// Súng: số tia, sát thương thật mỗi tia và tổng sát thương một phát (nếu mọi tia cùng trúng) – tính đúng như PlayerCombat.Fire:
        /// sát thương súng × hệ số đá đỏ × (nhiều tia ? sát thương mỗi tia : 1).
        /// </summary>
        private List<StatLine> GunStats(EquipmentConfig config, int tier, bool max)
        {
            Stats.Clear();
            float baseDamage = equipment.GunBaseDamage * equipment.GunDamageMultiplier;
            float Beams(EquipmentConfig.GunTier t) => t != null ? t.beams : 1f;
            float PerBeam(EquipmentConfig.GunTier t) => baseDamage * (t != null && t.beams > 1 ? t.damagePerBeam : 1f);
            float Total(EquipmentConfig.GunTier t) => Beams(t) * PerBeam(t);
            float maxBeams = 1f, maxPerBeam = baseDamage, maxTotal = baseDamage;
            foreach (var t in config.gunTiers)
            {
                maxBeams = Mathf.Max(maxBeams, Beams(t));
                maxPerBeam = Mathf.Max(maxPerBeam, PerBeam(t));
                maxTotal = Mathf.Max(maxTotal, Total(t));
            }
            var cur = config.GetGunTier(tier);
            var next = max ? cur : config.GetGunTier(tier + 1);
            AddStat("Số tia", Beams(cur), Beams(next), maxBeams, "{0:0}", !max);
            AddStat("ST mỗi tia", PerBeam(cur), PerBeam(next), maxPerBeam, "{0:0.#}", !max);
            AddStat("Tổng sát thương", Total(cur), Total(next), maxTotal, "{0:0.#}", !max);
            return Stats;
        }

        private static List<StatLine> GemStats(EquipmentConfig.Gem gem, int level, bool max)
        {
            Stats.Clear();
            string label = gem.stat switch
            {
                GemStat.Oxygen => "Oxy tối đa",
                GemStat.Dash => "Hồi dash",
                GemStat.Damage => "Sát thương",
                _ => "Tốc bắn",
            };
            string format = gem.stat == GemStat.Oxygen ? "+{0:0}" : gem.stat == GemStat.Dash ? "−{0:0%}" : "+{0:0%}";
            float cur = gem.perLevel*level;
            float next = max ? cur : gem.perLevel*(level + 1);
            AddStat(label, cur, next, gem.perLevel*gem.MaxLevel, format, !max);
            return Stats;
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
            row.SetHover(max ? null : Preview(new GearPreview { title = $"{config.gunDisplayName} bậc {tier + 1}", gunTier = tier + 1 }),
                null, ClearPreview);
            var current = config.GetGunTier(tier);
            var icon = current != null && current.icon != null ? current.icon : config.gunIcon; // hình súng đúng bậc đang có
            row.ShowHeader(icon, new Color(0.45f, 0.85f, 1f), config.gunDisplayName, "", "Bậc", tier, maxTier);
            string effect = max ? GunEffect(config.GetGunTier(tier)) : $"{GunEffect(config.GetGunTier(tier))}{Next}{GunEffect(config.GetGunTier(tier + 1))}";
            var costs = max ? null : Costs(config.gunTiers[tier].cost);
            row.ShowBody(effect, config.gunDescription, costs);
            row.ShowStats(GunStats(config, tier, max));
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
            row.SetHover(max ? null : Preview(new GearPreview
                {
                    title = $"{gem.displayName} cấp {level + 1}", hasGem = true, gem = gem.stat, gemLevel = level + 1,
                }), null, ClearPreview);
            row.ShowHeader(gem.item != null ? gem.item.icon : null, gem.item != null ? gem.item.accentColor : Color.white,
                gem.displayName, "", "Cấp", level, gem.MaxLevel);
            string effect = max ? gem.Effect(level)
                : level == 0 ? $"Cấp 1: {gem.Effect(1)}"
                : $"{gem.Effect(level)}{Next}{gem.Effect(level + 1)}";
            var costs = max ? null : Costs(equipment.GemCost(gem, level + 1));
            row.ShowBody(effect, gem.description, costs);
            row.ShowStats(GemStats(gem, level, max));
            row.ShowButtons(max ? "Tối đa" : "Gắn đá", !max && Affordable(costs), null, false);
        }
    }
}
