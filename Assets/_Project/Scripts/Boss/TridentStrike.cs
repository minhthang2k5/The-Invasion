using UnityEngine;

namespace Invasion.Boss
{
    // BOSS-01: một cây đinh ba nước rơi. Vòng đỏ trên sàn bám theo người chơi, khoá lại sát lúc rơi, rồi rơi xuống, gây sát thương tại khoảnh khắc cắm xuống, rồi tan.
    // Hình: nước cuộn quanh thân (spritesheet), rơi để lại bóng mờ và giọt nước; cắm sàn thì nước phụt lên, sóng loang ra, thân rung.
    public class TridentStrike : MonoBehaviour
    {
        private enum Phase { Warn, Fall, Stuck }

        private SpriteRenderer trident, warn;
        private Phase phase;
        private float x, floorY, spawnHeight, width, height, damage, warnTime, fallTime, linger, t, volume, lockTime, trackSpeed;
        private System.Func<float> aim;
        private AudioSource source;
        private AudioClip impactSound;
        private Sprite[] frames;
        private WaterSpray spray;
        private float fps, age, ghostTimer, dropTimer;

        /// <param name="aim">Toạ độ x muốn cắm, đọc lại mỗi frame cho tới lúc khoá.</param>
        /// <param name="lockTime">Vòng cảnh báo đứng yên trong chừng này giây cuối của warnTime.</param>
        /// <param name="warnTime">Tổng thời gian cảnh báo trước khi cây này bắt đầu rơi (đã gồm độ so le).</param>
        public static void Fire(Sprite[] frames, float fps, System.Func<float> aim, float floorY,
            float warnTime, float lockTime, float trackSpeed, float fallTime,
            float spawnHeight, float width, float height, float damage, float linger,
            AudioSource source = null, AudioClip impactSound = null, float volume = 1f)
        {
            var go = new GameObject("TridentStrike");
            var strike = go.AddComponent<TridentStrike>();
            float x = aim();
            strike.aim = aim;
            strike.lockTime = lockTime;
            strike.trackSpeed = trackSpeed;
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
            strike.frames = frames;
            strike.fps = fps;
            strike.spray = WaterSpray.Create(go);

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
            strike.trident.sprite = frames[0];
            strike.trident.flipY = true;
            strike.trident.sortingOrder = 14;
            strike.trident.enabled = false;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            t += dt;
            if (phase != Phase.Warn)
            {
                age += dt;
                trident.sprite = frames[(int)(age * fps) % frames.Length];
            }

            switch (phase)
            {
                case Phase.Warn:
                {
                    float p = Mathf.Clamp01(t / warnTime);
                    float locked = lockTime > 0f ? Mathf.Clamp01((t - (warnTime - lockTime)) / lockTime) : 0f;
                    if (locked <= 0f) x = Mathf.MoveTowards(x, aim(), trackSpeed * dt);
                    warn.transform.position = new Vector3(x, floorY + 0.05f, 0f);
                    if (locked <= 0f)
                    {
                        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 18f);
                        warn.color = new Color(1f, 0.45f, 0.2f, (0.25f + 0.45f * p) * (0.7f + 0.3f * pulse));
                    }
                    else
                    {
                        // Đã khoá: vòng loé đỏ rực và thu về đúng bề rộng trúng đòn. Đây là lúc phải né.
                        warn.color = Color.Lerp(new Color(1f, 0.85f, 0.7f, 1f), new Color(1f, 0.12f, 0.1f, 1f), locked * 2f);
                        warn.transform.localScale = new Vector3(width / 4f * Mathf.Lerp(1.5f, 1.05f, locked * 2f), 1f, 1f);
                    }
                    if (t >= warnTime)
                    {
                        phase = Phase.Fall;
                        t = 0f;
                        trident.transform.position = new Vector3(x, floorY + spawnHeight, 0f);
                        trident.enabled = true;
                    }
                    break;
                }
                case Phase.Fall:
                {
                    float k = Mathf.Clamp01(t / fallTime);
                    float y = Mathf.Lerp(floorY + spawnHeight, floorY, k * k);
                    trident.transform.position = new Vector3(x, y, 0f);
                    Trail(dt, y);
                    if (k >= 1f)
                    {
                        phase = Phase.Stuck;
                        t = 0f;
                        Splash();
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
                    // Thân rung rồi đứng yên (xoay quanh mũi cắm); vòng cảnh báo thành sóng nước loang ra.
                    trident.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 55f) * 3f * Mathf.Exp(-9f * t));
                    float ring = Mathf.Clamp01(t / 0.4f);
                    warn.color = new Color(0.6f, 0.93f, 1f, 0.9f * (1f - ring));
                    warn.transform.localScale = new Vector3(width / 4f * Mathf.Lerp(0.8f, 3.4f, ring), Mathf.Lerp(0.6f, 1.6f, ring), 1f);
                    if (t >= linger) Destroy(gameObject);
                    break;
                }
            }
        }

        private void Trail(float dt, float tipY)
        {
            if ((ghostTimer -= dt) <= 0f)
            {
                ghostTimer = 0.035f;
                spray.Ghost(trident.sprite, trident.transform, 0.28f, 0.2f, true, 13);
            }
            for (dropTimer -= dt; dropTimer <= 0f; dropTimer += 0.012f)
            {
                var at = new Vector2(x + Random.Range(-0.8f, 0.8f), tipY + Random.Range(0.3f, 5f));
                spray.Drop(at, new Vector2(Random.Range(-1f, 1f), Random.Range(-2f, 3f)), Random.Range(0.06f, 0.16f), Random.Range(0.25f, 0.5f));
            }
        }

        // Nước phụt lên hai bên chỗ cắm: giọt ở giữa bay cao, giọt ở rìa bay xa.
        private void Splash()
        {
            for (int i = 0; i < 60; i++)
            {
                float side = Random.Range(-1f, 1f);
                var velocity = new Vector2(side * Random.Range(3f, 9f), Random.Range(3f, 13f) * (1.15f - Mathf.Abs(side)));
                spray.Drop(new Vector2(x + side * width * 0.4f, floorY + 0.1f), velocity, Random.Range(0.08f, 0.26f), Random.Range(0.35f, 0.85f));
            }
        }
    }
}
