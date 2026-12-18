using System;
using Invasion.Core;
using Invasion.Data;
using UnityEngine;

namespace Invasion.Player
{
    /// <summary>
    /// MEC-07 (XP) + MEC-08 (điểm kỹ năng): cộng XP, lên cấp → +1 điểm kỹ năng, nâng kỹ năng chỉ khi ở bên trong trạm.
    /// Chỉ lưu tổng XP và cấp từng kỹ năng (GameProgress.Data); cấp người chơi và điểm còn lại luôn tính lại từ đó,
    /// nên chỉnh bảng XP trong ProgressionConfig không làm hỏng bản lưu.
    /// Chống farm: nguồn XP có khóa (vd chỗ spawn của quái) chỉ cho XP lần đầu, đánh dấu bằng flag "xp:{khóa}".
    /// </summary>
    public class PlayerProgression : MonoBehaviour
    {
        [SerializeField] private ProgressionConfig config;

        private PlayerMovement movement;
        private PlayerOxygen oxygen;

        /// <summary>XP, cấp hoặc kỹ năng thay đổi (UI vẽ lại).</summary>
        public event Action Changed;

        public ProgressionConfig Config => config;
        public int Xp => GameProgress.Data.xp;
        public int Level { get; private set; } = 1;
        public int XpIntoLevel { get; private set; }
        /// <summary>XP cần để lên cấp kế; 0 nếu đã tối đa.</summary>
        public int XpForNextLevel { get; private set; }
        public bool IsMaxLevel => XpForNextLevel == 0;
        public float LevelProgress01 => IsMaxLevel ? 1f : (float)XpIntoLevel / XpForNextLevel;
        public int SkillPoints => Mathf.Max(0, (Level - 1) - SpentPoints);
        /// <summary>true khi người chơi đang ở bên trong trạm (StationInterior bật/tắt). Chỉ khi đó mới nâng được kỹ năng.</summary>
        public bool InStation { get; set; }

        private int SpentPoints
        {
            get
            {
                int sum = 0;
                foreach (int l in Levels) sum += l;
                return sum;
            }
        }

        /// <summary>Mảng cấp kỹ năng trong bản lưu, luôn đủ dài cho mọi SkillKind (bản lưu cũ không có trường này).</summary>
        private int[] Levels
        {
            get
            {
                int count = Enum.GetValues(typeof(SkillKind)).Length;
                var data = GameProgress.Data;
                if (data.skillLevels == null || data.skillLevels.Length < count)
                {
                    var grown = new int[count];
                    if (data.skillLevels != null) Array.Copy(data.skillLevels, grown, data.skillLevels.Length);
                    data.skillLevels = grown;
                }
                return data.skillLevels;
            }
        }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            oxygen = GetComponent<PlayerOxygen>();
        }

        private void Start()
        {
            // Start (không phải Awake) để chắc chắn GameManager đã nạp bản lưu.
            if (config == null)
            {
                Debug.LogWarning("[PlayerProgression] Chưa gán ProgressionConfig – chạy menu Invasion/B/5.");
                enabled = false;
                return;
            }
            Refresh();
        }

        public int GetSkillLevel(SkillKind kind) => Levels[(int)kind];

        /// <summary>
        /// Cộng XP. onceKey khác null: chỉ cộng lần đầu với khóa đó (quái hồi lại không cho XP lần 2).
        /// Trả về true nếu đã cộng.
        /// </summary>
        public bool AddXp(int amount, Vector2 source, string onceKey = null)
        {
            if (!enabled || amount <= 0) return false;
            if (!string.IsNullOrEmpty(onceKey))
            {
                string flag = "xp:" + onceKey;
                if (GameProgress.HasFlag(flag)) return false;
                GameProgress.SetFlag(flag);
            }

            int before = Level;
            GameProgress.Data.xp += amount;
            Recalculate();
            GameEvents.RaiseXpGained(amount, source);
            if (Level > before)
            {
                int gained = Level - before;
                GameEvents.RaiseToast(gained > 1
                        ? $"Lên cấp {Level}! +{gained} điểm kỹ năng – nâng bên trong trạm"
                        : $"Lên cấp {Level}! +1 điểm kỹ năng – nâng bên trong trạm",
                    ToastKind.Success);
                GameEvents.RaiseLeveledUp(Level);
            }
            Changed?.Invoke();
            return true;
        }

        /// <summary>Nâng một kỹ năng. Không đủ điều kiện → báo lý do, không tiêu điểm.</summary>
        public bool TryUpgrade(SkillKind kind)
        {
            var skill = config != null ? config.Get(kind) : null;
            if (skill == null) return false;
            int level = GetSkillLevel(kind);
            string reason =
                level >= skill.maxLevel ? $"{skill.displayName} đã đạt cấp tối đa" :
                SkillPoints <= 0 ? "Chưa có điểm kỹ năng – hạ quái, mở rương để lên cấp" :
                !InStation ? "Chỉ nâng cấp được bên trong trạm – bấm E ở cửa trạm" :
                null;
            if (reason != null)
            {
                GameEvents.RaiseToast(reason, ToastKind.Warning);
                return false;
            }

            Levels[(int)kind] = level + 1;
            ApplyStats();
            GameEvents.RaiseToast($"{skill.displayName} lên cấp {level + 1}: {skill.Effect(level + 1)}", ToastKind.Success);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Đọc lại từ GameProgress (sau khi tải game / xóa bản lưu) và áp chỉ số.</summary>
        public void Refresh()
        {
            Recalculate();
            ApplyStats();
            Changed?.Invoke();
        }

        private void Recalculate()
        {
            Level = config.LevelForXp(GameProgress.Data.xp, out int into, out int need);
            XpIntoLevel = into;
            XpForNextLevel = need;
        }

        private void ApplyStats()
        {
            if (movement != null)
            {
                movement.SpeedMultiplier = 1f + Bonus(SkillKind.SwimSpeed);
                movement.DashCooldownMultiplier = Mathf.Max(config.minDashCooldownMultiplier, 1f - Bonus(SkillKind.Stamina));
            }
            if (oxygen != null)
                oxygen.NoOxygenDamageMultiplier = Mathf.Max(0f, 1f - Bonus(SkillKind.OxygenResist));
        }

        private float Bonus(SkillKind kind)
        {
            var skill = config.Get(kind);
            return skill != null ? skill.perLevel * Mathf.Min(GetSkillLevel(kind), skill.maxLevel) : 0f;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public void DebugAddXp(int amount) => AddXp(amount, transform.position);

        public void DebugResetSkills()
        {
            Array.Clear(Levels, 0, Levels.Length);
            Refresh();
        }

        public void DebugResetAll()
        {
            GameProgress.Data.xp = 0;
            GameProgress.Data.flags.RemoveAll(f => f.StartsWith("xp:"));
            DebugResetSkills();
        }
#endif
    }
}
