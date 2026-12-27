using System.Collections.Generic;
using System.Text;
using Invasion.Data;
using UnityEngine;

namespace Invasion.Player
{
    /// <summary>Trang bị giả định để xem trước (rê chuột lên nút ở máy nâng cấp). Trường để trống = giữ như đang có.</summary>
    public struct GearPreview
    {
        public string title;              // vd "Giáp thiên dash bậc 3"
        public EquipmentConfig.Armor armor;
        public int armorTier;             // dùng khi armor != null
        public int gunTier;               // > 0 = đổi bậc súng
        public bool hasGem;
        public GemStat gem;
        public int gemLevel;
        public bool hasSpecial;           // true = thay món trong ô specialSlot bằng special (null = tháo ra)
        public GearSlot specialSlot;
        public EquipmentConfig.Special special;
    }

    /// <summary>Một dòng tổng chỉ số: giá trị đang có, giá trị xem trước, độ dài thanh và phần góp của từng nguồn.</summary>
    public struct CharacterStat
    {
        public string label;
        public float value;          // số hiện (đơn vị theo format)
        public float previewValue;   // bằng value nếu không xem trước
        public float bar;            // độ dài thanh 0..1 cho giá trị đang có (càng dài càng tốt)
        public float previewBar;
        public string format;        // vd "{0:0}", "{0:0.00} giây"
        public string breakdown;     // vd "gốc 100 · giáp +50 · đá +40"
        public bool lowerIsBetter;   // hồi dash, mất máu khi hết oxy
    }

    /// <summary>
    /// MEC-08: tổng chỉ số nhân vật = gốc (PlayerConfig/OxygenConfig/WeaponConfig) + kỹ năng XP + giáp + đá + vật phẩm đặc biệt, tính đúng như lúc áp vào
    /// PlayerMovement/PlayerOxygen/PlayerHealth/PlayerCombat. Thanh đo theo mức tốt nhất có thể đạt (kỹ năng tối đa, giáp tốt nhất, đá đầy).
    /// Dùng chung cho tab Nhân vật (Hành trang) và cột chỉ số ở máy nâng cấp.
    /// </summary>
    public static class CharacterStats
    {
        private static readonly List<CharacterStat> Result = new List<CharacterStat>();

        private struct Gear
        {
            public float armorHp, armorOxy, armorDash, armorSpeed;
            public float gemOxy, gemDash, gemDamage, gemFire;
            public EquipmentConfig.GunTier gun;
            public Bonus gunItem, armorItem;    // vật phẩm đặc biệt trong ô của súng / giáp

            public float Hp => armorHp + gunItem.hp + armorItem.hp;
            public float Oxy => armorOxy + gemOxy + gunItem.oxy + armorItem.oxy;
            public float ItemDash => gunItem.dash + armorItem.dash;
            public float Dash => armorDash * (1f - gemDash) * (1f - ItemDash);
            public float ItemSpeed => gunItem.speed + armorItem.speed;
            public float Speed => armorSpeed * (1f + ItemSpeed);
            public float ItemDamage => gunItem.damage + armorItem.damage;
            public float ItemFire => gunItem.fire + armorItem.fire;
        }

        private struct Bonus
        {
            public float hp, oxy, dash, speed, damage, fire;

            public static Bonus Of(EquipmentConfig.Special s) => s == null ? default : new Bonus
            {
                hp = s.health, oxy = s.oxygen, dash = s.dash, speed = s.speed, damage = s.damage, fire = s.fireRate,
            };

            public static Bonus Max(Bonus a, Bonus b) => new Bonus
            {
                hp = Mathf.Max(a.hp, b.hp), oxy = Mathf.Max(a.oxy, b.oxy), dash = Mathf.Max(a.dash, b.dash),
                speed = Mathf.Max(a.speed, b.speed), damage = Mathf.Max(a.damage, b.damage), fire = Mathf.Max(a.fire, b.fire),
            };
        }

