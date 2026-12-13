using System;
using System.Collections.Generic;
using UnityEngine;

namespace Invasion.Data
{
    /// <summary>Ba kỹ năng mua bằng điểm kỹ năng. Thứ tự enum = chỉ số trong SaveData.skillLevels (không đổi thứ tự).</summary>
    public enum SkillKind
    {
        SwimSpeed = 0,    // tốc độ bơi
        Stamina = 1,      // hồi dash nhanh hơn
        OxygenResist = 2  // chịu oxy: bớt sát thương khi hết oxy
    }

    // MEC-07 (XP) + MEC-08 (XP → tốc bơi/stamina/chịu oxy, nâng ở trạm): bảng cấp và kỹ năng.
    // XP của từng quái/rương nằm trong LootTable.xp.
    [CreateAssetMenu(menuName = "Invasion/Progression Config", fileName = "ProgressionConfig")]
    public class ProgressionConfig : ScriptableObject
    {
        [Serializable]
        public class Skill
        {
            public SkillKind kind;
            public string displayName = "Kỹ năng";
            [TextArea(2, 4)] public string description;
            [Min(1)] public int maxLevel = 5;
            [Tooltip("Mức thay đổi mỗi cấp, dạng tỉ lệ (0.06 = 6%).")]
            [Range(0f, 0.5f)] public float perLevel = 0.06f;
            [Tooltip("Chữ hiển thị hiệu ứng, {0} = số phần trăm. Vd \"+{0}% tốc bơi\".")]
            public string effectFormat = "+{0}%";

            /// <summary>Tổng phần trăm ở một cấp, làm tròn (để hiển thị).</summary>
            public int Percent(int level) => Mathf.RoundToInt(perLevel * level * 100f);
            public string Effect(int level) => string.Format(effectFormat, Percent(level));
        }

        [Header("Cấp độ")]
        [Tooltip("XP cần để lên từ cấp 1→2, 2→3, ... Hết mảng thì dùng lại số cuối.")]
        public int[] xpToNextLevel = { 20, 40, 70, 110, 160, 220, 290, 370, 460 };
        [Tooltip("Cấp tối đa. Mỗi lần lên cấp được 1 điểm kỹ năng.")]
        [Min(1)] public int maxLevel = 16;

        [Header("Kỹ năng (nâng ở trạm an toàn)")]
        public List<Skill> skills = new List<Skill>();

        [Tooltip("Thời gian hồi dash không giảm dưới mức này (tỉ lệ so với gốc).")]
        [Range(0.1f, 1f)] public float minDashCooldownMultiplier = 0.4f;

        public int XpToNext(int level)
        {
            if (xpToNextLevel == null || xpToNextLevel.Length == 0) return 100;
            int i = Mathf.Clamp(level - 1, 0, xpToNextLevel.Length - 1);
            return Mathf.Max(1, xpToNextLevel[i]);
        }

        /// <summary>Cấp ứng với tổng XP; into = XP đã có trong cấp hiện tại, need = XP cần cho cấp kế (0 nếu đã tối đa).</summary>
        public int LevelForXp(int xp, out int into, out int need)
        {
            int level = 1;
            into = Mathf.Max(0, xp);
            while (level < maxLevel)
            {
                int step = XpToNext(level);
                if (into < step)
                {
                    need = step;
                    return level;
                }
                into -= step;
                level++;
            }
            need = 0;
            into = 0;
            return level;
        }

        public Skill Get(SkillKind kind)
        {
            foreach (var s in skills)
                if (s != null && s.kind == kind) return s;
            return null;
        }
    }
}
