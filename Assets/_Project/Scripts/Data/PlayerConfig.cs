using UnityEngine;

namespace Invasion.Data
{
    // MEC-01 (bơi/dash) + MEC-06 (máu/hồi sinh): thông số người chơi, chỉnh trong Inspector.
    [CreateAssetMenu(menuName = "Invasion/Player Config", fileName = "PlayerConfig")]
    public class PlayerConfig : ScriptableObject
    {
        [Header("Bơi (MEC-01)")]
        [Tooltip("Tốc độ bơi tối đa (unit/giây).")]
        public float moveSpeed = 6f;
        [Tooltip("Độ 'bám' vào tốc độ mục tiêu. Cao = phản hồi nhanh, thấp = trôi hơn.")]
        public float acceleration = 12f;
        [Tooltip("Lực cản của nước (Rigidbody2D.linearDamping). Quyết định độ trôi khi thả phím.")]
        public float waterDrag = 2f;

        [Header("Dash (MEC-01)")]
        public float dashSpeed = 16f;
        public float dashDuration = 0.18f;
        public float dashCooldown = 1f;
        [Tooltip("Không nhận sát thương va chạm khi đang dash.")]
        public bool dashInvulnerable = true;

        [Header("Máu & hồi sinh (MEC-06)")]
        public float lowHealthThreshold = 0.3f; // HUD cảnh báo dưới mức này
        public float stunImmunity = 1.5f; // sau khi hết tê, chừng này giây không bị tê lại
        public float maxHealth = 100f;
        [Tooltip("Thời gian bất tử sau khi trúng đòn.")]
        public float hitInvulnerability = 0.6f;
        [Tooltip("Thời gian chờ từ lúc chết tới lúc hồi sinh.")]
        public float respawnDelay = 1.5f;
    }
}
