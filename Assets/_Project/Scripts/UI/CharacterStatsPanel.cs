using System.Collections.Generic;
using Invasion.Player;
using TMPro;
using UnityEngine;

namespace Invasion.UI
{
    // MEC-08 / UI-BASE-01: bảng "Chỉ số nhân vật" – tổng máu, oxy, hồi dash, tốc bơi, sát thương, tốc bắn, mất máu khi hết oxy,
    // kèm phần góp của gốc / kỹ năng / giáp / đá. Dùng chung cho tab Nhân vật (Hành trang) và cột phải máy nâng cấp.
    // ShowPreview(...) vẽ trước chỉ số khi rê chuột lên nút Nâng cấp / Mặc / Gắn đá (xanh = tăng, đỏ = giảm).
    public class CharacterStatsPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private StatBarView[] bars;
        [SerializeField] private TMP_Text[] breakdowns;

        [Header("Bố cục (tọa độ trong bảng, y hướng xuống)")]
        [SerializeField] private Vector2 origin = new Vector2(24f, 70f);
        [SerializeField] private float rowHeight = 28f;
        [SerializeField] private float breakdownHeight = 22f;
        [SerializeField] private float rowGap = 14f;
        [SerializeField] private float padding = 24f;
        [SerializeField] private float fontSize = 18f;
        [SerializeField] private float innerGap = 12f;
        [Tooltip("Khung hẹp (cột phải máy nâng cấp): tên + giá trị một hàng, thanh hàng dưới dài hết bề ngang.")]
        [SerializeField] private bool stacked;
        [SerializeField] private float stackedBarHeight = 10f;

        private const string Title = "CHỈ SỐ NHÂN VẬT";
        private const string GainColor = "#7CF29A";
        private const string LossColor = "#FF6B61";

        private PlayerEquipment equipment;
        private PlayerProgression progression;
        private GearPreview? preview;
        private float nextSearch;

        private void OnEnable() => Refresh();

        private void OnDisable() => Unbind();

        private void Update()
        {
            if (equipment != null || Time.unscaledTime < nextSearch) return;
            nextSearch = Time.unscaledTime + 0.5f;
            Refresh();
        }

        public void ShowPreview(GearPreview? value)
        {
            preview = value;
            Refresh();
        }

        public void Refresh()
        {
            if (!Bind()) return;
            titleText.text = preview.HasValue && !string.IsNullOrEmpty(preview.Value.title)
                ? $"XEM TRƯỚC: <color={GainColor}>{preview.Value.title}</color>" : Title;
            List<CharacterStat> stats = CharacterStats.Compute(equipment, preview);
            int n = Mathf.Min(stats.Count, bars.Length);

            var lines = new StatLine[n];
            var own = new Vector2[n];          // bề rộng tên/giá trị của từng dòng (xếp chồng: quyết định có tách hàng không)
            Vector2 widths = Vector2.zero;
            for (int i = 0; i < n; i++)
            {
                lines[i] = ToLine(stats[i]);
                own[i] = bars[i].Measure(lines[i], fontSize);
                widths = Vector2.Max(widths, own[i]);
            }
            widths += new Vector2(2f, 2f);
            float width = ((RectTransform)transform).rect.width - origin.x - padding;
            float y = origin.y;
            for (int i = 0; i < bars.Length; i++)
            {
                bool on = i < n;
                if (!on)
                {
                    bars[i].Hide();
                    if (i < breakdowns.Length) breakdowns[i].gameObject.SetActive(false);
                    continue;
                }
                float cellHeight = stacked
                    ? bars[i].LayoutStacked(new Vector2(origin.x, y), width, rowHeight, stackedBarHeight, 4f, own[i].x, own[i].y)
                    : Layout(bars[i], y, width, widths);
                bars[i].Show(lines[i]);
                if (i < breakdowns.Length)
                {
                    var b = breakdowns[i];
                    b.gameObject.SetActive(true);
                    var r = b.rectTransform;
                    r.anchoredPosition = new Vector2(origin.x, -(y + cellHeight + 2f));
                    r.sizeDelta = new Vector2(width, breakdownHeight);
                    b.text = stats[i].breakdown;
                }
                y += cellHeight + 2f + breakdownHeight + rowGap;
            }
        }

        private float Layout(StatBarView bar, float y, float width, Vector2 widths)
        {
            bar.Layout(new Vector2(origin.x, y), width, rowHeight, widths.x, widths.y, innerGap);
            return rowHeight;
        }

        private static StatLine ToLine(CharacterStat s)
        {
            string now = string.Format(s.format, s.value);
            string value = now;
            if (!Mathf.Approximately(s.value, s.previewValue))
            {
                bool better = s.lowerIsBetter ? s.previewValue < s.value : s.previewValue > s.value;
                value = $"{now} <color={(better ? GainColor : LossColor)}>» {string.Format(s.format, s.previewValue)}</color>";
            }
            // thanh: độ dài theo "càng tốt càng dài" (vd hồi dash ngắn hơn = thanh dài hơn)
            return new StatLine { label = s.label, current = s.bar, next = s.previewBar, max = 1f, value = value };
        }

        private bool Bind()
        {
            if (equipment != null) return true;
            equipment = FindAnyObjectByType<PlayerEquipment>();
            if (equipment == null) return false;
            equipment.Changed += Refresh;
            progression = equipment.GetComponent<PlayerProgression>();
            if (progression != null) progression.Changed += Refresh;
            return true;
        }

        private void Unbind()
        {
            if (equipment != null) equipment.Changed -= Refresh;
            if (progression != null) progression.Changed -= Refresh;
            equipment = null;
            progression = null;
        }
    }
}
