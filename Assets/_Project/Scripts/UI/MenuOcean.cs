using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// UI-MENU-01: nền biển sâu của menu chính: vân nước trôi, tia nắng lung linh, đàn cá, bóng cá mập bơi ngang,
    /// bong bóng nổi và quầng sáng quanh tên game. Toạ độ theo khung 1920x1080, gốc ở giữa màn.
    /// </summary>
    public class MenuOcean : MonoBehaviour
    {
        private const int BubbleCount = 80;

        [SerializeField] private RawImage causticsNear;
        [SerializeField] private RawImage causticsFar;
        [SerializeField] private Graphic raysA;
        [SerializeField] private Graphic raysB;
        [SerializeField] private RectTransform[] schools;
        [SerializeField] private float[] schoolDirections;
        [SerializeField] private MenuShark shark;
        [SerializeField] private RectTransform bubbleRoot;
        [SerializeField] private Sprite bubble;
        [SerializeField] private Graphic titleHalo;

        [Tooltip("Số giây để cá mập bơi hết một vòng.")]
        [SerializeField] private float sharkPeriod = 10.4f;
        [Tooltip("Số giây để đàn cá bơi hết một vòng.")]
        [SerializeField] private float schoolPeriod = 24f;

        private struct Bubble
        {
            public RectTransform rect;
            public float x, y, speed, phase;
        }

        private Bubble[] bubbles;
        private Vector2[] schoolHomes;
        private float sharkHeight, start;

        private void Awake()
        {
            start = Time.unscaledTime;
            sharkHeight = shark.rectTransform.anchoredPosition.y;
            schoolHomes = new Vector2[schools.Length];
            for (int i = 0; i < schools.Length; i++) schoolHomes[i] = schools[i].anchoredPosition;

            bubbles = new Bubble[BubbleCount];
            for (int i = 0; i < bubbles.Length; i++)
            {
                var go = new GameObject("Bubble", typeof(RectTransform));
                go.transform.SetParent(bubbleRoot, false);
                var image = go.AddComponent<Image>();
                image.sprite = bubble;
                image.raycastTarget = false;
                float big = Random.value;
                float radius = 0.8f + 6f * big * big * big;
                float size = radius > 3f ? radius * 4f : radius * 2.5f;
                image.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.35f, 0.75f, radius / 4f));
                var rect = image.rectTransform;
                rect.sizeDelta = new Vector2(size, size);
                bubbles[i] = new Bubble
                {
                    rect = rect,
                    x = Random.value - 0.5f,
                    y = Random.value,
                    speed = Random.Range(0.08f, 0.24f),
                    phase = Random.value * 6.28f,
                };
            }
        }

        private void Update()
        {
            float time = Time.unscaledTime - start;
            var area = ((RectTransform)transform).rect;

            Scroll(causticsNear, area.width, time * 0.014f, 0f);
            Scroll(causticsFar, area.width, -time * 0.011f, 0.37f);
            Shine(raysA, time, 0f, 28f);
            Shine(raysB, time, Mathf.PI, -36f);

            float period = Mathf.Max(2620f, area.width + 700f);
            for (int i = 0; i < schools.Length; i++)
            {
                float travelled = schoolHomes[i].x + area.width * 0.5f + schoolDirections[i] * time / schoolPeriod * period;
                float x = Mathf.Repeat(travelled + 350f, period) - 350f - area.width * 0.5f;
                schools[i].anchoredPosition = new Vector2(x, schoolHomes[i].y + 8f * Mathf.Sin(time * 1.6f + i * 2f));
            }

            // Cá mập bơi từ phải sang trái, hết màn thì vòng lại; lúc mở menu đã ở giữa màn.
            var body = shark.rectTransform;
            float reach = area.width * 0.5f + 80f + body.rect.width * 0.5f;
            float lap = Mathf.Repeat(time / sharkPeriod + 0.42f, 1f);
            body.anchoredPosition = new Vector2(Mathf.Lerp(reach, -reach, lap), sharkHeight + 24f * Mathf.Sin(time * 0.6f));
            shark.Phase = time * 3f;

            float height = area.height + 80f;
            for (int i = 0; i < bubbles.Length; i++)
            {
                Bubble b = bubbles[i];
                float y = Mathf.Repeat(b.y + time * b.speed, 1f) * height - height * 0.5f;
                b.rect.anchoredPosition = new Vector2(b.x * area.width + 10f * Mathf.Sin(time * 3.6f + b.phase), y);
            }

            var halo = titleHalo.color;
            halo.a = 0.25f + 0.25f * Mathf.Sin(time * 1.8f);
            titleHalo.color = halo;
        }

        private static void Scroll(RawImage image, float width, float offset, float shift)
        {
            image.uvRect = new Rect(offset + shift, 0f, width / image.texture.width, 1f);
        }

        private static void Shine(Graphic rays, float time, float phase, float sway)
        {
            var color = rays.color;
            color.a = 0.32f + 0.2f * Mathf.Sin(time * 0.6f + phase);
            rays.color = color;
            rays.rectTransform.anchoredPosition = new Vector2(sway * Mathf.Sin(time * 0.6f + phase * 0.5f), 0f);
        }
    }
}
