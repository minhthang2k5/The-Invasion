using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    // UI-HUD-01: một thẻ thông báo (biểu tượng tròn + chữ). PromptToastHUD tạo, chạy hiệu ứng và xóa.
    public class ToastView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image border;
        [SerializeField] private Image iconBack;
        [SerializeField] private TMP_Text iconText;
        [SerializeField] private TMP_Text message;

        public string Message => message.text;
        public float Age { get; set; }
        public float Lifetime { get; set; }

        public void Setup(string text, Color color, string glyph)
        {
            message.text = text;
            border.color = color;
            iconBack.color = color;
            iconText.text = glyph;
        }

        /// <summary>alpha 0..1 và độ phóng (hiệu ứng nảy khi xuất hiện/lặp lại).</summary>
        public void Apply(float alpha, float scale)
        {
            group.alpha = alpha;
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
