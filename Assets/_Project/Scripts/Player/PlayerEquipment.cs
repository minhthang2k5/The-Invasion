using System;
using System.Collections.Generic;
using System.Text;
using Invasion.Core;
using Invasion.Data;
using UnityEngine;

namespace Invasion.Player
{
    /// <summary>
    /// MEC-07 / MEC-08: trang bị của người chơi: giáp đang mặc, bậc từng giáp, bậc súng (số tia), cấp 4 dòng đá,
    /// vật phẩm đặc biệt đang gắn (một ô của súng, một ô của giáp).
    /// Chỉ nâng cấp/đổi giáp được bên trong trạm (máy nâng cấp). Thiếu vật phẩm → toast lý do, không trừ gì (GDD 9.6).
    /// Vật phẩm lấy từ túi trước, thiếu thì lấy thêm trong kho trạm (StationStorage).
    /// Lưu trong GameProgress.Data.gear ("armor:&lt;id&gt;", "gun", "gem:&lt;stat&gt;"), equippedArmor, gunSpecial và armorSpecial.
    /// </summary>
    [RequireComponent(typeof(Inventory))]
    public class PlayerEquipment : MonoBehaviour
    {
        [SerializeField] private EquipmentConfig config;

        private Inventory inventory;
        private PlayerMovement movement;
        private PlayerOxygen oxygen;
        private PlayerHealth health;
        private PlayerCombat combat;

        /// <summary>Bậc, giáp đang mặc hoặc chỉ số thay đổi (UI vẽ lại).</summary>
        public event Action Changed;

        public EquipmentConfig Config => config;
        /// <summary>Sát thương một viên của súng đang cầm (WeaponConfig.damage), chưa nhân nâng cấp. 0 = chưa có súng.</summary>
        public float GunBaseDamage => combat != null && combat.Gun != null ? combat.Gun.damage : 0f;
        /// <summary>Hệ số sát thương từ đá đỏ + vật phẩm đặc biệt (1 = không có gì).</summary>
        public float GunDamageMultiplier => 1f + GemTotal(GemStat.Damage) + (EquippedSpecial(GearSlot.Gun)?.damage ?? 0f);
        /// <summary>true khi đang đứng bên trong trạm (StationInterior bật/tắt).</summary>
        public bool InStation { get; set; }
        /// <summary>Kho trạm đang mở (để trả chi phí từ kho). Null khi ở ngoài.</summary>
        public ItemContainer Storage { get; set; }

        public string EquippedArmorId
        {
            get
            {
                string id = GameProgress.Data.equippedArmor;
                return string.IsNullOrEmpty(id) && config != null ? config.startingArmor : id;
            }
        }

        public EquipmentConfig.Armor EquippedArmor => config != null ? config.GetArmor(EquippedArmorId) : null;

        private void Awake()
        {
            inventory = GetComponent<Inventory>();
            movement = GetComponent<PlayerMovement>();
            oxygen = GetComponent<PlayerOxygen>();
            health = GetComponent<PlayerHealth>();
            combat = GetComponent<PlayerCombat>();
        }

        private void Start()
        {
            // Start: GameManager đã nạp bản lưu trong Awake.
            if (config == null)
            {
                Debug.LogWarning("[PlayerEquipment] Chưa gán EquipmentConfig – chạy menu Invasion/B/7.");
                enabled = false;
                return;
            }
            Refresh();
            if (oxygen != null && oxygen.InSafeZone) oxygen.Refill();
        }

        // ------------------------------------------------------------ bậc đã nâng

        private static string ArmorKey(string id) => "armor:" + id;
        private const string GunKey = "gun";
        private static string GemKey(GemStat stat) => "gem:" + stat;

        private static int GetLevel(string key)
        {
            foreach (var g in GameProgress.Data.gear)
                if (g != null && g.id == key) return g.level;
            return 0;
        }

        private static void SetLevel(string key, int level)
        {
            var list = GameProgress.Data.gear;
            foreach (var g in list)
                if (g != null && g.id == key) { g.level = level; return; }
            list.Add(new GearLevel { id = key, level = level });
        }

        /// <summary>Bậc giáp: 0 = chưa mở khóa. Giáp khởi đầu và giáp có bậc 1 miễn phí luôn ít nhất bậc 1.</summary>
        public int ArmorTier(EquipmentConfig.Armor armor)
        {
            if (armor == null) return 0;
            int level = GetLevel(ArmorKey(armor.id));
            bool free = armor.id == config.startingArmor || (armor.tiers.Length > 0 && IsFree(armor.tiers[0].cost));
            return Mathf.Clamp(Mathf.Max(level, free ? 1 : 0), 0, armor.MaxTier);
        }

