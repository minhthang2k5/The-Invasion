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

        [Header("Tầm xa (quái bắn)")]
        [Tooltip("Người chơi gần hơn mức này thì lùi ra.")]
        public float keepMin;
        [Tooltip("Xa hơn mức này thì nhích lại.")]
        public float keepMax;
        [Tooltip("Giây giữa hai loạt bắn. Đoạn tụ điện lấy windupTime.")]
        public float fireCooldown;
        public int boltCount;
        [Tooltip("Góc giữa hai tia liền nhau (độ).")]
        public float boltSpread;
        public float boltSpeed;
        public float boltRange;
        public float boltRadius;
        [Tooltip("Trúng tia thì người chơi tê liệt chừng này giây. 0 = không.")]
        public float stunDuration;

        [Header("Cận chiến (quái dưới đáy)")]
        [Tooltip("Người chơi lệch ngang trong khoảng này (unit) thì ra đòn. Đoạn báo trước lấy windupTime.")]
        public float strikeRange;
        [Tooltip("Tâm vùng trúng đòn so với tâm quái.")]
        public Vector2 strikeCenter;
        public Vector2 strikeSize;
        [Tooltip("Giây nghỉ sau một đòn.")]
        public float strikeCooldown;

        [Header("Giáo (người cá): đâm thường + chiêu Lao Thương")]
        [Tooltip("Người chơi gần hơn mức này thì đâm thường.")]
        public float stabRange;
        [Tooltip("Từ lúc bắt đầu đòn tới khung trúng đòn (giây).")]
        public float stabWindup;
        [Tooltip("Cửa sổ gây sát thương (giây), sau khung trúng đòn.")]
        public float stabActive;
        public float stabRecover;
        public float stabDamage;
        [Tooltip("Mũi giáo vươn xa bao nhiêu so với tâm quái.")]
        public float stabReach;
        public float stabWidth;
        public float stabCooldown;
        [Space]
        [Tooltip("Lao Thương chỉ dùng khi người chơi cách trong khoảng [chargeMinRange, chargeMaxRange].")]
        public float chargeMinRange;
        public float chargeMaxRange;
        public float chargeCooldown;
        [Tooltip("Đoạn nhắm (telegraph) tính tới lúc bật tốc (giây).")]
        public float chargeTelegraph;
        [Tooltip("Hướng khoá lại tại thời điểm này của đoạn nhắm, để người chơi kịp né.")]
        public float chargeLockTime;
        [Tooltip("Đoạn lao + đâm (giây).")]
        public float chargeDash;
        public float chargeRecover;
        public float chargeSpeed;
        public float chargeDamage;
        public float chargeReach;
        public float chargeWidth;

        [Header("Giáp đỡ đạn")]
        [Tooltip("Trúng đạn bất kỳ thì bị đẩy lùi chừng này unit...")]
        public float blockPush;
        [Tooltip("...cộng thêm chừng này unit cho mỗi điểm sát thương của viên đạn.")]
        public float blockPushPerDamage;
        [Tooltip("Ngừng trúng đạn chừng này giây thì buông thế thủ.")]
        public float blockHoldTime;
        [Tooltip("Tiếng đạn gõ vào giáp.")]
        public AudioClip blockSound;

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
        [Tooltip("Tiếng chiêu (tụ + phóng). Đoạn tụ nên dài bằng windupTime.")]
        public AudioClip attackSound;
        [Tooltip("Tiếng vung giáo khi đâm/chém thường (người cá).")]
        public AudioClip stabSound;

        [Header("Trúng đòn")]
        [Tooltip("Khựng lại khi bị đánh lúc đang bơi/đuổi. Không ngắt được lúc đang lao.")]
        public float hurtTime;
    }
}
