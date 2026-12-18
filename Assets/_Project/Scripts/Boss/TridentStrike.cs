using UnityEngine;

namespace Invasion.Boss
{
    // BOSS-01: một cây đinh ba nước rơi. Báo trước bằng vòng đỏ trên sàn, rơi xuống, gây sát thương tại khoảnh khắc cắm xuống, rồi tan.
    public class TridentStrike : MonoBehaviour
    {
        private enum Phase { Warn, Fall, Stuck }

        private SpriteRenderer trident, warn;
        private Phase phase;
        private float x, floorY, spawnHeight, width, height, damage, warnTime, fallTime, linger, t, volume;
        private AudioSource source;
        private AudioClip impactSound;

        /// <param name="warnTime">Tổng thời gian cảnh báo trước khi cây này bắt đầu rơi (đã gồm độ so le).</param>
        public static void Fire(Sprite tridentSprite, float x, float floorY, float warnTime, float fallTime,
            float spawnHeight, float width, float height, float damage, float linger,
            AudioSource source = null, AudioClip impactSound = null, float volume = 1f)
        {
            var go = new GameObject("TridentStrike");
            var strike = go.AddComponent<TridentStrike>();
            strike.x = x;
            strike.floorY = floorY;
            strike.warnTime = warnTime;
            strike.fallTime = Mathf.Max(0.05f, fallTime);
            strike.spawnHeight = spawnHeight;
            strike.width = width;
            strike.height = height;
            strike.damage = damage;
            strike.linger = linger;
            strike.source = source;
            strike.impactSound = impactSound;
            strike.volume = volume;

            // Vòng cảnh báo trên sàn.
            var w = new GameObject("Warning");
            w.transform.SetParent(go.transform, false);
            w.transform.position = new Vector3(x, floorY + 0.05f, 0f);
            w.transform.localScale = new Vector3(width / 4f * 1.5f, 1f, 1f);
            strike.warn = w.AddComponent<SpriteRenderer>();
            strike.warn.sprite = BossFx.Ellipse;
            strike.warn.sortingOrder = 6;
            strike.warn.color = new Color(1f, 0.3f, 0.2f, 0f);

            // Đinh ba: pivot ở đầu ba nhánh (đỉnh ảnh); lật dọc để ba nhánh hướng xuống, mũi cắm vào đúng điểm đặt.
            var t = new GameObject("Trident");
            t.transform.SetParent(go.transform, false);
            strike.trident = t.AddComponent<SpriteRenderer>();
            strike.trident.sprite = tridentSprite;
            strike.trident.flipY = true;
            strike.trident.sortingOrder = 14;
            strike.trident.enabled = false;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            t += dt;

            switch (phase)
            {
                case Phase.Warn:
                {
                    float p = Mathf.Clamp01(t / warnTime);
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 18f);
                    warn.color = new Color(1f, 0.3f, 0.2f, (0.25f + 0.65f * p) * (0.7f + 0.3f * pulse));
                    if (t >= warnTime)
                    {
                        phase = Phase.Fall;
                        t = 0f;
                        trident.enabled = true;
                    }
                    break;
                }
                case Phase.Fall:
                {
                    float k = Mathf.Clamp01(t / fallTime);
                    float y = Mathf.Lerp(floorY + spawnHeight, floorY, k * k);
                    trident.transform.position = new Vector3(x, y, 0f);
                    if (k >= 1f)
                    {
                        phase = Phase.Stuck;
                        t = 0f;
                        // Khoảnh khắc cắm xuống: cột sát thương từ sàn lên.
                        BossFx.HitPlayerInBox(new Vector2(x, floorY + height * 0.5f), new Vector2(width, height), damage);
                        if (source != null && impactSound != null)
                        {
                            source.pitch = 1f;
                            source.PlayOneShot(impactSound, volume);
                        }
                    }
                    break;
                }
                case Phase.Stuck:
                {
                    float fade = Mathf.Clamp01(1f - Mathf.Max(0f, t - linger * 0.5f) / (linger * 0.5f));
                    trident.color = new Color(1f, 1f, 1f, fade);
                    warn.color = new Color(1f, 0.3f, 0.2f, 0f);
                    if (t >= linger) Destroy(gameObject);
                    break;
                }
            }
        }
    }
}
