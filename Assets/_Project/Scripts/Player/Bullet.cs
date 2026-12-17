using System.Collections.Generic;
using Invasion.Data;
using Invasion.World;
using UnityEngine;

namespace Invasion.Player
{
    // MEC-05: viên đạn bay thẳng, quét CircleCast mỗi frame để không xuyên vật mỏng. Dùng lại qua pool.
    public class Bullet : MonoBehaviour
    {
        private static readonly Stack<Bullet> Pool = new Stack<Bullet>();
        private static readonly RaycastHit2D[] Hits = new RaycastHit2D[16];

        private SpriteRenderer sr;
        private WeaponConfig config;
        private Transform owner;
        private Vector2 direction;
        private float travelled;
        private float damage;
        private Sprite impact;

        /// <param name="damage">Sát thương viên này; âm = lấy WeaponConfig.damage (đã nhân nâng cấp thì truyền vào).</param>
        /// <param name="projectile">Hình đạn thay cho WeaponConfig.projectileSprite (vd màu theo bậc súng); null = mặc định.</param>
        /// <param name="impactOverride">Hình tia nổ thay cho WeaponConfig.impactSprite; null = mặc định.</param>
        public static void Fire(WeaponConfig config, Transform owner, Vector2 position, Vector2 direction, float damage = -1f,
            Sprite projectile = null, Sprite impactOverride = null)
        {
            Bullet bullet = null;
            while (Pool.Count > 0 && bullet == null) bullet = Pool.Pop(); // bỏ viên đã bị hủy khi đổi scene
            if (bullet == null)
            {
                var go = new GameObject("Bullet");
                bullet = go.AddComponent<Bullet>();
                bullet.sr = go.AddComponent<SpriteRenderer>();
                bullet.sr.sortingOrder = 15;
            }
            bullet.config = config;
            bullet.owner = owner;
            bullet.direction = direction.normalized;
            bullet.travelled = 0f;
            bullet.damage = damage >= 0f ? damage : config.damage;
            bullet.sr.sprite = projectile != null ? projectile : config.projectileSprite;
            bullet.impact = impactOverride != null ? impactOverride : config.impactSprite;
            bullet.transform.SetPositionAndRotation(position,
                Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
            bullet.gameObject.SetActive(true);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPool() => Pool.Clear();

        private void Update()
        {
            float step = config.projectileSpeed * Time.deltaTime;
            if (step <= 0f) return;

            // Frame đầu quét lùi về thân người để không bắn xuyên tường khi đứng sát.
            Vector2 start = travelled <= 0f ? (Vector2)owner.position : (Vector2)transform.position;
            float distance = travelled <= 0f ? Vector2.Distance(start, transform.position) + step : step;
            int count = Physics2D.CircleCast(start, config.projectileRadius, direction, ContactFilter2D.noFilter, Hits, distance);

            for (int i = 0; i < count; i++) // đã sắp theo khoảng cách
            {
                Collider2D other = Hits[i].collider;
                if (other.transform.IsChildOf(owner)) continue;
                var target = other.GetComponentInParent<IDamageable>();
                if (target == null && other.isTrigger) continue; // vùng an toàn, dòng chảy...

                Vector2 point = Hits[i].distance > 0f ? Hits[i].point : start;
                if (target != null)
                {
                    target.TakeDamage(damage, point);
                    // Trúng giáp thì quái tự kêu tiếng đỡ, không phát tiếng trúng thịt của súng.
                    if (!(target is IMeleeTarget) && owner.TryGetComponent(out PlayerCombat combat)) combat.NotifyHit(config);
                }
                HitEffect.Spawn(impact, point, target != null ? 1f : 0.6f);
                Release();
                return;
            }

            transform.position += (Vector3)(direction * step);
            travelled += step;
            if (travelled < config.range) return;
            HitEffect.Spawn(impact, transform.position, 0.35f, 0.5f); // hết tầm
            Release();
        }

        private void Release()
        {
            gameObject.SetActive(false);
            Pool.Push(this);
        }
    }
}
