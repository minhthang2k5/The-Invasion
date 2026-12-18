using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// Màn đen phủ toàn màn hình kèm tiêu đề (vào/ra trạm). Tự tạo canvas lúc cần, chạy theo thời gian thực
    /// (unscaled) nên vẫn chạy khi game đang đứng (timeScale = 0).
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        private CanvasGroup group;
        private CanvasGroup titles;
        private TMP_Text title;
        private TMP_Text subtitle;

        public static ScreenFader Create(TMP_FontAsset font)
        {
            var go = new GameObject("ScreenFader");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 480; // trên HUD, dưới màn chuyển khu
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            var fader = go.AddComponent<ScreenFader>();
            fader.group = go.AddComponent<CanvasGroup>();
            fader.group.alpha = 0f;
            fader.group.blocksRaycasts = true; // chặn bấm chuột trong lúc chuyển

            var black = new GameObject("Black", typeof(RectTransform)).AddComponent<Image>();
            black.transform.SetParent(go.transform, false);
            var rect = black.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            black.color = new Color(0.01f, 0.03f, 0.06f, 1f);

            var titleGroup = new GameObject("Titles", typeof(RectTransform));
            titleGroup.transform.SetParent(go.transform, false);
            fader.titles = titleGroup.AddComponent<CanvasGroup>();
            fader.titles.alpha = 0f;
            fader.title = Label(titleGroup.transform, font, 84f, new Color(0.88f, 0.97f, 1f), 30f, FontStyles.Bold);
            fader.subtitle = Label(titleGroup.transform, font, 36f, new Color(0.55f, 0.86f, 0.95f), -44f, FontStyles.Normal);
            var line = new GameObject("Line", typeof(RectTransform)).AddComponent<Image>();
            line.transform.SetParent(titleGroup.transform, false);
            line.color = new Color(0.35f, 0.86f, 1f, 0.9f);
            line.rectTransform.sizeDelta = new Vector2(520f, 3f);
            line.rectTransform.anchoredPosition = new Vector2(0f, -88f);
            return fader;
        }

        private static TMP_Text Label(Transform parent, TMP_FontAsset font, float size, Color color, float y, FontStyles style)
        {
            var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.transform.SetParent(parent, false);
            if (font != null) label.font = font;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            label.rectTransform.sizeDelta = new Vector2(1600f, size * 1.4f);
            label.rectTransform.anchoredPosition = new Vector2(0f, y);
            return label;
        }

        public void SetTitle(string text, string sub)
        {
            title.text = text ?? "";
            subtitle.text = sub ?? "";
        }

        /// <summary>Tối dần (to = 1) hoặc sáng dần (to = 0).</summary>
        public IEnumerator Fade(float to, float duration)
        {
            float from = group.alpha;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            group.alpha = to;
            group.blocksRaycasts = to > 0.01f;
        }

        /// <summary>Giữ màn tối, hiện tiêu đề nếu có.</summary>
        public IEnumerator Hold(float duration)
        {
            bool hasTitle = !string.IsNullOrEmpty(title.text);
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                titles.alpha = hasTitle ? Mathf.Clamp01(Mathf.Min(t / 0.15f, (duration - t) / 0.15f)) : 0f;
                yield return null;
            }
            titles.alpha = 0f;
        }
    }
}
