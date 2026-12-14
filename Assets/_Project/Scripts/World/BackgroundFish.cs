using System;
using UnityEngine;

namespace Invasion.World
{
    // ART-ENV-B1: các đàn cá bóng đen ở xa. Mỗi đàn có đường bơi riêng cố định trong map (không theo người chơi):
    // bơi hết sang phải rồi khuất dần, sau đó một đàn khác bơi ngược sang trái.
    // Chỉ là hình: không collider, không ảnh hưởng gameplay.
    public class BackgroundFish : MonoBehaviour
    {
        [Serializable]
        public struct Lane
        {
            [Tooltip("Giữa đường bơi (tọa độ thế giới).")]
            public Vector2 center;
            [Tooltip("Đàn bơi từ center.x - halfWidth tới center.x + halfWidth.")]
            public float halfWidth;
            [Tooltip("Unit mỗi giây.")]
            public float speed;
            public int count;
            [Tooltip("Độ tản của đàn (unit).")]
            public Vector2 spread;
            [Tooltip("Chiều dài một con (unit).")]
            public float length;
            [Range(0f, 1f)] public float alpha;
            [Tooltip("Lệch pha 0..2 để các đàn không quay đầu cùng lúc.")]
            public float phase;

            public Lane(float x, float y, float halfWidth, float speed, int count, float length, float alpha, float phase)
            {
                center = new Vector2(x, y);
                this.halfWidth = halfWidth;
                this.speed = speed;
                this.count = count;
                spread = new Vector2(0.65f, 0.3f);
                this.length = length;
                this.alpha = alpha;
                this.phase = phase;
            }
        }

        private struct Fish
        {
            public SpriteRenderer renderer;
            public Vector2 offset;
            public float wobble;
            public int beat;
        }

        private const float FadeTime = 0.9f;   // giây hiện dần / khuất dần ở hai đầu đường bơi

        [Tooltip("Frame quẫy đuôi, cá quay sang phải.")]
        [SerializeField] private Sprite[] frames;
        // Đường bơi trong Base1: khoang trạm, khoảng rộng (cao và thấp), hốc rương, khoang oxy.
        [SerializeField] private Lane[] lanes =
        {
            new Lane(9f, 20.5f, 5.5f, 1.3f, 26, 0.24f, 0.75f, 0f),
            new Lane(30f, 21f, 11f, 1.8f, 42, 0.26f, 0.8f, 0.7f),
            new Lane(26f, 14f, 7f, 1.2f, 22, 0.2f, 0.6f, 1.4f),
            new Lane(42f, 5.5f, 4.5f, 0.9f, 18, 0.19f, 0.65f, 0.3f),
            new Lane(60f, 19f, 5f, 1.4f, 32, 0.23f, 0.75f, 1.1f),
        };
        [SerializeField] private float tailFps = 12.5f;
        [SerializeField] private int sortingOrder = -95;   // giữa lớp nước xa và lớp tàu đắm
        [SerializeField] private Material material;

        private Fish[][] fish;

        private void Start()
        {
            if (frames == null || frames.Length == 0)
            {
                enabled = false;
                return;
            }

            var random = new System.Random(7);
            float Next(float min, float max) => min + (float)random.NextDouble() * (max - min);
            fish = new Fish[lanes.Length][];
            for (int l = 0; l < lanes.Length; l++)
            {
                Lane lane = lanes[l];
                fish[l] = new Fish[lane.count];
                for (int i = 0; i < lane.count; i++)
                {
                    var sr = new GameObject("Fish").AddComponent<SpriteRenderer>();
                    sr.transform.SetParent(transform, false);
                    sr.sprite = frames[0];
                    sr.sortingOrder = sortingOrder;
                    if (material != null) sr.sharedMaterial = material;
                    float size = lane.length * Next(0.75f, 1.2f) / frames[0].bounds.size.x;
                    sr.transform.localScale = new Vector3(size, size, 1f);
                    fish[l][i] = new Fish
                    {
                        renderer = sr,
                        // Cộng hai số ngẫu nhiên: đàn dày ở giữa, thưa ở rìa.
                        offset = new Vector2((Next(-1f, 1f) + Next(-1f, 1f)) * lane.spread.x,
                            (Next(-1f, 1f) + Next(-1f, 1f)) * lane.spread.y * 0.75f),
                        wobble = Next(0f, Mathf.PI * 2f),
                        beat = random.Next(frames.Length),
                    };
                }
            }
        }

        private void Update()
        {
            float time = Time.time;
            int frame = (int)(time * tailFps);

            for (int l = 0; l < lanes.Length; l++)
            {
                Lane lane = lanes[l];
                float passTime = lane.halfWidth * 2f / Mathf.Max(0.1f, lane.speed);
                float turn = Mathf.Repeat(time / passTime + lane.phase, 2f);
                bool left = turn >= 1f;            // nửa sau: đàn khác bơi ngược lại
                float progress = turn % 1f;
                float way = left ? -1f : 1f;
                float head = lane.center.x + way * Mathf.Lerp(-lane.halfWidth, lane.halfWidth, progress);
                float fade = Mathf.Clamp01(Mathf.Min(progress, 1f - progress) * passTime / FadeTime);

                foreach (Fish one in fish[l])
                {
                    float x = head + one.offset.x + 0.1f * Mathf.Sin(time * 2f + one.wobble);
                    // Đàn lượt về đi thấp hơn một chút, đội hình lật dọc cho khác đàn lượt đi.
                    float y = lane.center.y + way * one.offset.y - (left ? 0.5f : 0f)
                        + 0.08f * Mathf.Sin(time * 2.6f + one.wobble)
                        + 0.16f * Mathf.Sin(progress * Mathf.PI * 2f + one.offset.x);
                    one.renderer.transform.position = new Vector3(x, y, 0f);
                    one.renderer.flipX = left;
                    one.renderer.color = new Color(1f, 1f, 1f, lane.alpha * fade);
                    one.renderer.sprite = frames[(frame + one.beat) % frames.Length];
                }
            }
        }
    }
}
