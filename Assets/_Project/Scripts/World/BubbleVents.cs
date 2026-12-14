using UnityEngine;

namespace Invasion.World
{
    // ART-ENV-B1: chuỗi bong bóng phun lên từ khe đá, lắc nhẹ và tan dần.
    public class BubbleVents : MonoBehaviour
    {
        [SerializeField] private Sprite bubble;
        [SerializeField] private Material material;
        [SerializeField] private Vector2[] vents;
        [SerializeField] private int perVent = 9;
        [Tooltip("Unit bong bóng bay lên trước khi tan.")]
        [SerializeField] private float height = 3.5f;
        [SerializeField] private float speed = 0.9f;
        [SerializeField] private int sortingOrder = 14;

        private SpriteRenderer[] items;
        private float[] seeds;

        private void Start()
        {
            items = new SpriteRenderer[vents.Length * perVent];
            seeds = new float[items.Length];
            var random = new System.Random(3);
            for (int i = 0; i < items.Length; i++)
            {
                var sr = new GameObject("Bubble").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(transform, false);
                sr.sprite = bubble;
                sr.sharedMaterial = material;
                sr.sortingOrder = sortingOrder;
                items[i] = sr;
                seeds[i] = (float)random.NextDouble();
            }
        }

        private void Update()
        {
            float time = Time.time;
            for (int i = 0; i < items.Length; i++)
            {
                int vent = i / perVent;
                float seed = seeds[i];
                // Mỗi khe nghỉ một lúc giữa hai đợt phun.
                float life = Mathf.Repeat(time * speed / height + (i % perVent) / (float)perVent * 0.5f + vent * 0.37f, 1.6f);
                bool alive = life < 1f;
                items[i].enabled = alive;
                if (!alive) continue;
                float x = vents[vent].x + Mathf.Sin(time * 3f + seed * 20f) * 0.12f * (0.3f + life) + (seed - 0.5f) * 0.25f;
                float y = vents[vent].y + life * height * (0.75f + seed * 0.5f);
                items[i].transform.position = new Vector3(x, y, 0f);
                float size = Mathf.Lerp(0.06f, 0.2f, seed) * (0.6f + life * 0.6f);
                items[i].transform.localScale = Vector3.one * (size / bubble.bounds.size.x);
                items[i].color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - life) * 2.5f) * 0.85f);
            }
        }
    }
}
