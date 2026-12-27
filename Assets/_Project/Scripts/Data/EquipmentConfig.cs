using System;
using UnityEngine;

namespace Invasion.Data
{
    /// <summary>Một khoản chi phí: count vật phẩm item.</summary>
    [Serializable]
    public class ItemCost
    {
        public ItemConfig item;
        [Min(1)] public int count = 1;
    }

    /// <summary>Dòng chỉ số đá đột biến nâng (MEC-07): xanh dương = oxy, xanh lá = bứt tốc, đỏ = sát thương súng, vàng = tốc bắn.</summary>
    public enum GemStat { Oxygen, Dash, Damage, FireRate }

    /// <summary>Hai ô trang bị vật phẩm đặc biệt: một của súng, một của giáp (dùng chung cho mọi bộ giáp).</summary>
    public enum GearSlot { Gun, Armor }

    /// <summary>
    /// MEC-08 / UI-BASE-01: toàn bộ nâng cấp trang bị ở máy nâng cấp trong trạm.
    /// Giáp: 3 loại, mỗi loại vài bậc; bậc 1 = mở khóa. Súng: bậc 1/2/3 = 1/2/3 tia. Đá: 4 dòng chỉ số, nâng bằng đá cùng màu.
    /// Mọi số cân bằng nằm ở asset Data/EquipmentConfig.asset (menu Invasion/B/7 tạo lần đầu, không ghi đè số đã chỉnh).
    /// </summary>
    [CreateAssetMenu(menuName = "Invasion/Equipment Config", fileName = "EquipmentConfig")]
    public class EquipmentConfig : ScriptableObject
    {
        [Serializable]
        public class ArmorTier
        {
            [Tooltip("Chi phí lên bậc này. Bậc 1 = chi phí mở khóa (để trống = có sẵn từ đầu).")]
            public ItemCost[] cost = new ItemCost[0];
            [Tooltip("Oxy tối đa cộng thêm (bình cơ bản 100).")]
            public float bonusOxygen;
            [Tooltip("Máu tối đa cộng thêm (máu cơ bản 100).")]
            public float bonusHealth;
            [Tooltip("Hệ số thời gian hồi dash. 1 = gốc, 0.8 = hồi nhanh hơn 20%.")]
            public float dashCooldownMultiplier = 1f;
            [Tooltip("Hệ số tốc bơi. 1 = gốc.")]
            public float speedMultiplier = 1f;
        }

        [Serializable]
        public class Armor
        {
            [Tooltip("Id ghi vào bản lưu, đừng đổi sau khi đã phát hành.")]
            public string id;
            public string displayName;
            [TextArea(2, 4)] public string description;
            public Sprite icon;
            [Tooltip("Màu nhấn trên giao diện.")]
            public Color accent = Color.white;
            [Tooltip("Ngoại hình khi mặc (frame bơi + đi bộ). Để trống = hình giáp cơ bản. Menu Invasion/B/8 tự gán.")]
            public SpriteSwapSet look;
            [Tooltip("Mũ trong đồng hồ máu HUD khi mặc giáp này. Để trống = hud_helmet gốc. Menu Invasion/B/8 tự gán.")]
            public Sprite hudPortrait;
            public ArmorTier[] tiers = new ArmorTier[0];

            public int MaxTier => tiers.Length;
            public ArmorTier Tier(int tier) => tier >= 1 && tier <= tiers.Length ? tiers[tier - 1] : null;
        }

        [Serializable]
        public class GunTier
        {
            [Tooltip("Chi phí lên bậc này (bậc 1 có sẵn).")]
            public ItemCost[] cost = new ItemCost[0];
            [Tooltip("Hình súng ở bậc này (cùng pivot với súng gốc). Để trống = hình súng gốc. Menu Invasion/B/8 tự gán.")]
            public Sprite sprite;
            [Tooltip("Icon ở máy nâng cấp khi súng đang ở bậc này. Để trống = gunIcon. Menu Invasion/B/8 tự gán.")]
            public Sprite icon;
            [Tooltip("Hình viên đạn ở bậc này (màu theo đèn súng). Để trống = projectileSprite của WeaponConfig.")]
            public Sprite projectileSprite;
            [Tooltip("Hình tia nổ khi trúng ở bậc này. Để trống = impactSprite của WeaponConfig.")]
            public Sprite impactSprite;
            [Tooltip("Hình chớp đầu nòng ở bậc này. Để trống = muzzleFlash của HandPoseSet.")]
            public Sprite muzzleFlash;
            [Min(1)] public int beams = 1;
            [Tooltip("Góc giữa hai tia cạnh nhau (độ).")]
            public float spreadAngle = 10f;
            [Tooltip("Sát thương mỗi tia so với súng gốc (nhiều tia thì mỗi tia yếu hơn chút).")]
            public float damagePerBeam = 1f;
        }