        /// <summary>Bậc súng 1..N (bậc 1 có sẵn).</summary>
        public int GunTier => config.gunTiers.Length == 0 ? 0 : Mathf.Clamp(Mathf.Max(1, GetLevel(GunKey)), 1, config.gunTiers.Length);

        public int GemLevel(GemStat stat)
        {
            var gem = config.GetGem(stat);
            return gem == null ? 0 : Mathf.Clamp(GetLevel(GemKey(stat)), 0, gem.MaxLevel);
        }

        // ------------------------------------------------------------ chi phí

        private static bool IsFree(ItemCost[] cost)
        {
            if (cost == null) return true;
            foreach (var c in cost) if (c != null && c.item != null && c.count > 0) return false;
            return true;
        }

        /// <summary>Tổng số vật phẩm đang có (túi + kho trạm nếu đang mở).</summary>
        public int Owned(ItemConfig item)
        {
            if (item == null) return 0;
            return inventory.Count(item.id) + (Storage != null ? Storage.Count(item.id) : 0);
        }

        /// <summary>Chi phí lên cấp kế của đá: số đá + kim loại kèm theo.</summary>
        public List<ItemCost> GemCost(EquipmentConfig.Gem gem, int nextLevel)
        {
            var list = new List<ItemCost>();
            if (gem == null || nextLevel < 1 || nextLevel > gem.MaxLevel) return list;
            if (gem.item != null) list.Add(new ItemCost { item = gem.item, count = gem.costPerLevel[nextLevel - 1] });
            if (gem.extraCost != null)
                foreach (var c in gem.extraCost)
                    if (c != null && c.item != null && c.count > 0)
                        list.Add(new ItemCost { item = c.item, count = c.count * nextLevel });
            return list;
        }

        public bool CanAfford(IEnumerable<ItemCost> cost)
        {
            if (cost == null) return true;
            foreach (var c in Merge(cost))
                if (Owned(c.item) < c.count) return false;
            return true;
        }

        // Gộp các dòng cùng vật phẩm (phòng khi asset ghi trùng).
        private static List<ItemCost> Merge(IEnumerable<ItemCost> cost)
        {
            var merged = new List<ItemCost>();
            foreach (var c in cost)
            {
                if (c == null || c.item == null || c.count <= 0) continue;
                var same = merged.Find(m => m.item == c.item);
                if (same != null) same.count += c.count;
                else merged.Add(new ItemCost { item = c.item, count = c.count });
            }
            return merged;
        }

        private string MissingText(IEnumerable<ItemCost> cost)
        {
            var sb = new StringBuilder("Thiếu ");
            bool first = true;
            foreach (var c in Merge(cost))
            {
                int lack = c.count - Owned(c.item);
                if (lack <= 0) continue;
                if (!first) sb.Append(", ");
                sb.Append(lack).Append(' ').Append(c.item.displayName);
                first = false;
            }
            return sb.ToString();
        }

        // Trừ từ túi trước, thiếu thì trừ trong kho. Gọi sau khi CanAfford đã đúng.
        private void Pay(IEnumerable<ItemCost> cost)
        {
            foreach (var c in Merge(cost))
            {
                int fromBag = Mathf.Min(c.count, inventory.Count(c.item.id));
                if (fromBag > 0) inventory.Remove(c.item.id, fromBag);
                int rest = c.count - fromBag;
                if (rest > 0 && Storage != null) Storage.Remove(c.item.id, rest);
            }
        }

        /// <summary>Kiểm tra chung: trong trạm và đủ vật phẩm. Không được thì báo lý do.</summary>
        private bool CheckAndPay(IEnumerable<ItemCost> cost)
        {
            string reason = !InStation ? "Chỉ nâng cấp được bên trong trạm"
                : !CanAfford(cost) ? MissingText(cost)
                : null;
            if (reason != null)
            {
                GameEvents.RaiseToast(reason, ToastKind.Warning);
                return false;
            }
            Pay(cost);
            return true;
        }

        // ------------------------------------------------------------ hành động