        public static List<CharacterStat> Compute(PlayerEquipment equipment, GearPreview? preview)
        {
            Result.Clear();
            if (equipment == null || equipment.Config == null) return Result;
            var config = equipment.Config;
            var movement = equipment.GetComponent<PlayerMovement>();
            var oxygen = equipment.GetComponent<PlayerOxygen>();
            var health = equipment.GetComponent<PlayerHealth>();
            var combat = equipment.GetComponent<PlayerCombat>();
            var progression = equipment.GetComponent<PlayerProgression>();

            Gear now = Current(equipment, config);
            Gear then = preview.HasValue ? Apply(now, preview.Value, equipment, config) : now;
            Gear best = Best(config);

            // ---------- máu tối đa
            if (health != null)
            {
                float baseHp = health.Max - health.BonusMaxHealth;
                Add("Máu tối đa", baseHp + now.Hp, baseHp + then.Hp, baseHp + best.Hp, "{0:0}",
                    Parts(("gốc", baseHp, "{0:0}"), ("giáp", now.armorHp, "+{0:0}"), ("vật phẩm", now.Hp - now.armorHp, "+{0:0}")));
            }

            // ---------- oxy tối đa
            if (oxygen != null)
            {
                float baseOxy = oxygen.Config.baseMaxOxygen + oxygen.BonusMaxOxygen;
                Add("Oxy tối đa", baseOxy + now.Oxy, baseOxy + then.Oxy, baseOxy + best.Oxy, "{0:0}",
                    Parts(("gốc", baseOxy, "{0:0}"), ("giáp", now.armorOxy, "+{0:0}"), ("đá", now.gemOxy, "+{0:0}"),
                        ("vật phẩm", now.Oxy - now.armorOxy - now.gemOxy, "+{0:0}")));
            }

            // ---------- hồi dash (giây, càng ngắn càng tốt) và tốc bơi
            if (movement != null)
            {
                float baseCd = movement.Config.dashCooldown;
                float skill = movement.DashCooldownMultiplier;
                float min = movement.MinDashCooldownMultiplier;
                float Mult(Gear g) => Mathf.Max(min, skill * g.Dash);
                float bestMult = Mathf.Max(min, BestSkillDash(progression) * best.Dash);
                float Good(float m) => (1f - m) / Mathf.Max(0.0001f, 1f - bestMult);
                string clamp = skill * now.Dash < min ? " · đã chạm mức tối thiểu" : "";
                AddRaw("Hồi dash", baseCd * Mult(now), baseCd * Mult(then), Good(Mult(now)), Good(Mult(then)), "{0:0.00} giây",
                    Parts(("gốc", baseCd, "{0:0.##} giây"), ("kỹ năng", 1f - skill, "−{0:0%}"), ("giáp", 1f - now.armorDash, "−{0:0%}"),
                        ("đá", now.gemDash, "−{0:0%}"), ("vật phẩm", now.ItemDash, "−{0:0%}")) + clamp, lowerIsBetter: true);

                float skillSpeed = movement.SpeedMultiplier;
                float bestSpeed = BestSkill(progression, SkillKind.SwimSpeed) * best.Speed - 1f;
                Add("Tốc bơi", skillSpeed * now.Speed - 1f, skillSpeed * then.Speed - 1f, bestSpeed, "+{0:0%}",
                    Parts(("kỹ năng", skillSpeed - 1f, "+{0:0%}"), ("giáp", now.armorSpeed - 1f, "+{0:0%}"),
                        ("vật phẩm", now.ItemSpeed, "+{0:0%}")), "so với gốc");
            }

            // ---------- súng
            if (combat != null && combat.Gun != null)
            {
                float baseDmg = combat.Gun.damage;
                float Beams(Gear g) => g.gun != null ? g.gun.beams : 1f;
                float PerBeamFactor(Gear g) => g.gun != null && g.gun.beams > 1 ? g.gun.damagePerBeam : 1f;
                float PerBeam(Gear g) => baseDmg * (1f + g.gemDamage + g.ItemDamage) * PerBeamFactor(g);
                float Total(Gear g) => PerBeam(g) * Beams(g);
                float bestPer = 0f, bestTotal = 0f;
                foreach (var t in config.gunTiers)
                {
                    var g = best;
                    g.gun = t;
                    bestPer = Mathf.Max(bestPer, PerBeam(g));
                    bestTotal = Mathf.Max(bestTotal, Total(g));
                }
                Add("ST mỗi tia", PerBeam(now), PerBeam(then), bestPer, "{0:0.#}",
                    Parts(("gốc", baseDmg, "{0:0.#}"), ("nhiều tia", PerBeamFactor(now) - 1f, "{0:0%}"), ("đá đỏ", now.gemDamage, "+{0:0%}"),
                        ("vật phẩm", now.ItemDamage, "+{0:0%}")));
                Add("Tổng sát thương", Total(now), Total(then), bestTotal, "{0:0.#}",
                    $"{Beams(now):0} tia × {PerBeam(now):0.#} (khi mọi tia cùng trúng)");

                float cd = combat.Gun.cooldown;
                float minFire = config.minFireCooldownMultiplier;
                float Rate(Gear g) => cd > 0f ? 1f / (cd * Mathf.Max(minFire, 1f / (1f + g.gemFire + g.ItemFire))) : 0f;
                if (cd > 0f)
                    Add("Tốc độ bắn", Rate(now), Rate(then), Rate(best), "{0:0.0} phát/giây",
                        Parts(("gốc", 1f / cd, "{0:0.0} phát/giây"), ("đá vàng", now.gemFire, "+{0:0%}"),
                            ("vật phẩm", now.ItemFire, "+{0:0%}")));
            }

            // ---------- sống được bao lâu khi hết oxy (từ đầy máu): mất frac × hệ số kỹ năng máu tối đa mỗi giây
            // -> thời gian = 1 / (frac × hệ số), không phụ thuộc máu tối đa (máu nhiều thì mỗi giây cũng mất nhiều).
            if (oxygen != null)
            {
                float frac = oxygen.Config.noOxygenDamageFractionPerSecond;
                float resist = oxygen.NoOxygenDamageMultiplier;
                if (frac > 0f)
                {
                    float Time(float r) => r > 0f ? 1f / (frac * r) : 0f;
                    float bestResist = BestSkill(progression, SkillKind.OxygenResist, invert: true);
                    float bestTime = bestResist > 0f ? Time(bestResist) : Time(resist);
                    Add("Sống khi hết oxy", Time(resist), Time(resist), bestTime, "{0:0.#} giây",
                        Parts(("mất", frac, "{0:0%} máu tối đa/giây"), ("kỹ năng", 1f - resist, "−{0:0%}")));
                }
            }
            return Result;
        }

