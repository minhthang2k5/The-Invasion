using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // MEC-01: gai biển gây sát thương khi chạm và đẩy người chơi ra. Dùng được với collider thường hoặc trigger.
    // Thời gian bất tử sau trúng đòn (PlayerConfig.hitInvulnerability) ngăn trừ máu liên tục mỗi frame.
    public class Spikes : MonoBehaviour
    {
        [SerializeField] private float damage = 15f;
        [SerializeField] private float knockback = 8f;

        private void OnCollisionStay2D(Collision2D collision) => Hurt(collision.collider);
        private void OnTriggerStay2D(Collider2D other) => Hurt(other);

        private void Hurt(Collider2D other)
        {
            var health = PlayerLookup.Get<PlayerHealth>(other);
            if (health == null || health.IsInvulnerable || health.IsDead) return;

            health.TakeDamage(damage);

            var rb = other.attachedRigidbody;
            if (rb != null)
            {
                Vector2 away = ((Vector2)rb.position - (Vector2)other.ClosestPoint(transform.position)).normalized;
                if (away.sqrMagnitude < 0.01f) away = ((Vector2)rb.position - (Vector2)transform.position).normalized;
                rb.linearVelocity = Vector2.zero;
                rb.AddForce(away * knockback * rb.mass, ForceMode2D.Impulse);
            }
        }
    }
}
