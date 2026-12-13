using UnityEngine;

namespace Invasion.Data
{
    // MEC-05 / GDD 7.3: chỉ số một loại quái. Biến thể đột biến = một asset khác.
    [CreateAssetMenu(menuName = "Invasion/Enemy Config")]
    public class EnemyConfig : ScriptableObject
    {
        public string id;
        public string displayName;
        public float maxHealth;

        [Header("Di chuyển")]
        public float patrolSpeed;
        public float patrolRadius;
        public float chaseSpeed;
        public float acceleration;

        [Header("Phát hiện")]
        public float detectRange;
        [Tooltip("Người chơi xa hơn mức này thì bỏ đuổi.")]
        public float loseRange;
        public float attackRange;

        [Header("Đòn lao cắn (giây)")]
        public float alertTime;
        public float windupTime;
        public float lungeTime;
        public float recoverTime;
        public float lungeSpeed;
        public float damage;
        [Tooltip("Bán kính vùng cắn ở đầu quái.")]
        public float biteRadius;
        [Tooltip("Vùng cắn nằm trước tâm quái bao xa.")]
        public float biteReach;

        [Header("Va chạm")]
        [Tooltip("Sát thương khi người chơi đụng vào lúc quái không lao.")]
        public float contactDamage;
        [Tooltip("Cắn/đâm trúng xong quái bật lui với tốc độ này...")]
        public float knockbackSpeed;
        [Tooltip("...trong chừng này giây, rồi đuổi tiếp.")]
        public float knockbackTime;

        [Header("Âm thanh")]
        [Tooltip("Cắn/đụng trúng người chơi.")]
        public AudioClip biteSound;

        [Header("Trúng đòn")]
        [Tooltip("Khựng lại khi bị đánh lúc đang bơi/đuổi. Không ngắt được lúc đang lao.")]
        public float hurtTime;
    }
}