        // ------------------------------------------------------------ trang bị đang có / xem trước / tốt nhất

        private static Gear Current(PlayerEquipment equipment, EquipmentConfig config)
        {
            var g = new Gear();
            var armor = equipment.EquippedArmor;
            SetArmor(ref g, armor != null ? armor.Tier(Mathf.Max(1, equipment.ArmorTier(armor))) : null);
            g.gemOxy = GemTotal(config, GemStat.Oxygen, equipment.GemLevel(GemStat.Oxygen));
            g.gemDash = GemTotal(config, GemStat.Dash, equipment.GemLevel(GemStat.Dash));
            g.gemDamage = GemTotal(config, GemStat.Damage, equipment.GemLevel(GemStat.Damage));
            g.gemFire = GemTotal(config, GemStat.FireRate, equipment.GemLevel(GemStat.FireRate));
            g.gun = config.GetGunTier(equipment.GunTier);
            g.gunItem = Bonus.Of(equipment.EquippedSpecial(GearSlot.Gun));
            g.armorItem = Bonus.Of(equipment.EquippedSpecial(GearSlot.Armor));
            return g;
        }

        private static Gear Apply(Gear g, GearPreview p, PlayerEquipment equipment, EquipmentConfig config)
        {
            if (p.armor != null) SetArmor(ref g, p.armor.Tier(Mathf.Max(1, p.armorTier)));
            if (p.gunTier > 0) g.gun = config.GetGunTier(p.gunTier);
            if (p.hasSpecial)
            {
                if (p.specialSlot == GearSlot.Gun) g.gunItem = Bonus.Of(p.special);
                else g.armorItem = Bonus.Of(p.special);
            }
            if (p.hasGem)
            {
                float v = GemTotal(config, p.gem, p.gemLevel);
                switch (p.gem)
                {
                    case GemStat.Oxygen: g.gemOxy = v; break;
                    case GemStat.Dash: g.gemDash = v; break;
                    case GemStat.Damage: g.gemDamage = v; break;
                    default: g.gemFire = v; break;
                }
            }
            return g;
        }

