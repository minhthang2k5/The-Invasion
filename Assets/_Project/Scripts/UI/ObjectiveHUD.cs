using Invasion.Core;
using Invasion.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// UI-HUD-01 (GDD 9.1): khung mục tiêu ở góc trên trái, ngay dưới thanh cấp.
    /// - Nhãn "MỤC TIÊU" + biểu tượng, nội dung mục tiêu chính (tự xuống dòng), số nhiệm vụ phụ (xem đủ ở Tab).
    /// - Mục tiêu đổi: khung lóe vàng, nảy nhẹ, nhãn thành "MỤC TIÊU MỚI" trong vài giây.
    /// - Trong trạm an toàn: dòng xanh "Vùng an toàn – oxy được nạp đầy".
    /// - Dời lên khi nhãn "+N điểm kỹ năng" của thanh cấp đang ẩn, để không để trống một khoảng.
    /// </summary>
    public class ObjectiveHUD : MonoBehaviour
    {
        [SerializeField] private RectTransform panel;
        [SerializeField] private Image border;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text header;
        [SerializeField] private TMP_Text mainText;
        [SerializeField] private GameObject sideRow;
        [SerializeField] private TMP_Text sideText;
        [SerializeField] private GameObject safeRow;

        [Header("Vị trí (khung 1920x1080, tính từ mép trên)")]
        [Tooltip("Nhãn điểm kỹ năng của thanh cấp: đang hiện thì khung nằm thấp hơn.")]
        [SerializeField] private GameObject pointsBadge;
        [SerializeField] private float topWithBadge = 152f;
        [SerializeField] private float topWithoutBadge = 108f;

        [Header("Màu")]
        [SerializeField] private Color accent = new Color(0.55f, 0.86f, 0.95f);
        [SerializeField] private Color highlight = new Color(1f, 0.85f, 0.35f);
        [SerializeField] private float newDuration = 4f;

        private PlayerOxygen oxygen;
        private float newTimer;
        private string shownMain;

        private void Start()
        {
            oxygen = FindAnyObjectByType<PlayerOxygen>();
            Refresh(animate: false);
            SetSafe(oxygen != null && oxygen.InSafeZone);
            float top = pointsBadge != null && pointsBadge.activeSelf ? topWithBadge : topWithoutBadge;
            panel.anchoredPosition = new Vector2(panel.anchoredPosition.x, -top);
        }

        private void OnEnable()
        {
            Objectives.Changed += OnObjectivesChanged;
            GameEvents.SafeZoneChanged += SetSafe;
        }

        private void OnDisable()
        {
            Objectives.Changed -= OnObjectivesChanged;
            GameEvents.SafeZoneChanged -= SetSafe;
        }

        private void OnObjectivesChanged() => Refresh(animate: true);

        private void Refresh(bool animate)
        {
            string main = Objectives.Main;
            bool hasMain = !string.IsNullOrEmpty(main);
            mainText.text = hasMain ? main : "Khám phá khu vực";
            int sides = Objectives.Side.Count;
            sideRow.SetActive(sides > 0);
            sideText.text = $"{sides} nhiệm vụ phụ  ·  Tab để xem";
            if (animate && hasMain && main != shownMain) newTimer = newDuration;
            shownMain = main;
        }

        private void SetSafe(bool inside) => safeRow.SetActive(inside);

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;

            // Dời theo nhãn điểm kỹ năng.
            float top = pointsBadge != null && pointsBadge.activeSelf ? topWithBadge : topWithoutBadge;
            var pos = panel.anchoredPosition;
            pos.y = Mathf.MoveTowards(pos.y, -top, 300f * dt);
            panel.anchoredPosition = pos;

            // Hiệu ứng mục tiêu mới.
            if (newTimer > 0f) newTimer -= dt;
            float fresh = Mathf.Clamp01(newTimer / newDuration);
            float blink = newTimer > 0f ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f) : 0f;
            Color edge = Color.Lerp(accent, highlight, fresh > 0f ? Mathf.Max(blink, 0.4f) : 0f);
            edge.a = Mathf.Lerp(0.55f, 1f, fresh);
            border.color = edge;
            icon.color = fresh > 0f ? highlight : accent;
            header.text = fresh > 0f ? "MỤC TIÊU MỚI" : "MỤC TIÊU";
            header.color = fresh > 0f ? highlight : accent;
            float age = newDuration - newTimer;
            float pop = newTimer > 0f ? 1f + 0.08f * Mathf.Clamp01(1f - age / 0.35f) : 1f;
            panel.localScale = new Vector3(pop, pop, 1f);
        }
    }
}
