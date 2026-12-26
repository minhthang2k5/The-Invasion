using UnityEngine;

namespace Invasion.Boss
{
    // BOSS-01: đinh ba nước khổng lồ của đòn đâm. Lúc boss lấy đà: giọt nước xoáy tụ về tay cầm (báo trước).
    // Lúc đâm: phóng vụt ra theo hướng đã khoá, để lại bóng mờ, nổ nước ở cuối tầm rồi tan. Chỉ là hình; sát thương do MermaidBossP1 tính.
    public class WaterLance : MonoBehaviour
    {
        private const float ExtendTime = 0.09f, HoldTime = 0.16f, FadeTime = 0.22f, Fps = 24f;

        private Sprite[] frames;
        private SpriteRenderer lance, ring;
        private WaterSpray spray;
        private Transform body;
        private Vector2 start, direction;
        private float grip, reach, t, age, ghostTimer, dropTimer;
        private bool stabbing, burst;

        private Vector2 Origin => body.position + body.up * grip;   // nghiêng theo thân boss

        /// <param name="grip">Tay cầm đinh ba cao hơn tâm thân boss bao nhiêu.</param>
        /// <param name="width">Bề rộng ba nhánh (unit), bằng bề rộng vùng trúng đòn.</param>
        public static WaterLance Gather(Sprite[] frames, Transform body, float grip, float width)
        {
            var go = new GameObject("WaterLance");
            var water = go.AddComponent<WaterLance>();
            water.frames = frames;
            water.body = body;
            water.grip = grip;
            water.spray = WaterSpray.Create(go);

            // Ảnh gốc: ba nhánh hướng lên, pivot ở mũi. Ba nhánh rộng khoảng 0,374 chiều cao ảnh.
            var l = new GameObject("Lance");
            l.transform.SetParent(go.transform, false);
            water.lance = l.AddComponent<SpriteRenderer>();
            water.lance.sprite = frames[0];
            water.lance.sortingOrder = 14;
            water.lance.enabled = false;
            l.transform.localScale = Vector3.one * (width / (frames[0].bounds.size.y * 0.374f));

            var r = new GameObject("Shockwave");
            r.transform.SetParent(go.transform, false);
            water.ring = r.AddComponent<SpriteRenderer>();
            water.ring.sprite = BossFx.Ellipse;
            water.ring.sortingOrder = 15;
            water.ring.enabled = false;
            return water;
        }

        /// <summary>Phóng ra: mũi đi tới cách tay cầm đúng reach unit theo direction.</summary>
        public void Stab(Vector2 stabDirection, float stabReach)
        {
            stabbing = true;
            t = 0f;
            start = Origin;
            direction = stabDirection.normalized;
            reach = stabReach;
            lance.enabled = true;
            lance.transform.rotation = Quaternion.FromToRotation(Vector3.up, direction);
            lance.transform.position = start + direction * (reach * 0.35f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (body == null) { Destroy(gameObject); return; }
            t += dt;
            if (!stabbing) { Swirl(dt); return; }

            age += dt;
            lance.sprite = frames[(int)(age * Fps) % frames.Length];
            float k = Mathf.Clamp01(t / ExtendTime);
            Vector2 tip = start + direction * (reach * Mathf.Lerp(0.35f, 1f, 1f - (1f - k) * (1f - k)));
            float after = t - ExtendTime;
            if (after > 0f) tip += direction * (Mathf.Sin(after * 70f) * 0.12f * Mathf.Exp(-12f * after)); // rung nhẹ khi khựng ở cuối tầm
            lance.transform.position = tip;

            if (k < 1f || after < 0.05f)
            {
                if ((ghostTimer -= dt) <= 0f)
                {
                    ghostTimer = 0.02f;
                    spray.Ghost(lance.sprite, lance.transform, 0.3f, 0.2f, false, 13);
                }
                Vector2 side = new Vector2(-direction.y, direction.x);
                for (dropTimer -= dt; dropTimer <= 0f; dropTimer += 0.004f)
                    spray.Drop(tip - direction * Random.Range(0f, reach * 0.6f) + side * Random.Range(-0.6f, 0.6f),
                        direction * Random.Range(1f, 6f) + side * Random.Range(-2f, 2f), Random.Range(0.06f, 0.16f), Random.Range(0.25f, 0.5f));
            }
            if (k >= 1f && !burst) Burst(tip);
            if (burst)
            {
                float open = Mathf.Clamp01(after / 0.3f);
                ring.color = new Color(0.65f, 0.95f, 1f, 0.9f * (1f - open));
                ring.transform.localScale = new Vector3(Mathf.Lerp(0.2f, 1f, open), Mathf.Lerp(0.4f, 0.9f, open), 1f);
            }
            float fade = Mathf.Clamp01(1f - (after - HoldTime) / FadeTime);
            lance.color = new Color(1f, 1f, 1f, fade);
            if (fade <= 0f) Destroy(gameObject);
        }

        // Giọt nước hiện ra trên vòng tròn quanh chỗ tụ, vừa xoáy vừa hút vào; càng gần lúc đâm càng dày.
        private void Swirl(float dt)
        {
            float interval = Mathf.Lerp(0.014f, 0.004f, Mathf.Clamp01(t / 0.6f));
            for (dropTimer -= dt; dropTimer <= 0f; dropTimer += interval)
            {
                float a = Random.value * Mathf.PI * 2f;
                var radial = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float radius = Random.Range(1.3f, 2.2f);
                Vector2 velocity = -radial * (radius * 3.4f) + new Vector2(-radial.y, radial.x) * 2.5f; // lực cản 3/giây nên quãng đi ~ vận tốc / 3
                spray.Drop(Origin + radial * radius, velocity, Random.Range(0.08f, 0.18f), Random.Range(0.4f, 0.6f));
            }
        }

        private void Burst(Vector2 tip)
        {
            burst = true;
            ring.enabled = true;
            ring.transform.SetPositionAndRotation(tip - direction * 0.4f, Quaternion.FromToRotation(Vector3.up, direction));
            Vector2 side = new Vector2(-direction.y, direction.x);
            for (int i = 0; i < 45; i++)
            {
                float spread = Random.Range(-1f, 1f);
                spray.Drop(tip + side * (spread * 0.6f), direction * (Random.Range(2f, 11f) * (1.1f - Mathf.Abs(spread))) + side * (spread * Random.Range(3f, 8f)),
                    Random.Range(0.08f, 0.24f), Random.Range(0.3f, 0.75f));
            }
        }
    }
}
