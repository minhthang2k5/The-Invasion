using UnityEngine;

namespace Invasion.World
{
    // ART-ENV-B1: bóng một con cá lồng đèn khổng lồ bơi chậm qua bể nước phía sau lâu đài, chỉ cái đèn là sáng.
    // Mỗi lượt đi hết đường bơi, nghỉ ngắn rồi bơi ngược lại (cá tự lật theo hướng), luôn chỉ một con. Chỉ là hình: không collider.
    public class BackgroundAngler : MonoBehaviour
    {
        [Tooltip("Các khung quẫy đuôi (lặp một nhịp), cá quay sang phải.")]
        [SerializeField] private Sprite[] frames;
        [Tooltip("Vị trí bóng đèn so với tâm ảnh ở từng khung (unit, y hướng lên).")]
        [SerializeField] private Vector2[] lure;
        [SerializeField] private Sprite halo;
        [SerializeField] private Material material;
        [Tooltip("Đầu và cuối đường bơi (tọa độ thế giới).")]
        [SerializeField] private Vector2 from;
        [SerializeField] private Vector2 to;
        [SerializeField] private float speed = 3.2f;
        [Tooltip("Giây nghỉ giữa hai lượt bơi.")]
        [SerializeField] private float pause = 3f;
        [SerializeField] private float firstDelay = 1.5f;
        [SerializeField] private float framesPerSecond = 7f;
        [Range(0f, 1f)] [SerializeField] private float bodyAlpha = 0.62f;
        [SerializeField] private float bob = 0.9f;
        [SerializeField] private int bodyOrder = -31;

        private SpriteRenderer body, lamp, core;
        private float progress, wait, clock;
        private bool reverse;

        private void Start()
        {
            body = Make("Body", frames[0], bodyOrder, 1f);
            lamp = Make("Lamp", halo, bodyOrder + 6, 1f);
            core = Make("LampCore", halo, bodyOrder + 7, 1f);
            lamp.transform.localScale = Vector3.one * 1.3f;
            core.transform.localScale = Vector3.one * 0.3f;
            lamp.color = new Color(0.45f, 1f, 0.88f, 0f);
            core.color = new Color(0.9f, 1f, 0.97f, 0f);
            wait = firstDelay;
            SetVisible(false);
        }

        private SpriteRenderer Make(string name, Sprite sprite, int order, float alpha)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            sr.sprite = sprite;
            sr.sharedMaterial = material;
            sr.sortingOrder = order;
            sr.color = new Color(1f, 1f, 1f, alpha);
            return sr;
        }

        private void SetVisible(bool on) => body.enabled = lamp.enabled = core.enabled = on;

        private void Update()
        {
            if (frames == null || frames.Length == 0) return;
            clock += Time.deltaTime;
            if (wait > 0f)
            {
                wait -= Time.deltaTime;
                if (wait <= 0f) { progress = 0f; SetVisible(true); }
                else return;
            }

            float length = Mathf.Max(0.01f, Vector2.Distance(from, to));
            progress += speed * Time.deltaTime / length;
            if (progress >= 1f) { SetVisible(false); wait = pause; reverse = !reverse; return; }

            Vector2 at = (reverse ? Vector2.Lerp(to, from, progress) : Vector2.Lerp(from, to, progress)) + Vector2.up * (Mathf.Sin(clock * 0.45f) * bob);
            int index = (int)(clock * framesPerSecond) % frames.Length;
            body.sprite = frames[index];
            body.transform.position = at;
            body.flipX = reverse;
            Vector2 offset = lure != null && index < lure.Length ? lure[index] : Vector2.zero;
            if (reverse) offset.x = -offset.x;
            Vector2 lampAt = at + offset;
            lamp.transform.position = core.transform.position = lampAt;

            // hiện dần ở đầu đường bơi và khuất dần ở cuối
            float fade = Mathf.Clamp01(Mathf.Min(progress, 1f - progress) / 0.08f);
            body.color = new Color(1f, 1f, 1f, bodyAlpha * fade);
            float flicker = 0.85f + 0.15f * Mathf.Sin(clock * 3.1f) * Mathf.Sin(clock * 1.3f + 1f);
            lamp.color = new Color(0.45f, 1f, 0.88f, 0.4f * flicker * fade);
            core.color = new Color(0.9f, 1f, 0.97f, 0.85f * flicker * fade);
        }
    }
}
