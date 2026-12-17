using UnityEngine;

namespace Invasion.Data
{
    // LVL-B4-01: hàm kẹp trần + sàn trong lâu đài. Mở -> báo trước -> sập -> giữ kín -> mở chậm -> nghỉ.
    [CreateAssetMenu(menuName = "Invasion/Jaw Trap Config", fileName = "JawTrapConfig")]
    public class JawTrapConfig : ScriptableObject
    {
        [Header("Nhịp (giây)")]
        [Tooltip("Hàm mở: người chơi bơi qua trong lúc này.")]
        public float openTime = 1.2f;
        [Tooltip("Báo trước: đèn đỏ nháy, hàm rung.")]
        public float warnTime = 0.42f;
        public float slamTime = 0.15f;
        [Tooltip("Giữ kín.")]
        public float heldTime = 0.33f;
        public float reopenTime = 0.66f;
        public float restTime = 0.24f;

        [Header("Trúng hàm")]
        public float damage = 30f;
        [Tooltip("Vận tốc bật người chơi ra hai bên (unit/giây).")]
        public float knockback = 11f;

        [Header("Âm thanh")]
        [Tooltip("Phát lúc hàm bắt đầu khép (tiếng chốp trúng đúng lúc khép kín).")]
        public AudioClip slamSound;

        [Header("Hình học (unit)")]
        [Tooltip("Nửa bề rộng hàm.")]
        public float halfWidth = 1.92f;
        [Tooltip("Dày thân hàm (phần đá) trên đường nền đinh.")]
        public float bodyHeight = 0.98f;
        [Tooltip("Đinh dài nhất.")]
        public float spikeLength = 1.47f;
        [Tooltip("Hàm mở cách trần/sàn chừng này.")]
        public float openOffset = 0.45f;

        public float Cycle => openTime + warnTime + slamTime + heldTime + reopenTime + restTime;
    }
}
