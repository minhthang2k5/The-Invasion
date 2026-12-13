using Invasion.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    // UI-HUD-01 (GDD 9.1): máu (vành ngoài), oxy (vành trong), dash. Đọc trực tiếp property của Player.
    // Cảnh báo luôn có chữ/biểu tượng/nhấp nháy, không chỉ dựa vào màu.
    public class StatusHUD : MonoBehaviour
    {
        private const float ArcFill = 0.75f; // vành 270°

        [SerializeField] private Image healthRing;
        [SerializeField] private Image oxygenRing;
        [SerializeField] private Image glow;
        [SerializeField] private Image dashRing;
        [SerializeField] private Image dashArrows;
        [SerializeField] private Image warningIcon;
        [SerializeField] private TMP_Text healthNumber;
        [SerializeField] private TMP_Text healthTitle;
        [SerializeField] private TMP_Text oxygenText;

        [Header("Màu")]
        [SerializeField] private Color healthColor = new Color(1f, 0.31f, 0.36f);
        [SerializeField] private Color oxygenColor = new Color(0.35f, 0.88f, 1f);
        [SerializeField] private Color oxygenLowColor = new Color(1f, 0.65f, 0.15f);
        [SerializeField] private Color dashColor = new Color(0.16f, 0.63f, 1f);
        [SerializeField] private Color titleColor = new Color(0.55f, 0.62f, 0.73f);
        [SerializeField] private Color warningColor = new Color(1f, 0.63f, 0.65f);

        private PlayerHealth health;
        private PlayerOxygen oxygen;
        private PlayerMovement movement;
        private int shownHealth = -1, shownOxygen = -1;

        private void Start()
        {
            health = FindAnyObjectByType<PlayerHealth>();
            if (health == null)
            {
                enabled = false;
                return;
            }
            oxygen = health.GetComponent<PlayerOxygen>();
            movement = health.GetComponent<PlayerMovement>();
        }

        private void LateUpdate()
        {
            float blink = Mathf.PingPong(Time.unscaledTime * 2.5f, 1f);
            bool lowHealth = health.IsLow;
            bool lowOxygen = oxygen.IsLow;

            healthRing.fillAmount = ArcFill * Mathf.Clamp01(health.Normalized);
            healthRing.color = healthColor;
            oxygenRing.fillAmount = ArcFill * Mathf.Clamp01(oxygen.Normalized);
            oxygenRing.color = lowOxygen && blink > 0.5f ? oxygenLowColor : oxygenColor;

            glow.enabled = lowHealth || lowOxygen;
            Color glowColor = lowHealth ? healthColor : oxygenLowColor;
            glowColor.a = Mathf.Lerp(0.35f, 0.95f, blink);
            glow.color = glowColor;

            int hp = Mathf.CeilToInt(health.Current);
            if (hp != shownHealth) healthNumber.text = (shownHealth = hp).ToString();
            healthNumber.color = lowHealth ? warningColor : Color.white;

            healthTitle.text = lowHealth ? "MÁU THẤP" : "MÁU";
            healthTitle.color = lowHealth ? warningColor : titleColor;
            warningIcon.enabled = lowHealth;

            int o2 = Mathf.CeilToInt(oxygen.Normalized * 100f);
            int state = o2 + (oxygen.IsEmpty ? 2000 : lowOxygen ? 1000 : 0);
            if (state != shownOxygen)
            {
                shownOxygen = state;
                oxygenText.text = $"O<sub>2</sub> {o2}%" + (oxygen.IsEmpty ? "  HẾT OXY!" : lowOxygen ? "  THẤP!" : "");
            }
            oxygenText.color = lowOxygen ? oxygenLowColor : oxygenColor;

            dashRing.fillAmount = movement.DashReady01;
            dashRing.color = movement.DashReady ? dashColor : titleColor;
            dashArrows.color = movement.DashReady ? Color.white : new Color(1f, 1f, 1f, 0.3f);
        }
    }
}