        [Serializable]
        public class Gem
        {
            public GemStat stat;
            public string displayName;
            [TextArea(2, 4)] public string description;
            [Tooltip("Đá dùng để nâng dòng này.")]
            public ItemConfig item;
            [Tooltip("Số đá cần cho từng cấp: phần tử 0 = lên cấp 1. Số phần tử = cấp tối đa.")]
            public int[] costPerLevel = { 1, 2, 3, 4, 5 };
            [Tooltip("Lượng tăng mỗi cấp. Oxy: + oxy tối đa. Dash: − tỉ lệ hồi dash. Sát thương / tốc bắn: + tỉ lệ.")]
            public float perLevel;
            [Tooltip("Chuỗi hiệu ứng, {0} = tổng lượng tăng. Vd \"+{0:0} oxy tối đa\", \"+{0:P0} sát thương\".")]
            public string effectFormat = "+{0}";
            [Tooltip("Kim loại phải trả thêm cho từng cấp (để trống = chỉ cần đá).")]
            public ItemCost[] extraCost = new ItemCost[0];

            public int MaxLevel => costPerLevel != null ? costPerLevel.Length : 0;
            public string Effect(int level) => string.Format(effectFormat, perLevel * level);
        }

        /// <summary>Vật phẩm đặc biệt: gắn vào ô trang bị thì có tác dụng, tháo ra trả về túi. Mỗi ô chỉ gắn một món.</summary>
        [Serializable]
        public class Special
        {
            public ItemConfig item;
            public GearSlot slot;
            [Tooltip("Chỗ rơi, hiện cho người chơi khi chưa có. Vd \"Cua cam\".")]
            public string source;
            [Tooltip("+ tỉ lệ sát thương súng (0.2 = +20%).")]
            public float damage;
            [Tooltip("+ tỉ lệ tốc độ bắn.")]
            public float fireRate;
            [Tooltip("+ oxy tối đa.")]
            public float oxygen;
            [Tooltip("+ máu tối đa.")]
            public float health;
            [Tooltip("− tỉ lệ thời gian hồi dash (0.15 = −15%).")]
            public float dash;
            [Tooltip("+ tỉ lệ tốc bơi.")]
            public float speed;

            public string Effect()
            {
                var parts = new System.Collections.Generic.List<string>();
                if (damage > 0f) parts.Add($"+{damage:0%} sát thương");
                if (fireRate > 0f) parts.Add($"+{fireRate:0%} tốc độ bắn");
                if (oxygen > 0f) parts.Add($"+{oxygen:0} oxy tối đa");
                if (health > 0f) parts.Add($"+{health:0} máu tối đa");
                if (dash > 0f) parts.Add($"−{dash:0%} hồi dash");
                if (speed > 0f) parts.Add($"+{speed:0%} tốc bơi");
                return string.Join(" · ", parts);
            }
        }

        [Header("Giáp (MEC-08)")]
        public Armor[] armors = new Armor[0];
        [Tooltip("Id giáp mặc lúc bắt đầu (bậc 1 miễn phí).")]
        public string startingArmor = "armor_basic";

        [Header("Súng nhiều tia")]
        public string gunDisplayName = "Súng tia";
        [TextArea(2, 4)] public string gunDescription;
        public Sprite gunIcon;
        public GunTier[] gunTiers = new GunTier[0];

        [Header("Đá đột biến (MEC-07)")]
        public Gem[] gems = new Gem[0];

        [Header("Vật phẩm đặc biệt (ô trang bị)")]
        public Special[] specials = new Special[0];

        [Header("Giới hạn")]
        [Tooltip("Thời gian hồi dash không xuống dưới tỉ lệ này dù cộng kỹ năng + giáp + đá.")]
        [Range(0.1f, 1f)] public float minDashCooldownMultiplier = 0.35f;
        [Tooltip("Thời gian giữa hai phát bắn không xuống dưới tỉ lệ này.")]
        [Range(0.1f, 1f)] public float minFireCooldownMultiplier = 0.4f;

        public Armor GetArmor(string id)
        {
            foreach (var a in armors) if (a != null && a.id == id) return a;
            return null;
        }

        public Gem GetGem(GemStat stat)
        {
            foreach (var g in gems) if (g != null && g.stat == stat) return g;
            return null;
        }

        public Special GetSpecial(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            foreach (var s in specials) if (s != null && s.item != null && s.item.id == itemId) return s;
            return null;
        }

        public GunTier GetGunTier(int tier) => tier >= 1 && tier <= gunTiers.Length ? gunTiers[tier - 1] : null;
    }
}