        /// <summary>Mức tốt nhất của từng chỉ số (mỗi chỉ số lấy giáp tốt nhất cho riêng nó) – làm thang cho thanh.</summary>
        private static Gear Best(EquipmentConfig config)
        {
            var g = new Gear { armorDash = 1f, armorSpeed = 1f };
            foreach (var a in config.armors)
            {
                if (a == null) continue;
                foreach (var t in a.tiers)
                {
                    g.armorHp = Mathf.Max(g.armorHp, t.bonusHealth);
                    g.armorOxy = Mathf.Max(g.armorOxy, t.bonusOxygen);
                    g.armorDash = Mathf.Min(g.armorDash, t.dashCooldownMultiplier);
                    g.armorSpeed = Mathf.Max(g.armorSpeed, t.speedMultiplier);
                }
            }
            foreach (var s in config.specials)
            {
                if (s == null) continue;
                if (s.slot == GearSlot.Gun) g.gunItem = Bonus.Max(g.gunItem, Bonus.Of(s));
                else g.armorItem = Bonus.Max(g.armorItem, Bonus.Of(s));
            }
            foreach (var gem in config.gems)
            {
                if (gem == null) continue;
                float v = gem.perLevel * gem.MaxLevel;
                switch (gem.stat)
                {
                    case GemStat.Oxygen: g.gemOxy = v; break;
                    case GemStat.Dash: g.gemDash = v; break;
                    case GemStat.Damage: g.gemDamage = v; break;
                    default: g.gemFire = v; break;
                }
            }
            return g;
        }

        private static void SetArmor(ref Gear g, EquipmentConfig.ArmorTier t)
        {
            g.armorHp = t != null ? t.bonusHealth : 0f;
            g.armorOxy = t != null ? t.bonusOxygen : 0f;
            g.armorDash = t != null ? t.dashCooldownMultiplier : 1f;
            g.armorSpeed = t != null ? t.speedMultiplier : 1f;
        }

        private static float GemTotal(EquipmentConfig config, GemStat stat, int level)
        {
            var gem = config.GetGem(stat);
            return gem != null ? gem.perLevel * level : 0f;
        }

        /// <summary>Hệ số kỹ năng ở cấp tối đa: tốc bơi = 1 + tổng; invert (chịu oxy) = 1 − tổng.</summary>
        private static float BestSkill(PlayerProgression progression, SkillKind kind, bool invert = false)
        {
            var skill = progression != null && progression.Config != null ? progression.Config.Get(kind) : null;
            float total = skill != null ? skill.perLevel * skill.maxLevel : 0f;
            return invert ? Mathf.Max(0f, 1f - total) : 1f + total;
        }

        private static float BestSkillDash(PlayerProgression progression)
        {
            var cfg = progression != null ? progression.Config : null;
            var skill = cfg != null ? cfg.Get(SkillKind.Stamina) : null;
            float total = skill != null ? skill.perLevel * skill.maxLevel : 0f;
            return cfg != null ? Mathf.Max(cfg.minDashCooldownMultiplier, 1f - total) : 1f;
        }

        // ------------------------------------------------------------ dựng dòng

        private static void Add(string label, float value, float preview, float max, string format, string breakdown, string suffix = null)
        {
            float Bar(float v) => max > 0f ? Mathf.Clamp01(v / max) : 0f;
            AddRaw(label, value, preview, Bar(value), Bar(preview), format, suffix != null ? $"{breakdown} ({suffix})" : breakdown);
        }

        private static void AddRaw(string label, float value, float preview, float bar, float previewBar, string format, string breakdown,
            bool lowerIsBetter = false)
        {
            Result.Add(new CharacterStat
            {
                label = label, value = value, previewValue = preview, bar = Mathf.Clamp01(bar), previewBar = Mathf.Clamp01(previewBar),
                format = format, breakdown = breakdown, lowerIsBetter = lowerIsBetter,
            });
        }

        /// <summary>"gốc 100 · giáp +50 · đá +40" – bỏ các nguồn bằng 0 (trừ nguồn đầu tiên).</summary>
        private static string Parts(params (string name, float value, string format)[] parts)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < parts.Length; i++)
            {
                if (i > 0 && Mathf.Abs(parts[i].value) < 0.0001f) continue;
                if (sb.Length > 0) sb.Append(" · ");
                sb.Append(parts[i].name).Append(' ').Append(string.Format(parts[i].format, parts[i].value));
            }
            return sb.Length > 0 ? sb.ToString() : "chưa có nâng cấp";
        }
    }
}
