using System.Collections.Generic;
using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// MEC-08 / UI-BASE-01 (GDD 9.2): trang "Kỹ năng" trong màn hành trang (Tab).
    /// Xem được ở mọi nơi; chỉ nâng được khi ở bên trong trạm (StationInterior). Máy nâng cấp trong trạm dùng lại panel này. Bấm nâng khi chưa đủ điều kiện → toast lý do,
    /// không tiêu điểm (PlayerProgression.TryUpgrade).
    /// </summary>
    public class SkillPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private RectTransform xpFill;
        [SerializeField] private TMP_Text xpText;
        [SerializeField] private TMP_Text pointsText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Image statusIcon;
        [SerializeField] private RectTransform rowContainer;
        [SerializeField] private SkillRowView rowTemplate;
        [SerializeField] private Color safeColor = new Color(0.42f, 0.95f, 0.55f);
        [SerializeField] private Color awayColor = new Color(1f, 0.62f, 0.35f);

        private readonly List<SkillRowView> rows = new List<SkillRowView>();
        private PlayerProgression progression;

        private void Awake() => rowTemplate.gameObject.SetActive(false);

        private void OnEnable()
        {
            if (progression == null) Init();
            if (progression != null) progression.Changed += Refresh;
            GameEvents.StationChanged += OnStation;
            Refresh();
        }

        private void OnDisable()
        {
            if (progression != null) progression.Changed -= Refresh;
            GameEvents.StationChanged -= OnStation;
        }

        private void Init()
        {
            progression = FindAnyObjectByType<PlayerProgression>();
            if (progression == null || progression.Config == null) return;
            foreach (var skill in progression.Config.skills)
            {
                if (skill == null) continue;
                var row = Instantiate(rowTemplate, rowContainer);
                row.name = $"Skill_{skill.kind}";
                row.gameObject.SetActive(true);
                row.Bind(skill.kind, OnUpgrade);
                rows.Add(row);
            }
        }

        private void OnStation(bool inside) => Refresh();

        private void OnUpgrade(SkillKind kind)
        {
            progression.TryUpgrade(kind); // tự báo lý do nếu không được
            Refresh();
        }

        public void Refresh()
        {
            if (progression == null || progression.Config == null)
            {
                statusText.text = "Chưa có hệ thống kỹ năng – chạy menu Invasion/B/5.";
                return;
            }

            levelText.text = $"CẤP {progression.Level}";
            xpFill.anchorMax = new Vector2(progression.LevelProgress01, 1f);
            xpText.text = progression.IsMaxLevel
                ? $"Tổng {progression.Xp} XP · đã đạt cấp tối đa"
                : $"{progression.XpIntoLevel}/{progression.XpForNextLevel} XP tới cấp {progression.Level + 1}";
            int points = progression.SkillPoints;
            pointsText.text = $"Điểm kỹ năng: <color=#FFD95A>{points}</color>";

            bool safe = progression.InStation;
            // Trong trạm thì nâng được, không cần nhắc; chỉ báo khi đang ở ngoài.
            statusText.text = safe ? "" : "Chỉ nâng cấp được bên trong trạm";
            statusText.color = safe ? safeColor : awayColor;
            if (statusIcon != null)
            {
                statusIcon.enabled = !safe;
                statusIcon.color = safe ? safeColor : awayColor;
            }

            foreach (var row in rows)
            {
                var skill = progression.Config.Get(row.Kind);
                if (skill == null) continue;
                row.Show(skill, progression.GetSkillLevel(row.Kind), safe && points > 0);
            }
        }
    }
}
