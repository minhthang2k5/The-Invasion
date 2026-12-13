using UnityEngine;

namespace Invasion.Data
{
    // MEC-03: oxy, vùng an toàn, điểm oxy nhỏ. Bảng tham số GDD mục 4.4.
    [CreateAssetMenu(menuName = "Invasion/Oxygen Config", fileName = "OxygenConfig")]
    public class OxygenConfig : ScriptableObject
    {
        [Header("Bình oxy")]
        [Tooltip("Oxy tối đa của giáp cơ bản. Nâng cấp cộng thêm vào đây.")]
        public float baseMaxOxygen = 100f;
        [Tooltip("Oxy mất mỗi giây khi ở ngoài vùng an toàn. 2.5 = bình đầy cạn sau 40 giây.")]
        public float drainPerSecond = 2.5f;
        [Tooltip("Dưới tỉ lệ này thì HUD cảnh báo oxy thấp.")]
        [Range(0f, 1f)] public float lowThreshold = 0.25f;

        [Header("Hết oxy")]
        [Tooltip("Tỉ lệ máu tối đa mất mỗi giây khi oxy = 0. GDD: 10%.")]
        [Range(0f, 1f)] public float noOxygenDamageFractionPerSecond = 0.1f;

        [Header("Vùng an toàn (trạm)")]
        [Tooltip("Vào trạm là oxy đầy ngay. Giá trị này là tốc độ hồi khi đang ở trong trạm mà bình chưa đầy (vd vừa nâng cấp oxy tối đa).")]
        public float safeZoneRefillPerSecond = 60f;

        [Header("Điểm oxy nhỏ (ENT-OXY-01)")]
        [Tooltip("Phần bình được hồi mỗi lần dùng. GDD: 1/3.")]
        [Range(0f, 1f)] public float pointRefillFraction = 1f / 3f;
        [Tooltip("Thời gian (giây) trước khi điểm oxy dùng lại được. GDD ghi 3s là giá trị thử; đề xuất 15s.")]
        public float pointResetTime = 15f;

        [Header("Âm thanh điểm oxy")]
        public AudioClip useSound;
        [Tooltip("Trai mở lại, dùng được tiếp.")]
        public AudioClip readySound;
    }
}
