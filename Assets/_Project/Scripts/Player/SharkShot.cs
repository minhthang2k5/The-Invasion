using System.Collections.Generic;
using Invasion.Data;
using Invasion.World;
using UnityEngine;

namespace Invasion.Player
{
    // MEC-05 kỹ năng súng: cá mập cầu vồng lao theo hướng ngắm, xuyên qua quái (mỗi con trúng một lần),
    // chạm tường hoặc hết tầm thì tan. Chỉ số nằm trong WeaponConfig.
    public class SharkShot : MonoBehaviour
    {
        private const float GrowTime = 0.15f;
        private const float FadeTime = 0.2f;
        private const float NoseOffset = 1.2f; // đầu cá cách pivot (unit)
        private const float Fps = 14f;

        private static readonly RaycastHit2D[] Hits = new RaycastHit2D[32];

        private readonly HashSet<IDamageable> struck = new HashSet<IDamageable>();
        private WeaponConfig config;
        private PlayerCombat owner;
        private SpriteRenderer sr;
        private Vector2 direction;
        private float travelled, age, fade = -1f;

        public static SharkShot Fire(WeaponConfig config, PlayerCombat owner, Vector2 position, Vector2 direction)
        {
            if (config.skillFrames == null || config.skillFrames.Length == 0) return null;
            var go = new GameObject("SharkShot");
            var shot = go.AddComponent<SharkShot>();
            shot.config = config;
            shot.owner = owner;
            shot.direction = direction.normalized;
            shot.sr = go.AddComponent<SpriteRenderer>();
            shot.sr.sortingOrder = 18;
            shot.sr.sprite = config.skillFrames[0];
            shot.sr.flipY = shot.direction.x < 0f; // bắn sang trái vẫn giữ bụng ở dưới
            float angle = Mathf.Atan2(shot.direction.y, shot.direction.x) * Mathf.Rad2Deg;
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            go.transform.localScale = Vector3.one * 0.3f;
            return shot;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            sr.sprite = config.skillFrames[(int)(age * Fps) % config.skillFrames.Length];

            float grow = Mathf.Lerp(0.3f, 1f, age / GrowTime);
            float step = config.skillSpeed * dt;
            Vector2 from = transform.position;

            if (fade >= 0f) // đang tan: nở ra và mờ dần
            {
                fade += dt;
                float t = fade / FadeTime;
                sr.color = new Color(1f, 1f, 1f, 1f - t);
                transform.localScale = Vector3.one * (grow * (1f + 0.25f * t));
                transform.position = from + direction * (step * (1f - t));
                if (t >= 1f) Destroy(gameObject);
                return;
            }

            transform.localScale = Vector3.one * grow;
            transform.position = from + direction * step;
            travelled += step;

            // Quét từ chỗ cũ (lần đầu từ thân người) tới đầu cá ở chỗ mới.
            Vector2 start = travelled <= step ? (Vector2)owner.transform.position : from;
            Vector2 nose = from + direction * (step + NoseOffset * grow);
            float distance = Vector2.Distance(start, nose);
            Vector2 way = (nose - start) / Mathf.Max(distance, 0.0001f);

            Strike(start, way, distance);
            if (HitsWall(start, way, distance) || travelled >= config.skillRange) fade = 0f;
        }

        private void Strike(Vector2 start, Vector2 way, float distance)
        {
            int count = Physics2D.CircleCast(start, config.skillRadius, way, ContactFilter2D.noFilter, Hits, distance);
            for (int i = 0; i < count; i++)
            {
                Collider2D other = Hits[i].collider;
                if (other.transform.IsChildOf(owner.transform)) continue;
                var target = other.GetComponentInParent<IDamageable>();
                if (target == null || !struck.Add(target)) continue;
                Vector2 point = Hits[i].distance > 0f ? Hits[i].point : start;
                if (target is ISkillTarget breakable) breakable.TakeSkill(config.skillDamage, point);
                else target.TakeDamage(config.skillDamage, point);
                HitEffect.Spawn(config.impactSprite, point, 2f);
                if (!(target is IMeleeTarget)) owner.NotifyHit(config);
            }
        }

        // Tường dùng tia mảnh: bắn sát sàn không bị tan ngay.
        private bool HitsWall(Vector2 start, Vector2 way, float distance)
        {
            int count = Physics2D.Raycast(start, way, ContactFilter2D.noFilter, Hits, distance);
            for (int i = 0; i < count; i++)
            {
                Collider2D other = Hits[i].collider;
                if (other.isTrigger || other.transform.IsChildOf(owner.transform)) continue;
                if (other.GetComponentInParent<IDamageable>() == null) return true;
            }
            return false;
        }
    }
}
