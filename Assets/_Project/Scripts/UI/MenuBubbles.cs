using System.Collections.Generic;
using UnityEngine;

namespace Invasion.UI
{
    /// <summary>
    /// UI-MENU-01: bong bóng nổi lên lắc lư trong cảnh menu. Một phần bong bóng thoát ra từ một điểm (bình khí của thợ lặn),
    /// phần còn lại rải ngẫu nhiên theo chiều ngang màn hình.
    /// </summary>
    public class MenuBubbles : MonoBehaviour
    {
        [SerializeField] private Sprite sprite;
        [SerializeField] private int count = 26;
        [SerializeField] private Vector2 riseSpeed = new Vector2(0.5f, 1.3f);
        [SerializeField] private Vector2 sizeRange = new Vector2(0.35f, 1.3f); // hệ số scale (ảnh 64 px, PPU 256 → 0,25 unit)
        [SerializeField] private Color color = new Color(0.75f, 0.92f, 1f, 0.55f);
        [SerializeField] private int sortingOrder = -60;
        [Tooltip("Tùy chọn: điểm thả bong bóng (vd bình khí người thợ lặn).")]
        [SerializeField] private Transform emitter;
        [Range(0f, 1f)] [SerializeField] private float emitterShare = 0.35f;

        private class Bubble
        {
            public SpriteRenderer sr;
            public float speed, sway, phase, baseX;
        }

        private readonly List<Bubble> bubbles = new List<Bubble>();
        private Camera cam;

        private void Start()
        {
            cam = Camera.main;
            if (sprite == null || cam == null)
            {
                enabled = false;
                return;
            }
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject($"Bubble_{i}");
                go.transform.SetParent(transform, false);
                var b = new Bubble { sr = go.AddComponent<SpriteRenderer>() };
                b.sr.sprite = sprite;
                b.sr.sortingOrder = sortingOrder;
                bubbles.Add(b);
                Respawn(b, scatter: true);
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
            float top = cam.transform.position.y + cam.orthographicSize + 0.5f;
            foreach (var b in bubbles)
            {
                var p = b.sr.transform.position;
                p.y += b.speed * dt;
                p.x = b.baseX + Mathf.Sin(t * 1.7f + b.phase) * b.sway;
                b.sr.transform.position = p;
                // Mờ dần khi gần mép trên.
                var c = color;
                c.a *= Mathf.Clamp01((top - p.y) / 1.5f);
                b.sr.color = c;
                if (p.y > top) Respawn(b, scatter: false);
            }
        }

        private void Respawn(Bubble b, bool scatter)
        {
            float halfW = cam.orthographicSize * cam.aspect;
            float halfH = cam.orthographicSize;
            Vector3 c = cam.transform.position;
            bool fromEmitter = emitter != null && Random.value < emitterShare;
            b.speed = Random.Range(riseSpeed.x, riseSpeed.y);
            b.sway = Random.Range(0.05f, 0.25f);
            b.phase = Random.value * 10f;
            float s = Random.Range(sizeRange.x, sizeRange.y) * (fromEmitter ? 0.8f : 1f);
            b.sr.transform.localScale = new Vector3(s, s, 1f);
            Vector3 p;
            if (fromEmitter)
                p = emitter.position + new Vector3(Random.Range(-0.1f, 0.1f), scatter ? Random.Range(0f, halfH * 2f) : 0f, 0f);
            else
                p = new Vector3(c.x + Random.Range(-halfW, halfW),
                    scatter ? c.y + Random.Range(-halfH, halfH) : c.y - halfH - Random.Range(0.2f, 1.5f), 0f);
            b.baseX = p.x;
            b.sr.transform.position = p;
        }
    }
}
