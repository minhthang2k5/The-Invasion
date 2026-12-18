using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>Một chỉ số để vẽ thành thanh: giá trị hiện tại, giá trị bậc kế tiếp (bằng hiện tại = không nâng nữa), mức tối đa của thanh.</summary>
    public struct StatLine
    {
        public string label;
        public float current;
        public float next;
        public float max;
        public string value;     // chữ bên phải thanh, vd "30 » 40"
    }

    // MEC-08 / UI-BASE-01: thanh chỉ số (máy nâng cấp, bảng Nhân vật) – phần vàng = đang có, phần xanh = tăng thêm khi nâng,
    // phần đỏ = mất đi (vd xem trước đổi sang giáp khác).
    public class StatBarView : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private RectTransform fill;
        [SerializeField] private RectTransform gain;
        [SerializeField] private TMP_Text value;
        [SerializeField] private Color gainColor = new Color(0.49f, 0.95f, 0.6f);
        [SerializeField] private Color lossColor = new Color(1f, 0.42f, 0.38f);

        public void Show(StatLine line)
        {
            gameObject.SetActive(true);
            label.text = line.label;
            float max = line.max > 0f ? line.max : 1f;
            float cur = Mathf.Clamp01(line.current / max);
            float next = Mathf.Clamp01(line.next / max);
            bool loss = next < cur - 0.001f;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Min(cur, next), 1f);
            gain.gameObject.SetActive(Mathf.Abs(next - cur) > 0.001f);
            gain.anchorMin = new Vector2(Mathf.Min(cur, next), 0f);
            gain.anchorMax = new Vector2(Mathf.Max(cur, next), 1f);
            if (gain.TryGetComponent(out Image image)) image.color = loss ? lossColor : gainColor;
            value.text = line.value;
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>Đặt cỡ chữ cố định (tắt tự co) để mọi thanh trong dòng cùng cỡ, trả về bề rộng cần cho tên và giá trị.</summary>
        public Vector2 Measure(StatLine line, float fontSize)
        {
            foreach (var t in new[] { label, value })
            {
                t.enableAutoSizing = false;
                t.fontSize = fontSize;
            }
            return new Vector2(label.GetPreferredValues(line.label).x, value.GetPreferredValues(line.value).x);
        }

        /// <summary>Đặt ô tại topLeft (tọa độ UI, y hướng xuống) với bề rộng width; chia tên · thanh · giá trị, có khoảng hở giữa các phần.</summary>
        public void Layout(Vector2 topLeft, float width, float height, float labelWidth, float valueWidth, float gap)
        {
            var rect = (RectTransform)transform;
            rect.anchoredPosition = new Vector2(topLeft.x, -topLeft.y);
            rect.sizeDelta = new Vector2(width, height);
            float barWidth = Mathf.Max(20f, width - labelWidth - valueWidth - 2f*gap);
            Place(label.rectTransform, 0f, labelWidth, height);
            var bar = (RectTransform)fill.parent;
            float barHeight = bar.sizeDelta.y;
            bar.anchoredPosition = new Vector2(labelWidth + gap, -(height - barHeight)*0.5f);
            bar.sizeDelta = new Vector2(barWidth, barHeight);
            Place(value.rectTransform, labelWidth + gap + barWidth + gap, valueWidth, height);
            value.alignment = TextAlignmentOptions.Left;
        }

        /// <summary>
        /// Xếp chồng cho khung hẹp: hàng 1 = tên (trái) + giá trị (phải), hàng dưới = thanh dài hết bề ngang.
        /// Tên + giá trị không vừa một hàng (labelWidth + valueWidth) thì giá trị xuống hàng riêng, căn phải. Trả về chiều cao ô.
        /// </summary>
        public float LayoutStacked(Vector2 topLeft, float width, float lineHeight, float barHeight, float gap, float labelWidth, float valueWidth)
        {
            bool split = labelWidth + valueWidth + 16f > width;
            float textHeight = split ? 2f*lineHeight : lineHeight;
            float height = textHeight + gap + barHeight;
            var rect = (RectTransform)transform;
            rect.anchoredPosition = new Vector2(topLeft.x, -topLeft.y);
            rect.sizeDelta = new Vector2(width, height);
            Place(label.rectTransform, 0f, width, lineHeight);
            Place(value.rectTransform, 0f, width, lineHeight);
            if (split) value.rectTransform.anchoredPosition = new Vector2(0f, -lineHeight);
            value.alignment = TextAlignmentOptions.Right;
            var bar = (RectTransform)fill.parent;
            bar.anchoredPosition = new Vector2(0f, -(textHeight + gap));
            bar.sizeDelta = new Vector2(width, barHeight);
            return height;
        }

        private static void Place(RectTransform r, float x, float w, float h)
        {
            r.anchoredPosition = new Vector2(x, 0f);
            r.sizeDelta = new Vector2(w, h);
        }
    }
}