        /// <summary>Mở khóa (bậc 0 → 1) hoặc nâng bậc giáp.</summary>
        public bool TryUpgradeArmor(EquipmentConfig.Armor armor)
        {
            if (armor == null) return false;
            int tier = ArmorTier(armor);
            if (tier >= armor.MaxTier)
            {
                GameEvents.RaiseToast($"{armor.displayName} đã đạt bậc tối đa", ToastKind.Warning);
                return false;
            }
            if (!CheckAndPay(armor.tiers[tier].cost)) return false;
            SetLevel(ArmorKey(armor.id), tier + 1);
            GameEvents.RaiseToast(tier == 0 ? $"Đã mở khóa {armor.displayName}" : $"{armor.displayName} lên bậc {tier + 1}", ToastKind.Success);
            if (tier == 0) Equip(armor, silent: true); // vừa chế xong thì mặc luôn
            Refresh();
            return true;
        }

        public bool Equip(EquipmentConfig.Armor armor, bool silent = false)
        {
            if (armor == null) return false;
            string reason = ArmorTier(armor) == 0 ? $"Chưa mở khóa {armor.displayName}"
                : !InStation ? "Chỉ thay giáp được bên trong trạm"
                : null;
            if (reason != null)
            {
                GameEvents.RaiseToast(reason, ToastKind.Warning);
                return false;
            }
            if (armor.id == EquippedArmorId) return true;
            GameProgress.Data.equippedArmor = armor.id;
            if (!silent) GameEvents.RaiseToast($"Đã mặc {armor.displayName}", ToastKind.Success);
            Refresh();
            return true;
        }

        public bool TryUpgradeGun()
        {
            int tier = GunTier;
            if (tier >= config.gunTiers.Length)
            {
                GameEvents.RaiseToast($"{config.gunDisplayName} đã đạt bậc tối đa", ToastKind.Warning);
                return false;
            }
            if (!CheckAndPay(config.gunTiers[tier].cost)) return false;
            SetLevel(GunKey, tier + 1);
            GameEvents.RaiseToast($"{config.gunDisplayName} lên bậc {tier + 1}: bắn {config.gunTiers[tier].beams} tia", ToastKind.Success);
            Refresh();
            return true;
        }

        public bool TryUpgradeGem(GemStat stat)
        {
            var gem = config.GetGem(stat);
            if (gem == null) return false;
            int level = GemLevel(stat);
            if (level >= gem.MaxLevel)
            {
                GameEvents.RaiseToast($"{gem.displayName} đã đạt cấp tối đa", ToastKind.Warning);
                return false;
            }
            if (!CheckAndPay(GemCost(gem, level + 1))) return false;
            SetLevel(GemKey(stat), level + 1);
            GameEvents.RaiseToast($"{gem.displayName} lên cấp {level + 1}: {gem.Effect(level + 1)}", ToastKind.Success);
            Refresh();
            return true;
        }

        // ------------------------------------------------------------ ô vật phẩm đặc biệt

        /// <summary>Vật phẩm đang gắn trong ô, null = ô trống.</summary>
        public EquipmentConfig.Special EquippedSpecial(GearSlot slot) => config == null ? null
            : config.GetSpecial(slot == GearSlot.Gun ? GameProgress.Data.gunSpecial : GameProgress.Data.armorSpecial);

        private static void SetSpecial(GearSlot slot, string itemId)
        {
            if (slot == GearSlot.Gun) GameProgress.Data.gunSpecial = itemId;
            else GameProgress.Data.armorSpecial = itemId;
        }

        /// <summary>Gắn vật phẩm (lấy 1 từ túi, hết thì từ hòm). Món đang gắn trả về túi, túi đầy thì về hòm.</summary>
        public bool TryEquipSpecial(EquipmentConfig.Special special)
        {
            if (special == null || special.item == null) return false;
            var old = EquippedSpecial(special.slot);
            if (old == special) return true;
            string reason = !InStation ? "Chỉ thay trang bị được bên trong trạm"
                : Owned(special.item) <= 0 ? $"Chưa có {special.item.displayName}" + (string.IsNullOrEmpty(special.source) ? "" : $" (rơi từ: {special.source})")
                : null;
            if (reason != null)
            {
                GameEvents.RaiseToast(reason, ToastKind.Warning);
                return false;
            }
            bool fromBag = inventory.Remove(special.item.id, 1);
            if (!fromBag) Storage.Remove(special.item.id, 1);
            if (old != null && !GiveBack(old.item))
            {
                // Không còn chỗ cho món cũ: để lại món mới vào đúng chỗ vừa lấy, không mất gì.
                if (fromBag) inventory.TryAdd(special.item, 1);
                else Storage.TryAdd(special.item, 1);
                GameEvents.RaiseToast("Túi và hòm đều đầy, không tháo được món đang gắn", ToastKind.Warning);
                return false;
            }
            SetSpecial(special.slot, special.item.id);
            GameEvents.RaiseToast($"Đã gắn {special.item.displayName}: {special.Effect()}", ToastKind.Success);
            Refresh();
            return true;
        }

