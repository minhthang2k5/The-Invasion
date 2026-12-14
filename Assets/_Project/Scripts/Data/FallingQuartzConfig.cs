using UnityEngine;

namespace Invasion.Data
{
    // LVL-B1-02: thạch anh rơi trong hang rương.
    [CreateAssetMenu(menuName = "Invasion/Falling Quartz Config", fileName = "FallingQuartzConfig")]
    public class FallingQuartzConfig : ScriptableObject
    {
        [Tooltip("Giây một vòng rung -> rơi -> mọc lại của mỗi viên.")]
        public float cycle = 4.2f;
        [Tooltip("Giây rung và rụng vụn báo trước khi rơi.")]
        public float warnTime = 0.7f;
        [Tooltip("Gia tốc rơi (unit/giây²).")]
        public float gravity = 13f;
        [Tooltip("Giây mọc lại sau khi vỡ.")]
        public float regrowTime = 1.3f;
        public float damage = 10f;
        [Header("Âm thanh")]
        [Tooltip("Lúc rời trần.")]
        public AudioClip fallSound;
        [Tooltip("Lúc chạm đáy vỡ.")]
        public AudioClip smashSound;
    }
}
