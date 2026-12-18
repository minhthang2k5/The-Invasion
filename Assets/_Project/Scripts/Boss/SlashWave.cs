using Invasion.Player;
using Invasion.World;
using UnityEngine;

namespace Invasion.Boss
{
    // BOSS-01: lưỡi liềm năng lượng của Nữ vương. Bay thẳng, trúng người chơi (mất máu) hoặc tường thì tan; dash lách qua được.
    public class SlashWave : MonoBehaviour
    {
        private static readonly RaycastHit2D[] Hits = new RaycastHit2D[16];

        private SpriteRenderer sr;
        private Vector2 direction;
        private float speed, range, radius, damage, travelled;

        public static void Fire(Sprite sprite, Vector2 position, Vector2 direction, float speed, float range, float radius, float damage)
        {
            var go = new GameObject("SlashWave");
            var wave = go.AddComponent<SlashWave>();
            wave.direction = direction.normalized;
            wave.speed = speed;
            wave.range = range;
            wave.radius = radius;
            wave.damage = damage;
            wave.sr = go.AddComponent<SpriteRenderer>();
            wave.sr.sprite = sprite;
            wave.sr.sortingOrder = 16;
            // Ảnh gốc bay sang phải (mép cong quay phải): xoay theo hướng bay.
            go.transform.SetPositionAndRotation(position,
                Quaternion.Euler(0f, 0f, Mathf.Atan2(wave.direction.y, wave.direction.x) * Mathf.Rad2Deg));
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float step = speed * dt;
            Vector2 from = transform.position;
            int count = Physics2D.CircleCast(from, radius, direction, ContactFilter2D.noFilter, Hits, step);
            for (int i = 0; i < count; i++)
            {
                Collider2D other = Hits[i].collider;
                if (other.GetComponentInParent<MermaidBossP1>() != null) continue;

                var player = other.GetComponentInParent<PlayerHealth>();
                if (player != null)
                {
                    if (!BossFx.CanHurt(player)) { Destroy(gameObject); return; } // khiên trạm chặn
                    if (player.IsInvulnerable) continue;                           // dash lách qua
                    player.TakeDamage(damage);
                    Destroy(gameObject);
                    return;
                }
                if (other.isTrigger || other.GetComponentInParent<IDamageable>() != null) continue; // bỏ qua quái, vùng
                Destroy(gameObject);                                                                  // trúng tường/sàn
                return;
            }

            transform.position = from + direction * step;
            travelled += step;
            if (travelled >= range) Destroy(gameObject);
            else if (travelled > range * 0.8f)
                sr.color = new Color(1f, 1f, 1f, 1f - (travelled - range * 0.8f) / (range * 0.2f));
        }
    }
}
