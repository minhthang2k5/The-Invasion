using Invasion.Player;
using Invasion.World;
using UnityEngine;

namespace Invasion.Boss
{
    // BOSS-01: lưỡi liềm nước của Nữ vương. Bay thẳng, trúng người chơi (mất máu) hoặc tường thì vỡ tung; dash lách qua được.
    // Hình: nước cuộn (spritesheet lặp), bật to ra lúc mới chém, để lại bóng mờ và giọt nước phía sau.
    public class SlashWave : MonoBehaviour
    {
        private const float GrowTime = 0.12f, GhostInterval = 0.07f, DropInterval = 0.025f;

        private static readonly RaycastHit2D[] Hits = new RaycastHit2D[16];

        private SpriteRenderer sr;
        private Vector2 direction;
        private float speed, range, radius, damage, travelled;
        private Sprite[] frames;
        private WaterSpray spray;
        private float fps, age, ghostTimer, dropTimer;

        public static void Fire(Sprite[] frames, float fps, Vector2 position, Vector2 direction, float speed, float range, float radius, float damage)
        {
            var go = new GameObject("SlashWave");
            var wave = go.AddComponent<SlashWave>();
            wave.direction = direction.normalized;
            wave.speed = speed;
            wave.range = range;
            wave.radius = radius;
            wave.damage = damage;
            wave.sr = go.AddComponent<SpriteRenderer>();
            wave.frames = frames;
            wave.fps = fps;
            wave.sr.sprite = frames[0];
            wave.sr.sortingOrder = 16;
            // Ảnh gốc bay sang phải (mép cong quay phải): xoay theo hướng bay.
            go.transform.SetPositionAndRotation(position,
                Quaternion.Euler(0f, 0f, Mathf.Atan2(wave.direction.y, wave.direction.x) * Mathf.Rad2Deg));
            go.transform.localScale = Vector3.one * 0.4f;
            wave.spray = WaterSpray.Create(go);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Animate(dt);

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
                    if (!BossFx.CanHurt(player)) { Shatter(Hits[i], from); return; } // khiên trạm chặn
                    if (player.IsInvulnerable) continue;                           // dash lách qua
                    player.TakeDamage(damage);
                    Shatter(Hits[i], from);
                    return;
                }
                if (other.isTrigger || other.GetComponentInParent<IDamageable>() != null) continue; // bỏ qua quái, vùng
                Shatter(Hits[i], from);                                                               // trúng tường/sàn
                return;
            }

            transform.position = from + direction * step;
            travelled += step;
            if (travelled >= range) Destroy(gameObject);
            else if (travelled > range * 0.8f)
                sr.color = new Color(1f, 1f, 1f, 1f - (travelled - range * 0.8f) / (range * 0.2f));
        }

        private void Animate(float dt)
        {
            age += dt;
            sr.sprite = frames[(int)(age * fps) % frames.Length];
            float grow = Mathf.Clamp01(age / GrowTime);
            transform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, 1f - (1f - grow) * (1f - grow));

            float alpha = sr.color.a;
            if ((ghostTimer -= dt) <= 0f)
            {
                ghostTimer = GhostInterval;
                spray.Ghost(sr.sprite, transform, 0.3f * alpha, 0.22f);
            }
            Vector2 side = new Vector2(-direction.y, direction.x);
            for (dropTimer -= dt; dropTimer <= 0f; dropTimer += DropInterval)
            {
                // Giọt văng ra từ mặt trong của lưỡi liềm, rớt lại phía sau.
                float along = Random.Range(-1f, 1f);
                Vector2 at = (Vector2)transform.position + side * (along * 0.9f) + direction * (0.5f - Mathf.Abs(along) * 1.1f);
                Vector2 velocity = direction * (speed * Random.Range(-0.05f, 0.35f)) + side * (along * 1.5f + Random.Range(-0.8f, 0.8f));
                spray.Drop(at, velocity, Random.Range(0.05f, 0.14f) * alpha, Random.Range(0.25f, 0.55f));
            }
        }

        // Vỡ tung tại điểm chạm: nước bắn ngược lại và tỏa ra hai bên.
        private void Shatter(RaycastHit2D hit, Vector2 from)
        {
            Vector2 at = hit.distance > 0f ? hit.point : from + direction * radius;
            Vector2 side = new Vector2(-direction.y, direction.x);
            for (int i = 0; i < 40; i++)
            {
                float spread = Random.Range(-1f, 1f);
                Vector2 velocity = (-direction * Random.Range(0.2f, 1f) + side * (spread * 1.4f)) * Random.Range(3f, 9f);
                spray.Drop(at + side * (spread * 0.7f), velocity, Random.Range(0.07f, 0.22f), Random.Range(0.3f, 0.75f));
            }
            Destroy(gameObject);
        }
    }
}
