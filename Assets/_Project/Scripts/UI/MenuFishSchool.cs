using System.Collections.Generic;
using UnityEngine;

namespace Invasion.UI
{
    /// <summary>
    /// UI-MENU-01: bóng cá bơi ngang phía xa sau menu (sprite cá tô tối, nhỏ, mờ). Bơi hết màn thì quay lại từ mép kia
    /// với độ sâu/tốc độ mới. Chỉ là trang trí.
    /// </summary>
    public class MenuFishSchool : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private int count = 7;
        [SerializeField] private Vector2 speedRange = new Vector2(0.6f, 1.4f);
        [SerializeField] private Vector2 scaleRange = new Vector2(0.25f, 0.55f);
        [Tooltip("Khoảng Y (so với camera) cá xuất hiện.")]
        [SerializeField] private Vector2 heightRange = new Vector2(-3.5f, 3.2f);
        [SerializeField] private Color tint = new Color(0.05f, 0.16f, 0.26f, 0.75f);
        [SerializeField] private int sortingOrder = -70;
        [SerializeField] private float framesPerSecond = 9f;

        private class Fish
        {
            public SpriteRenderer sr;
            public float speed, wobble, phase;
            public int dir;
        }

        private readonly List<Fish> fish = new List<Fish>();
        private Camera cam;

        private void Start()
        {
            cam = Camera.main;
            if (frames == null || frames.Length == 0 || cam == null)
            {
                enabled = false;
                return;
            }
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject($"Fish_{i}");
                go.transform.SetParent(transform, false);
                var f = new Fish { sr = go.AddComponent<SpriteRenderer>() };
                f.sr.sortingOrder = sortingOrder;
                f.sr.color = tint;
                fish.Add(f);
                Respawn(f, scatter: true);
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
            float halfW = cam.orthographicSize * cam.aspect + 2f;
            float camX = cam.transform.position.x;
            foreach (var f in fish)
            {
                var p = f.sr.transform.position;
                p.x += f.dir * f.speed * dt;
                p.y += Mathf.Sin(t * f.wobble + f.phase) * 0.15f * dt;
                f.sr.transform.position = p;
                f.sr.sprite = frames[(int)(t * framesPerSecond + f.phase * 10f) % frames.Length];
                if ((f.dir > 0 && p.x > camX + halfW) || (f.dir < 0 && p.x < camX - halfW)) Respawn(f, scatter: false);
            }
        }

        private void Respawn(Fish f, bool scatter)
        {
            float halfW = cam.orthographicSize * cam.aspect + 2f;
            Vector3 c = cam.transform.position;
            f.dir = Random.value < 0.5f ? 1 : -1;
            f.speed = Random.Range(speedRange.x, speedRange.y);
            f.wobble = Random.Range(0.6f, 1.4f);
            f.phase = Random.value * 10f;
            float s = Random.Range(scaleRange.x, scaleRange.y);
            f.sr.transform.localScale = new Vector3(s, s, 1f);
            f.sr.flipX = f.dir < 0; // ảnh cá quay sang phải
            // Cá nhỏ (xa) nhạt hơn.
            var col = tint;
            col.a = tint.a * Mathf.InverseLerp(scaleRange.x * 0.6f, scaleRange.y, s);
            f.sr.color = col;
            float x = scatter ? Random.Range(-halfW, halfW) : -f.dir * halfW;
            f.sr.transform.position = new Vector3(c.x + x, c.y + Random.Range(heightRange.x, heightRange.y), 0f);
        }
    }
}
