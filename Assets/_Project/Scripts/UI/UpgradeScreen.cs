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
    /// MEC-08 / UI-BASE-01: màn dùng chung của máy súng và máy giáp, mỗi máy chỉ hiện đồ của nó. Ba tab:
    /// 1. Chế tạo: danh sách súng / giáp, món chưa có thì chế tạo được.
    /// 2. Nâng cấp: chọn món bên trái (súng / giáp đã có, đá đột biến của máy), bên phải hiện hình lớn, chỉ số, vật phẩm cần và nút Nâng cấp.
    /// 3. Trang bị: hình lớn + 1 ô trống để gắn vật phẩm đặc biệt, bên cạnh là danh sách vật phẩm. Máy giáp đổi bộ đang mặc ở đây.
    /// Kỹ năng (điểm XP) nâng ở tab Kỹ năng của Hành trang.
    /// Dải dưới cùng cho biết số nguyên liệu máy đó dùng tới (túi + hòm đồ trạm). Thiếu thì bấm vẫn được, chỉ hiện lý do.
    /// Mở = tạm dừng game; Esc hoặc nút Đóng để đóng.
    /// </summary>
    public class UpgradeScreen : MonoBehaviour
    {
        private enum Page { Craft, Upgrade, Equip }

        [SerializeField] private GameObject root;
        [SerializeField] private StationInterior interior;

        [Header("Tab")]
        [SerializeField] private TMP_Text title;
        [SerializeField] private Button craftTab;
        [SerializeField] private Button upgradeTab;
        [SerializeField] private Button equipTab;
        [SerializeField] private Sprite tabNormal;
        [SerializeField] private Sprite tabSelected;
        [SerializeField] private Button closeButton;

        [Header("Trang Chế tạo")]
        [SerializeField] private GameObject craftPage;
        [SerializeField] private RectTransform rowContainer;
        [SerializeField] private UpgradeRowView rowTemplate;

        [Header("Trang Nâng cấp")]
        [SerializeField] private GameObject upgradePage;
        [SerializeField] private RectTransform upgradeList;
        [SerializeField] private GearListItem upgradeItemTemplate;
        [Tooltip("Khung chi tiết: hình lớn, chỉ số, chi phí, nút Nâng cấp.")]
        [SerializeField] private UpgradeRowView detail;

        [Header("Trang Trang bị")]
        [SerializeField] private GameObject equipPage;
        [SerializeField] private Image gearIcon;
        [SerializeField] private Image gearGlow;
        [SerializeField] private TMP_Text gearName;
        [SerializeField] private TMP_Text gearInfo;
        [Tooltip("Chỉ máy giáp: xem bộ giáp trước / sau trong các bộ đã có.")]
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button wearButton;
        [SerializeField] private TMP_Text wearLabel;
        [Tooltip("Ô gắn vật phẩm đặc biệt. Bấm = tháo.")]
        [SerializeField] private Button slotButton;
        [SerializeField] private Image slotIcon;
        [SerializeField] private TMP_Text slotName;
        [SerializeField] private TMP_Text slotEffect;
        [SerializeField] private RectTransform specialList;
        [SerializeField] private GearListItem specialItemTemplate;

        [Tooltip("Bảng tổng chỉ số nhân vật bên phải (dùng chung với tab Nhân vật ở Hành trang). Rê chuột lên nút để xem trước.")]
        [SerializeField] private CharacterStatsPanel statsPanel;

        [Header("Nguyên liệu")]
        [SerializeField] private TMP_Text materialLabel;
        [SerializeField] private RectTransform materialContainer;
        [SerializeField] private GameObject materialTemplate;

        /// <summary>Một món chọn được ở tab Nâng cấp: súng (cả hai null), giáp hoặc đá.</summary>
        private struct Entry
        {
            public EquipmentConfig.Armor armor;
            public EquipmentConfig.Gem gem;
            public bool Same(Entry other) => armor == other.armor && gem == other.gem;
        }

        private readonly List<UpgradeRowView> rows = new List<UpgradeRowView>();
        private readonly List<GearListItem> upgradeItems = new List<GearListItem>();
        private readonly List<GearListItem> specialItems = new List<GearListItem>();
        private readonly List<Entry> entries = new List<Entry>();
        private readonly List<EquipmentConfig.Armor> ownedArmors = new List<EquipmentConfig.Armor>();
        private readonly List<(ItemConfig item, TMP_Text text)> materials = new List<(ItemConfig, TMP_Text)>();
        private readonly HashSet<ItemConfig> machineItems = new HashSet<ItemConfig>();
        private PlayerEquipment equipment;
        private Inventory inventory;
        private UpgradeMachine machine;
        private Page page;
        private Entry selected;
        private EquipmentConfig.Armor viewedArmor;

        public bool IsOpen { get; private set; }
        private bool IsGun => machine == UpgradeMachine.Gun;
        private GearSlot Slot => IsGun ? GearSlot.Gun : GearSlot.Armor;

        private void Awake()
        {
            root.SetActive(false);
            rowTemplate.gameObject.SetActive(false);
            upgradeItemTemplate.gameObject.SetActive(false);
            specialItemTemplate.gameObject.SetActive(false);
            materialTemplate.SetActive(false);
            craftTab.onClick.AddListener(() => ShowPage(Page.Craft));
            upgradeTab.onClick.AddListener(() => ShowPage(Page.Upgrade));
            equipTab.onClick.AddListener(() => ShowPage(Page.Equip));
            previousButton.onClick.AddListener(() => ViewArmor(-1));
            nextButton.onClick.AddListener(() => ViewArmor(1));
            wearButton.onClick.AddListener(() => { if (viewedArmor != null) equipment.Equip(viewedArmor); });
            slotButton.onClick.AddListener(() => equipment.TryRemoveSpecial(Slot));
            if (closeButton != null) closeButton.onClick.AddListener(Close);
        }

        private void OnEnable() => GameEvents.PauseChanged += OnPauseChanged;

        private void OnDisable()
        {
            GameEvents.PauseChanged -= OnPauseChanged;
            Unsubscribe();
        }

        public void Open(UpgradeMachine target)
        {
            var gm = GameManager.Instance;
            if (IsOpen || gm == null || gm.IsPaused) return;
            if (equipment == null)
            {
                equipment = FindAnyObjectByType<PlayerEquipment>();
                if (equipment == null || equipment.Config == null)
                {
                    GameEvents.RaiseToast("Máy chưa sẵn sàng (thiếu PlayerEquipment)", ToastKind.Warning);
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
            SetMachine(target);
        }

        /// <summary>Chỉ hiện đồ và nguyên liệu thuộc máy đang dùng, bắt đầu ở tab Chế tạo.</summary>
        private void SetMachine(UpgradeMachine target)
        {
            machine = target;
            var config = equipment.Config;
            if (title != null) title.text = IsGun ? "MÁY SÚNG" : "MÁY GIÁP";
            selected = new Entry { armor = IsGun ? null : equipment.EquippedArmor };
            viewedArmor = IsGun ? null : equipment.EquippedArmor;

            machineItems.Clear();
            if (IsGun)
                foreach (var tier in config.gunTiers) AddItems(tier.cost);
            else
                foreach (var armor in config.armors)
                    if (armor != null)
                        foreach (var tier in armor.tiers) AddItems(tier.cost);
            foreach (var gem in config.gems)
            {
                if (gem == null || MachineOf(gem.stat) != machine) continue;
                if (gem.item != null) machineItems.Add(gem.item);
                AddItems(gem.extraCost);
            }
            foreach (var (item, text) in materials)
                if (text != null) text.transform.parent.gameObject.SetActive(machineItems.Contains(item));

            ShowPage(Page.Craft);
        }

        private void AddItems(ItemCost[] cost)
        {
            if (cost == null) return;
            foreach (var c in cost)
                if (c != null && c.item != null) machineItems.Add(c.item);
        }

        private static UpgradeMachine MachineOf(GemStat stat) =>
            stat == GemStat.Damage || stat == GemStat.FireRate ? UpgradeMachine.Gun : UpgradeMachine.Armor;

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
            if (page == Page.Equip && !IsGun) viewedArmor = equipment.EquippedArmor; // luôn bắt đầu từ bộ đang mặc
            craftPage.SetActive(page == Page.Craft);
            upgradePage.SetActive(page == Page.Upgrade);
            equipPage.SetActive(page == Page.Equip);
            craftTab.image.sprite = page == Page.Craft ? tabSelected : tabNormal;
            upgradeTab.image.sprite = page == Page.Upgrade ? tabSelected : tabNormal;
            equipTab.image.sprite = page == Page.Equip ? tabSelected : tabNormal;
            bool showMaterials = page != Page.Equip; // gắn vật phẩm không tốn nguyên liệu
            materialLabel.gameObject.SetActive(showMaterials);
            materialContainer.gameObject.SetActive(showMaterials);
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
            switch (page)
            {
                case Page.Craft: DrawCraft(); break;
                case Page.Upgrade: DrawUpgrade(); break;
                case Page.Equip: DrawEquip(); break;
            }
        }

        private void Upgraded(bool success)
        {
            if (success && interior != null && interior.Config != null) interior.PlaySound(interior.Config.upgradeSound);
        }

        /// <summary>Đủ count bản sao của template trong list, thừa thì ẩn.</summary>
        private static void Ensure<T>(List<T> list, T template, RectTransform container, int count) where T : Component
        {
            while (list.Count < count)
            {
                var copy = Instantiate(template, container);
                copy.name = $"{template.name.Replace("Template", "")}_{list.Count}";
                list.Add(copy);
            }
            for (int i = 0; i < list.Count; i++) list[i].gameObject.SetActive(i < count);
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

        // ------------------------------------------------------------ tab 1: chế tạo

        private void DrawCraft()
        {
            var config = equipment.Config;
            if (IsGun)
            {
                // Hiện chỉ có một khẩu, có sẵn từ đầu. Thêm súng mới thì thêm dòng ở đây.
                Ensure(rows, rowTemplate, rowContainer, 1);
                CraftGun(rows[0], config);
                return;
            }
            Ensure(rows, rowTemplate, rowContainer, config.armors.Length);
            for (int i = 0; i < config.armors.Length; i++) CraftArmor(rows[i], config.armors[i]);
        }

        private const string OwnedBadge = "<color=#7CF29A>ĐÃ CÓ</color>";
        private const string MissingBadge = "<color=#A0AAB8>CHƯA CHẾ TẠO</color>";

        private void CraftGun(UpgradeRowView row, EquipmentConfig config)
        {
            row.Bind(null, null);
            row.SetHover(null, null, ClearPreview);
            row.ShowHeader(GunIcon(config), GunAccent, config.gunDisplayName, OwnedBadge, "Bậc", equipment.GunTier, config.gunTiers.Length);
            row.ShowBody(GunEffect(config.GetGunTier(equipment.GunTier)), config.gunDescription, null);
            row.ShowStats(GunStats(config, equipment.GunTier, true));
            row.ShowButtons("Đã có", false, null, false);
        }

        private void CraftArmor(UpgradeRowView row, EquipmentConfig.Armor armor)
        {
            int tier = equipment.ArmorTier(armor);
            bool owned = tier > 0;
            row.Bind(owned ? null : () => Upgraded(equipment.TryUpgradeArmor(armor)), null);
            row.SetHover(owned ? null : Preview(new GearPreview { title = $"{armor.displayName} bậc 1", armor = armor, armorTier = 1 }), null, ClearPreview);
            row.ShowHeader(armor.icon, armor.accent, armor.displayName, owned ? OwnedBadge : MissingBadge, "Bậc", tier, armor.MaxTier);
            var costs = owned ? null : Costs(armor.tiers[0].cost);
            row.ShowBody(ArmorEffect(armor.Tier(Mathf.Max(1, tier))), armor.description, costs);
            row.ShowStats(ArmorStats(armor, tier, owned));
            row.ShowButtons(owned ? "Đã có" : "Chế tạo", !owned && Affordable(costs), null, false);
        }

        // ------------------------------------------------------------ tab 2: nâng cấp

        private void DrawUpgrade()
        {
            var config = equipment.Config;
            entries.Clear();
            if (IsGun) entries.Add(new Entry());
            else
                foreach (var a in config.armors)
                    if (a != null && equipment.ArmorTier(a) > 0) entries.Add(new Entry { armor = a });
            foreach (var g in config.gems)
                if (g != null && MachineOf(g.stat) == machine) entries.Add(new Entry { gem = g });
            if (!entries.Exists(e => e.Same(selected))) selected = entries[0];

            Ensure(upgradeItems, upgradeItemTemplate, upgradeList, entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                bool on = entry.Same(selected);
                upgradeItems[i].Bind(() => { selected = entry; Refresh(); }, null, null);
                if (entry.gem != null)
                    upgradeItems[i].Show(entry.gem.item != null ? entry.gem.item.icon : null, GemAccent(entry.gem), entry.gem.displayName,
                        $"Cấp {equipment.GemLevel(entry.gem.stat)}/{entry.gem.MaxLevel}", "", on, false);
                else if (entry.armor != null)
                    upgradeItems[i].Show(entry.armor.icon, entry.armor.accent, entry.armor.displayName,
                        $"Bậc {equipment.ArmorTier(entry.armor)}/{entry.armor.MaxTier}", "", on, false);
                else
                    upgradeItems[i].Show(GunIcon(config), GunAccent, config.gunDisplayName,
                        $"Bậc {equipment.GunTier}/{config.gunTiers.Length}", "", on, false);
            }

            if (selected.gem != null) ShowGem(detail, selected.gem);
            else if (selected.armor != null) ShowArmor(detail, selected.armor);
            else ShowGun(detail, config);
        }

        private void ShowArmor(UpgradeRowView row, EquipmentConfig.Armor armor)
        {
            int tier = equipment.ArmorTier(armor);
            bool max = tier >= armor.MaxTier;
            row.Bind(() => Upgraded(equipment.TryUpgradeArmor(armor)), null);
            row.SetHover(max ? null : Preview(new GearPreview { title = $"{armor.displayName} bậc {tier + 1}", armor = armor, armorTier = tier + 1 }),
                null, ClearPreview);
            row.ShowHeader(armor.icon, armor.accent, armor.displayName,
                armor.id == equipment.EquippedArmorId ? "<color=#7CF29A>ĐANG MẶC</color>" : "", "Bậc", tier, armor.MaxTier);
            string effect = max ? ArmorEffect(armor.Tier(tier)) : $"{ArmorEffect(armor.Tier(tier))}{Next}{ArmorEffect(armor.Tier(tier + 1))}";
            var costs = max ? null : Costs(armor.tiers[tier].cost);
            row.ShowBody(effect, armor.description, costs);
            row.ShowStats(ArmorStats(armor, tier, max));
            row.ShowButtons(max ? "Tối đa" : "Nâng cấp", !max && Affordable(costs), null, false);
        }

        private static readonly Color GunAccent = new Color(0.45f, 0.85f, 1f);

        /// <summary>Hình súng đúng bậc đang có.</summary>
        private Sprite GunIcon(EquipmentConfig config)
        {
            var current = config.GetGunTier(equipment.GunTier);
            return current != null && current.icon != null ? current.icon : config.gunIcon;
        }

        private static Color GemAccent(EquipmentConfig.Gem gem) => gem.item != null ? gem.item.accentColor : Color.white;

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
            row.ShowButtons(max ? "Tối đa" : "Nâng cấp", !max && Affordable(costs), null, false);
        }

        // ------------------------------------------------------------ tab 3: trang bị

        private void ViewArmor(int step)
        {
            int i = ownedArmors.IndexOf(viewedArmor);
            if (ownedArmors.Count == 0) return;
            viewedArmor = ownedArmors[(Mathf.Max(0, i) + step + ownedArmors.Count) % ownedArmors.Count];
            Refresh();
        }

        private void DrawEquip()
        {
            var config = equipment.Config;
            Color accent;
            if (IsGun)
            {
                accent = GunAccent;
                gearIcon.sprite = GunIcon(config);
                gearName.text = config.gunDisplayName;
                gearInfo.text = $"Bậc {equipment.GunTier}/{config.gunTiers.Length}";
            }
            else
            {
                ownedArmors.Clear();
                foreach (var a in config.armors)
                    if (a != null && equipment.ArmorTier(a) > 0) ownedArmors.Add(a);
                if (!ownedArmors.Contains(viewedArmor)) viewedArmor = equipment.EquippedArmor;
                bool worn = viewedArmor.id == equipment.EquippedArmorId;
                accent = viewedArmor.accent;
                gearIcon.sprite = viewedArmor.icon;
                gearName.text = viewedArmor.displayName;
                gearInfo.text = $"Bậc {equipment.ArmorTier(viewedArmor)}/{viewedArmor.MaxTier}";
                wearLabel.text = worn ? "Đang mặc" : "Mặc";
                wearButton.interactable = !worn;
            }
            gearIcon.enabled = gearIcon.sprite != null;
            accent.a = 0.55f;
            gearGlow.color = accent;
            wearButton.gameObject.SetActive(!IsGun);
            previousButton.gameObject.SetActive(!IsGun && ownedArmors.Count > 1);
            nextButton.gameObject.SetActive(!IsGun && ownedArmors.Count > 1);

            var equipped = equipment.EquippedSpecial(Slot);
            slotIcon.enabled = equipped != null;
            if (equipped != null) slotIcon.sprite = equipped.item.icon;
            slotName.text = equipped != null ? equipped.item.displayName : "Ô trống";
            slotEffect.text = equipped != null ? $"{equipped.Effect()}\n<color=#A0AAB8>Bấm vào ô để tháo</color>"
                : "<color=#A0AAB8>Chọn một vật phẩm bên phải để gắn</color>";

            int n = 0;
            foreach (var s in config.specials)
                if (s != null && s.item != null && s.slot == Slot) n++;
            Ensure(specialItems, specialItemTemplate, specialList, n);
            int row = 0;
            foreach (var s in config.specials)
            {
                if (s == null || s.item == null || s.slot != Slot) continue;
                var special = s;
                bool on = special == equipped;
                int owned = equipment.Owned(special.item);
                var view = specialItems[row++];
                view.Bind(() => { if (on) equipment.TryRemoveSpecial(special.slot); else Upgraded(equipment.TryEquipSpecial(special)); },
                    on ? null : Preview(new GearPreview { title = $"Gắn {special.item.displayName}", hasSpecial = true, specialSlot = special.slot, special = special }),
                    ClearPreview);
                view.Show(special.item.icon, special.item.accentColor, special.item.displayName,
                    $"<color=#FFD95A>{special.Effect()}</color>\n<color=#A0AAB8>Rơi từ: {special.source}</color>",
                    on ? "<color=#7CF29A>Đang gắn</color>" : owned > 0 ? $"Có {owned}" : "<color=#A0AAB8>Chưa có</color>", on, !on && owned == 0);
            }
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
    }
}
