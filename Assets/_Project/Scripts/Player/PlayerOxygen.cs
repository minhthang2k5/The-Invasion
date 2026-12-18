using Invasion.Core;
using Invasion.Data;
using UnityEngine;

namespace Invasion.Player
{
    // MEC-03: rời vùng an toàn → oxy giảm dần; vào trạm → đầy ngay; oxy = 0 → mất 10% máu tối đa/giây.
    public class PlayerOxygen : MonoBehaviour
    {
        [SerializeField] private OxygenConfig config;

        private PlayerHealth health;
        private int safeZoneCount;

        public OxygenConfig Config => config;
        /// <summary>Oxy cộng thêm từ nâng cấp (MEC-08).</summary>
        public float BonusMaxOxygen { get; set; }
        /// <summary>Oxy cộng thêm từ giáp + đá xanh dương (PlayerEquipment).</summary>
        public float GearBonusOxygen { get; set; }
        public float Max => config.baseMaxOxygen + BonusMaxOxygen + GearBonusOxygen;
        public float Current { get; private set; }
        public float Normalized => Max > 0f ? Current / Max : 0f;
        public bool IsFull => Current >= Max - 0.01f;
        public bool IsLow => Normalized <= config.lowThreshold;
        public bool IsEmpty => Current <= 0f;
        public bool InSafeZone => safeZoneCount > 0;

        /// <summary>Debug: oxy không giảm.</summary>
        public bool InfiniteOxygen { get; set; }

        /// <summary>Hệ số sát thương khi hết oxy, từ kỹ năng "Chịu oxy" (PlayerProgression). 1 = gốc.</summary>
        public float NoOxygenDamageMultiplier { get; set; } = 1f;

        private void Awake()
        {
            health = GetComponent<PlayerHealth>();
            Current = Max;
        }

        private void Start()
        {
            // Start (không phải Awake) để chắc chắn GameManager đã nạp bản lưu.
            BonusMaxOxygen = GameProgress.Data.bonusMaxOxygen;
            Current = Max;
        }

        private void Update()
        {
            if (health != null && health.IsDead) return;
            float dt = Time.deltaTime;

            if (InSafeZone)
            {
                Current = Mathf.Min(Max, Current + config.safeZoneRefillPerSecond * dt);
                return;
            }

            if (!InfiniteOxygen)
                Current = Mathf.Max(0f, Current - config.drainPerSecond * dt);

            if (IsEmpty && health != null)
                health.TakeDamage(health.Max * config.noOxygenDamageFractionPerSecond * NoOxygenDamageMultiplier * dt, continuous: true);
        }

        /// <summary>Hồi một phần bình (vd 1/3). Không vượt tối đa. Trả về lượng thực sự được hồi.</summary>
        public float AddFraction(float fraction)
        {
            float before = Current;
            Current = Mathf.Min(Max, Current + Max * fraction);
            return Current - before;
        }

        public void Refill() => Current = Max;

        public void EnterSafeZone()
        {
            safeZoneCount++;
            if (safeZoneCount > 1) return;
            Refill();
            GameEvents.RaiseSafeZoneChanged(true);
        }

        public void ExitSafeZone()
        {
            safeZoneCount = Mathf.Max(0, safeZoneCount - 1);
            if (safeZoneCount == 0) GameEvents.RaiseSafeZoneChanged(false);
        }
    }
}
