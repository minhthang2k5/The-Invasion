using UnityEngine;

namespace Invasion.World
{
    // Hình của dòng nước đẩy ngược ở khe dash (kiểu "bọt khí cuốn"): bọt lao sang trái, ra khỏi khe thì toè ra.
    public class CurrentBubbles : MonoBehaviour
    {
        [SerializeField] private Sprite bubble;
        [SerializeField] private Material material;
        [SerializeField] private int count = 220;
        [Tooltip("Dài x cao của dòng chảy (unit), tâm ở object này.")]
        [SerializeField] private Vector2 size = new Vector2(11f, 2.2f);
        [Tooltip("Từ đoạn này về bên trái thì bọt toè ra (unit so với tâm).")]
        [SerializeField] private float mouth = -3f;
        [SerializeField] private float speed = 6f;
        [SerializeField] private int sortingOrder = 14;

        private SpriteRenderer[] items;
        private Vector4[] data; // vị trí đầu, độ cao, cỡ, hệ số nhanh chậm

        private void Start()
        {
            items = new SpriteRenderer[count];
            data = new Vector4[count];
            var random = new System.Random(9);
            float Next() => (float)random.NextDouble();
            for (int i = 0; i < count; i++)
            {
                var sr = new GameObject("Bubble").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(transform, false);
                sr.sprite = bubble;
                sr.sharedMaterial = material;
                sr.sortingOrder = sortingOrder;
                items[i] = sr;
                data[i] = new Vector4(Next() * size.x, (Next() - 0.5f) * size.y, Mathf.Lerp(0.07f, 0.3f, Next() * Next()), Next() < 0.35f ? 1.5f : 1f);
            }
        }

        private void Update()
        {
            float time = Time.time;
            float left = -size.x * 0.5f;
            for (int i = 0; i < count; i++)
            {
                Vector4 d = data[i];
                float x = left + Mathf.Repeat(d.x - time * speed * d.w, size.x);
                float out01 = Mathf.Clamp01((mouth - x) / Mathf.Max(0.01f, mouth - left));
                float y = d.y * (1f + 1.6f * out01 * out01) + Mathf.Sin(time * 7f + i) * 0.06f;
                items[i].transform.localPosition = new Vector3(x, y, 0f);
                // Bọt kéo dài theo chiều chảy.
                float scale = d.z / bubble.bounds.size.x;
                items[i].transform.localScale = new Vector3(scale * 1.35f, scale, 1f);
                float fade = Mathf.Clamp01((size.x * 0.5f - x) / 1.5f) * (1f - out01);
                items[i].color = new Color(1f, 1f, 1f, fade * 0.95f);
            }
        }
    }
}
