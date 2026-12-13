using Invasion.Core;
using Invasion.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// UI-HUD-01 (GDD 9.1): cấp + thanh XP ở góc trên trái, nhãn "+N điểm kỹ năng" khi còn điểm chưa dùng.
    /// Thanh chạy mượt tới giá trị mới; lên cấp thì chạy đầy rồi về 0 và lóe sáng.
    /// </summary>
    public class XpBarHUD : MonoBehaviour
    {
        [SerializeField] private RectTransform fill;
        [SerializeField] private Image fillImage;
        [SerializeField] private Image flash;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text xpText;
        [SerializeField] private GameObject pointsBadge;
        [SerializeField] private TMP_Text pointsText;
        [SerializeField] private float fillSpeed = 1.5f;
        [SerializeField] private Color fillColor = new Color(1f, 0.82f, 0.3f);
        [SerializeField] private Color flashColor = new Color(1f, 0.95f, 0.6f);

        private PlayerProgression progression;
        private float shown;      // tỉ lệ đang vẽ
        private int pendingLevelUps;
        private float flashTimer;

        private void Start()
        {
            progression = FindAnyObjectByType<PlayerProgression>();
            if (progression == null)
            {
                gameObject.SetActive(false);
                return;
            }
            progression.Changed += Redraw;
            Redraw();
            shown = progression.LevelProgress01;
            SetFill(shown);
        }

        private void OnEnable() => GameEvents.LeveledUp += OnLevelUp;
        private void OnDisable() => GameEvents.LeveledUp -= OnLevelUp;

        private void OnDestroy()
        {
            if (progression != null) progression.Changed -= Redraw;
        }

        private void OnLevelUp(int level)
        {
            pendingLevelUps++;
            flashTimer = 0.6f;
        }

        private void Redraw()
        {
            levelText.text = $"CẤP {progression.Level}";
            xpText.text = progression.IsMaxLevel ? "TỐI ĐA" : $"{progression.XpIntoLevel}/{progression.XpForNextLevel} XP";
            int points = progression.SkillPoints;
            pointsBadge.SetActive(points > 0);
            pointsText.text = $"+{points} điểm kỹ năng";
        }

        private void LateUpdate()
        {
            if (progression == null) return;
            float dt = Time.unscaledDeltaTime;
            float target = pendingLevelUps > 0 ? 1f : progression.LevelProgress01;
            shown = Mathf.MoveTowards(shown, target, fillSpeed * dt);
            if (pendingLevelUps > 0 && shown >= 1f)
            {
                pendingLevelUps--;
                shown = 0f;
            }
            SetFill(shown);

            if (flashTimer > 0f) flashTimer -= dt;
            float f = Mathf.Clamp01(flashTimer / 0.6f);
            Color c = flashColor;
            c.a = f * 0.9f;
            flash.color = c;
            fillImage.color = Color.Lerp(fillColor, Color.white, f);
            if (pointsBadge.activeSelf)
                pointsText.alpha = Mathf.Lerp(0.65f, 1f, Mathf.PingPong(Time.unscaledTime * 1.5f, 1f));
        }

        private void SetFill(float t) => fill.anchorMax = new Vector2(Mathf.Clamp01(t), 1f);
    }
}