        /// <summary>Tháo vật phẩm trong ô, trả về túi (túi đầy thì về hòm).</summary>
        public bool TryRemoveSpecial(GearSlot slot)
        {
            var old = EquippedSpecial(slot);
            if (old == null) return false;
            string reason = !InStation ? "Chỉ thay trang bị được bên trong trạm"
                : !GiveBack(old.item) ? "Túi và hòm đều đầy, không tháo được"
                : null;
            if (reason != null)
            {
                GameEvents.RaiseToast(reason, ToastKind.Warning);
                return false;
            }
            SetSpecial(slot, null);
            GameEvents.RaiseToast($"Đã tháo {old.item.displayName}", ToastKind.Success);
            Refresh();
            return true;
        }

        private bool GiveBack(ItemConfig item) => inventory.TryAdd(item, 1) || (Storage != null && Storage.TryAdd(item, 1));

        // ------------------------------------------------------------ chỉ số

        /// <summary>Đọc lại bản lưu và áp chỉ số vào Player (sau khi tải game / nâng cấp).</summary>
        public void Refresh()
        {
            if (config == null) return;
            ApplyStats();
            Changed?.Invoke();
        }

        private float GemTotal(GemStat stat)
        {
            var gem = config.GetGem(stat);
            return gem == null ? 0f : gem.perLevel * GemLevel(stat);
        }

        private void ApplyStats()
        {
            var armor = EquippedArmor;
            var tier = armor != null ? armor.Tier(Mathf.Max(1, ArmorTier(armor))) : null;
            float armorOxygen = tier != null ? tier.bonusOxygen : 0f;
            float armorHealth = tier != null ? tier.bonusHealth : 0f;
            float armorDash = tier != null ? tier.dashCooldownMultiplier : 1f;
            float armorSpeed = tier != null ? tier.speedMultiplier : 1f;

            var gunItem = EquippedSpecial(GearSlot.Gun);
            var armorItem = EquippedSpecial(GearSlot.Armor);
            float Extra(System.Func<EquipmentConfig.Special, float> pick) => (gunItem != null ? pick(gunItem) : 0f) + (armorItem != null ? pick(armorItem) : 0f);

            if (movement != null)
            {
                movement.GearSpeedMultiplier = armorSpeed * (1f + Extra(s => s.speed));
                movement.GearDashCooldownMultiplier = armorDash * Mathf.Max(0f, 1f - GemTotal(GemStat.Dash)) * Mathf.Max(0f, 1f - Extra(s => s.dash));
                movement.MinDashCooldownMultiplier = config.minDashCooldownMultiplier;
            }
            if (oxygen != null) oxygen.GearBonusOxygen = armorOxygen + GemTotal(GemStat.Oxygen) + Extra(s => s.oxygen);
            if (health != null)
            {
                float before = health.Max;
                health.BonusMaxHealth = armorHealth + Extra(s => s.health);
                float gained = health.Max - before;
                if (gained > 0f) health.Heal(gained); // máu tối đa tăng thì phần tăng thêm đầy luôn
                else if (health.Current > health.Max) health.Heal(0f);
            }
            if (combat != null)
            {
                combat.DamageMultiplier = 1f + GemTotal(GemStat.Damage) + Extra(s => s.damage);
                combat.FireCooldownMultiplier = Mathf.Max(config.minFireCooldownMultiplier, 1f / (1f + GemTotal(GemStat.FireRate) + Extra(s => s.fireRate)));
                var gun = config.GetGunTier(GunTier);
                combat.Beams = gun != null ? gun.beams : 1;
                combat.BeamSpread = gun != null ? gun.spreadAngle : 0f;
                combat.BeamDamage = gun != null ? gun.damagePerBeam : 1f;
                combat.ProjectileOverride = gun != null ? gun.projectileSprite : null;
                combat.ImpactOverride = gun != null ? gun.impactSprite : null;
                combat.MuzzleFlashOverride = gun != null ? gun.muzzleFlash : null;
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Debug: xóa mọi nâng cấp trang bị, về giáp khởi đầu.</summary>
        public void DebugReset()
        {
            GameProgress.Data.gear.Clear();
            GameProgress.Data.equippedArmor = null;
            GameProgress.Data.gunSpecial = null;
            GameProgress.Data.armorSpecial = null;
            Refresh();
        }
#endif
    }
}
