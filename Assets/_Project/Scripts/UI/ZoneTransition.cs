using System.Collections;
using Invasion.Core;
using Invasion.Player;
using Invasion.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CameraFollow = Invasion.CameraSystem.CameraFollow2D;

namespace Invasion.UI
{
    // Chuyển khu: thác bong bóng dâng từ dưới lên che màn hình, hiện tên khu, đưa người chơi sang khu mới
    // rồi rút lên. Đặt trên một trigger ở lối ra. Trong lúc chuyển game đứng yên (timeScale = 0).
    [RequireComponent(typeof(Collider2D))]
    public class ZoneTransition : MonoBehaviour
    {
        private const float CoverTime = 0.85f, HoldTime = 1.1f, RevealTime = 0.85f;
        private const float Width = 1920f, Height = 1080f, PanelHeight = 1750f, Wave = 90f;
        private const int EdgeBubbles = 150, FreeBubbles = 40;

        [Tooltip("Chỗ người chơi xuất hiện ở khu mới.")]
        [SerializeField] private Vector2 arrival;
        [Tooltip("Điểm lưu của khu mới, kích hoạt khi tới nơi.")]
        [SerializeField] private Checkpoint checkpoint;
        [SerializeField] private string title = "KHU 2";
        [SerializeField] private string subtitle = "Khoang sinh vật biến dị";
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Sprite bubble;

        private struct Bubble
        {
            public RectTransform rect;
            public float x, lane, speed, size, phase;
            public bool top;
        }

        private static bool running;
        private Bubble[] bubbles;

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => running = false;

        private void OnTriggerEnter2D(Collider2D other)
        {
            var movement = PlayerLookup.Get<PlayerMovement>(other);
            if (movement == null || running) return;
            StartCoroutine(Run(movement));
        }

        private IEnumerator Run(PlayerMovement movement)
        {
            running = true;
            float timeScale = Time.timeScale;
            Time.timeScale = 0f;

            Canvas canvas = Build(out RectTransform panel, out CanvasGroup titles);
            float below = -PanelHeight - Wave, above = Height + Wave;
            float covered = (Height - PanelHeight) * 0.5f;
            float clock = 0f;

            for (float t = 0f; t < CoverTime; t += Time.unscaledDeltaTime)
            {
                Animate(panel, Mathf.Lerp(below, covered, Mathf.SmoothStep(0f, 1f, t / CoverTime)), clock += Time.unscaledDeltaTime);
                yield return null;
            }

            // Màn đã che kín: đổi chỗ, máy quay nhảy thẳng tới.
            movement.Teleport(arrival);
            var follow = FindAnyObjectByType<CameraFollow>();
            if (follow != null) follow.Snap();
            if (checkpoint != null) checkpoint.Activate();

            for (float t = 0f; t < HoldTime; t += Time.unscaledDeltaTime)
            {
                Animate(panel, covered, clock += Time.unscaledDeltaTime);
                titles.alpha = Mathf.Clamp01(Mathf.Min(t / 0.25f, (HoldTime - t) / 0.2f));
                yield return null;
            }
            titles.alpha = 0f;

            for (float t = 0f; t < RevealTime; t += Time.unscaledDeltaTime)
            {
                Animate(panel, Mathf.Lerp(covered, above, Mathf.SmoothStep(0f, 1f, t / RevealTime)), clock += Time.unscaledDeltaTime);
                yield return null;
            }

            Destroy(canvas.gameObject);
            bool paused = GameManager.Instance != null && GameManager.Instance.IsPaused;
            Time.timeScale = paused ? 0f : timeScale;
            running = false;
        }

