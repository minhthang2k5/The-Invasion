using System;
using Invasion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    // MEC-08: một dòng kỹ năng trong SkillPanel: tên, cấp (thanh nhỏ), hiệu ứng hiện tại » cấp sau, nút nâng cấp.
    public class SkillRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private RectTransform levelFill;
        [SerializeField] private TMP_Text effectText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private Button upgradeButton;
        [SerializeField] private Image buttonImage;
        [SerializeField] private TMP_Text buttonLabel;
        [SerializeField] private Color readyColor = new Color(0.42f, 0.95f, 0.55f);
        [SerializeField] private Color lockedColor = new Color(0.5f, 0.55f, 0.62f);

        public SkillKind Kind { get; private set; }

        public void Bind(SkillKind kind, Action<SkillKind> onUpgrade)
        {
            Kind = kind;
            upgradeButton.onClick.RemoveAllListeners();
            upgradeButton.onClick.AddListener(() => onUpgrade(Kind));
        }

        /// <summary>canUpgrade chỉ đổi màu nút; bấm khi chưa đủ điều kiện vẫn được để hiện lý do.</summary>
        public void Show(ProgressionConfig.Skill skill, int level, bool canUpgrade)
        {
            bool max = level >= skill.maxLevel;
            nameText.text = skill.displayName;
            levelText.text = $"Cấp {level}/{skill.maxLevel}";
            levelFill.anchorMax = new Vector2((float)level / skill.maxLevel, 1f);
            effectText.text = max
                ? $"Hiện tại: {skill.Effect(level)}"
                : level == 0
                    ? $"Cấp 1: {skill.Effect(1)}"
                    : $"{skill.Effect(level)}  »  {skill.Effect(level + 1)}";
            descriptionText.text = skill.description;
            buttonLabel.text = max ? "Tối đa" : "Nâng cấp";
            Color c = canUpgrade && !max ? readyColor : lockedColor;
            buttonImage.color = c;
            buttonLabel.color = canUpgrade && !max ? Color.white : new Color(0.75f, 0.8f, 0.86f);
        }
    }
}
