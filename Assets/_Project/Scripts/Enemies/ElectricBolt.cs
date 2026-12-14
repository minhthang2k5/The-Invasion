using Invasion.Player;
using Invasion.World;
using UnityEngine;

namespace Invasion.Enemies
{
    // Tia điện của sứa: bay thẳng, trúng người chơi (mất máu, tê liệt) hoặc tường thì nổ; đang dash thì xuyên qua.
    public class ElectricBolt : MonoBehaviour
    {
        private const float Fps = 18f;

        private static readonly RaycastHit2D[] Hits = new RaycastHit2D[16];

        private Sprite[] frames, hitFrames;
        private SpriteRenderer sr;
        private PlayerHealth player;
        private PlayerOxygen oxygen;
        private Vector2 direction;
        private float speed, range, radius, damage, stun, travelled, age;

        public static void Fire(Sprite[] frames, Sprite[] hitFrames, Vector2 position, Vector2 direction,
            float speed, float range, float radius, float damage, float stun, PlayerHealth player)
        {
            var go = new GameObject("ElectricBolt");
            var bolt = go.AddComponent<ElectricBolt>();
            bolt.frames = frames;
            bolt.hitFrames = hitFrames;
            bolt.direction = direction.normalized;
            bolt.speed = speed;
            bolt.range = range;
            bolt.radius = radius;
            bolt.damage = damage;
            bolt.stun = stun;
            bolt.player = player;
            bolt.oxygen = player != null ? player.GetComponent<PlayerOxygen>() : null;
            bolt.sr = go.AddComponent<SpriteRenderer>();
            bolt.sr.sortingOrder = 16;
            bolt.sr.sprite = frames[0];
            go.transform.SetPositionAndRotation(position,
                Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            sr.sprite = frames[(int)(age * Fps) % frames.Length];

            float step = speed * dt;
            Vector2 from = transform.position;
            int count = Physics2D.CircleCast(from, radius, direction, ContactFilter2D.noFilter, Hits, step);
            for (int i = 0; i < count; i++)
            {
                Collider2D other = Hits[i].collider;
                if (player != null && other.transform.IsChildOf(player.transform))
                {
                    bool safe = oxygen != null && oxygen.InSafeZone;
                    if (safe) { Burst(from); return; }        // khiên trạm chặn điện
                    if (player.IsInvulnerable) continue;       // dash lách qua
                    player.TakeDamage(damage);
                    if (stun > 0f && player.TryGetComponent(out PlayerStun paralysis)) paralysis.Stun(stun);
                    Burst(Hits[i].distance > 0f ? Hits[i].point : from);
                    return;
                }
                if (other.isTrigger || other.GetComponentInParent<IDamageable>() != null) continue; // bỏ qua quái, vùng
                Burst(Hits[i].distance > 0f ? Hits[i].point : from);
                return;
            }

            transform.position = from + direction * step;
            travelled += step;
            if (travelled >= range) Destroy(gameObject);
            else if (travelled > range * 0.75f)
                sr.color = new Color(1f, 1f, 1f, 1f - (travelled - range * 0.75f) / (range * 0.25f));
        }

        private void Burst(Vector2 point)
        {
            SpriteBurst.Spawn(hitFrames, point, 16f);
            Destroy(gameObject);
        }
    }
}
