using System;
using System.Collections.Generic;
using Invasion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>Một khoản chi phí để hiện: vật phẩm, đang có, cần.</summary>
    public struct CostLine
    {
        public ItemConfig item;
        public int have;
        public int need;
    }

    // MEC-08 / UI-BASE-01: một dòng trong máy nâng cấp (giáp / súng / đá): icon, tên, bậc, hiệu ứng hiện tại » kế tiếp,
    // chi phí (đủ = xanh, thiếu = đỏ), nút chính (Mở khóa / Nâng cấp) và nút phụ (Mặc giáp).
    public class UpgradeRowView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private Image iconGlow;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text badgeText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private RectTransform levelFill;
        [SerializeField] private TMP_Text effectText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text costLabel;
        [SerializeField] private Image[] costIcons;
        [SerializeField] private TMP_Text[] costTexts;
        [SerializeField] private Button primaryButton;
        [SerializeField] private Image primaryImage;
        [SerializeField] private TMP_Text primaryLabel;
        [SerializeField] private Button secondaryButton;
        [SerializeField] private Image secondaryImage;
        [SerializeField] private TMP_Text secondaryLabel;
        [SerializeField] private Color readyColor = new Color(0.42f, 0.95f, 0.55f);
        [SerializeField] private Color lockedColor = new Color(0.5f, 0.55f, 0.62f);
        [SerializeField] private Color enoughColor = new Color(0.55f, 0.95f, 0.6f);
        [SerializeField] private Color missingColor = new Color(1f, 0.45f, 0.4f);

        public void Bind(Action onPrimary, Action onSecondary)
        {
            primaryButton.onClick.RemoveAllListeners();
            if (onPrimary != null) primaryButton.onClick.AddListener(() => onPrimary());
            if (secondaryButton == null) return;
            secondaryButton.onClick.RemoveAllListeners();
            if (onSecondary != null) secondaryButton.onClick.AddListener(() => onSecondary());
        }

        public void ShowHeader(Sprite sprite, Color accent, string title, string badge, string levelWord, int level, int max)
        {
            icon.enabled = sprite != null;
            icon.sprite = sprite;
            if (iconGlow != null)
            {
                Color c = accent;
                c.a = 0.55f;
                iconGlow.color = c;
            }
            nameText.text = title;
            badgeText.text = badge ?? "";
            levelText.text = $"{levelWord} {level}/{max}";
            levelFill.anchorMax = new Vector2(max > 0 ? (float)level / max : 0f, 1f);
        }

        public void ShowBody(string effect, string description, IList<CostLine> costs)
        {
            effectText.text = effect;
            descriptionText.text = description;
            int shown = costs != null ? Mathf.Min(costs.Count, costIcons.Length) : 0;
            costLabel.text = shown > 0 ? "Cần:" : (costs == null ? "" : "Miễn phí");
            for (int i = 0; i < costIcons.Length; i++)
            {
                bool on = i < shown;
                costIcons[i].transform.parent.gameObject.SetActive(on);
                if (!on) continue;
                CostLine line = costs[i];
                costIcons[i].sprite = line.item.icon;
                costIcons[i].enabled = line.item.icon != null;
                costTexts[i].text = $"{line.have}/{line.need}";
                costTexts[i].color = line.have >= line.need ? enoughColor : missingColor;
            }
        }

        /// <summary>ready chỉ đổi màu nút; bấm khi chưa đủ vẫn được để hiện lý do. label null = ẩn nút.</summary>
        public void ShowButtons(string primary, bool primaryReady, string secondary, bool secondaryReady)
        {
            primaryButton.gameObject.SetActive(primary != null);
            if (primary != null) Paint(primaryImage, primaryLabel, primary, primaryReady);
            if (secondaryButton == null) return;
            secondaryButton.gameObject.SetActive(secondary != null);
            if (secondary != null) Paint(secondaryImage, secondaryLabel, secondary, secondaryReady);
        }

        private void Paint(Image image, TMP_Text label, string text, bool ready)
        {
            label.text = text;
            image.color = ready ? readyColor : lockedColor;
            label.color = ready ? Color.white : new Color(0.78f, 0.82f, 0.88f);
        }
    }
}