        private void Animate(RectTransform panel, float bottom, float clock)
        {
            panel.anchoredPosition = new Vector2(0f, bottom);
            for (int i = 0; i < bubbles.Length; i++)
            {
                Bubble b = bubbles[i];
                float x = b.x + Mathf.Sin(clock * 5f + b.phase) * 14f;
                float y;
                if (i < EdgeBubbles) // bọt dồn ở hai mép màn nước
                {
                    float edge = bottom + (b.top ? PanelHeight - Wave * 0.5f : Wave * 0.5f);
                    y = edge + (b.lane - 0.5f) * 230f + Mathf.Repeat(clock * b.speed + b.phase * 40f, 120f) - 60f;
                }
                else y = Mathf.Repeat(b.lane * Height + clock * b.speed * 1.6f, Height); // bọt trôi giữa màn
                b.rect.anchoredPosition = new Vector2(x, y);
                bool inside = y > bottom + Wave && y < bottom + PanelHeight - Wave;
                b.rect.gameObject.SetActive(i < EdgeBubbles || inside);
            }
        }

        private Canvas Build(out RectTransform panel, out CanvasGroup titles)
        {
            var go = new GameObject("ZoneTransitionCanvas");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500; // trên HUD
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Width, Height);
            scaler.matchWidthOrHeight = 0.5f;

            var water = New<RawImage>(go.transform, "Water");
            water.texture = WaterTexture();
            panel = water.rectTransform;
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f);
            panel.pivot = new Vector2(0.5f, 0f);
            panel.sizeDelta = new Vector2(Width * 1.5f, PanelHeight);

            var random = new System.Random(11);
            float Next() => (float)random.NextDouble();
            bubbles = new Bubble[EdgeBubbles + FreeBubbles];
            for (int i = 0; i < bubbles.Length; i++)
            {
                var image = New<Image>(go.transform, "Bubble");
                image.sprite = bubble;
                RectTransform rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
                float big = Next();
                float size = i < EdgeBubbles ? 18f + 150f * big * big * big : 10f + 30f * Next();
                rect.sizeDelta = new Vector2(size, size);
                image.color = new Color(1f, 1f, 1f, i < EdgeBubbles ? 0.95f : 0.6f);
                bubbles[i] = new Bubble
                {
                    rect = rect,
                    x = (Next() - 0.5f) * Width * 1.25f,
                    lane = Next(),
                    speed = 60f + 160f * Next(),
                    size = size,
                    phase = Next() * 6.28f,
                    top = i % 2 == 0,
                };
            }

            var group = new GameObject("Titles", typeof(RectTransform));
            group.transform.SetParent(go.transform, false);
            titles = group.AddComponent<CanvasGroup>();
            titles.alpha = 0f;
            Label(group.transform, title, 120f, new Color(0.88f, 0.97f, 1f), 40f, FontStyles.Bold);
            Label(group.transform, subtitle, 54f, new Color(0.59f, 0.86f, 0.94f), -64f, FontStyles.Normal);
            var line = New<Image>(group.transform, "Line");
            line.color = new Color(0.35f, 0.86f, 1f);
            line.rectTransform.sizeDelta = new Vector2(720f, 4f);
            line.rectTransform.anchoredPosition = new Vector2(0f, -122f);
            return canvas;
        }

        private static T New<T>(Transform parent, string name) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var graphic = go.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        private void Label(Transform parent, string text, float size, Color color, float y, FontStyles style)
        {
            var label = New<TextMeshProUGUI>(parent, "Label");
            if (font != null) label.font = font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(1600f, size * 1.4f);
            label.rectTransform.anchoredPosition = new Vector2(0f, y);
        }

        // Màn nước sẫm dần xuống đáy, mép trên và mép dưới lượn sóng.
        private static Texture2D WaterTexture()
        {
            const int w = 256, h = 512;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[w * h];
            float wavePixels = Wave / PanelHeight * h;
            for (int x = 0; x < w; x++)
            {
                float wave = (0.5f + 0.32f * Mathf.Sin(x * 0.11f) + 0.18f * Mathf.Sin(x * 0.29f + 1.7f)) * wavePixels;
                for (int y = 0; y < h; y++)
                {
                    float alpha = Mathf.Clamp01((y - wave) / 12f) * Mathf.Clamp01((h - 1 - wave - y) / 12f);
                    Color color = Color.Lerp(new Color(0.015f, 0.08f, 0.17f), new Color(0.055f, 0.31f, 0.46f), y / (float)h);
                    color.a = alpha;
                    pixels[y * w + x] = color;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
