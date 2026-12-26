using Invasion.Boss;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// UI-BOSS-01: thanh máu boss trên màn hình (mẫu A "Vương miện"). Tự tìm MermaidBossP1 trong scene,
    /// hiện lên khi boss giao chiến, mờ dần khi boss gục.
    ///  - Thanh máu và phần "ghost" (máu vừa mất, đọng lại rồi tụt theo) cắt bằng RectMask2D.
    ///  - Trúng đòn: thanh nháy trắng và rung nhẹ. Dưới 25% máu: viền đỏ nhấp nháy.
    ///  - Ánh nước chạy ngang, bọt khí nổi lên, đầu thanh phát sáng.
    /// </summary>
    public class BossHealthHUD : MonoBehaviour
    {
        [Header("Khung")]
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform panel;
        [SerializeField] private RectTransform barInner;
        [SerializeField] private Image frame;
        [SerializeField] private Image glow;
        [SerializeField] private Image flash;

        [Header("Thanh máu")]
        [SerializeField] private RectMask2D fillMask;
        [SerializeField] private RectMask2D ghostMask;
        [SerializeField] private RectTransform tipGlow;
        [SerializeField] private RectTransform shimmer;
        [SerializeField] private RectTransform[] bubbles;

        [Header("Chữ")]
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text nameShadow;
        [SerializeField] private TMP_Text percentLabel;
        [SerializeField] private TMP_Text percentShadow;
        [SerializeField] private TMP_Text phaseNumeral;

        [Header("Chuyển động")]
        [Tooltip("Tốc độ thanh chính chạy tới giá trị mới (phần trăm trên giây).")]
        [SerializeField] private float fillSpeed = 3f;
        [Tooltip("Phần máu vừa mất đọng lại chừng này giây rồi mới tụt.")]
        [SerializeField] private float ghostDelay = 0.45f;
        [SerializeField] private float ghostSpeed = 0.5f;
        [SerializeField] private float fadeSpeed = 4f;
        [Tooltip("Sau khi boss gục, HUD còn hiện thêm chừng này giây rồi mờ.")]
        [SerializeField] private float lingerAfterDefeat = 1.6f;
        [SerializeField] private float shakeAmount = 6f;
        [Tooltip("Dưới mức máu này thì viền đỏ nhấp nháy.")]
        [SerializeField] private float lowHealth = 0.25f;

        [Header("Xem thử")]
        [Tooltip("Bật: chạy máu giả (cứ vài giây lại mất một đoạn) để xem giao diện mà không cần boss.")]
        [SerializeField] private bool demoMode;
        [SerializeField] private string demoName = "NỮ VƯƠNG HẢI TRIỀU";

        private const float FlashTime = 0.22f, ShakeTime = 0.28f;

        private MermaidBossP1 boss;
        private Image[] bubbleImages;
        private Vector2 panelHome;
        private float shown = 1f, ghostShown = 1f, lastRatio = 1f;
        private float ghostTimer, lingerTimer, searchTimer, flashTimer, shakeTimer;
        private float demoHealth = 1500f, demoTimer;

        private void Awake()
        {
            if (group != null) group.alpha = 0f;
            if (panel != null) panelHome = panel.anchoredPosition;
            lingerTimer = lingerAfterDefeat;
            bubbleImages = new Image[bubbles != null ? bubbles.Length : 0];
            for (int i = 0; i < bubbleImages.Length; i++) bubbleImages[i] = bubbles[i].GetComponent<Image>();
        }

        private void Start() => FindBoss();

        private void FindBoss() => boss = FindAnyObjectByType<MermaidBossP1>(FindObjectsInactive.Include);

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            float now = Time.unscaledTime;

            if (!demoMode && boss == null)
            {
                searchTimer -= dt;
                if (searchTimer <= 0f) { searchTimer = 1f; FindBoss(); }
            }

            // ---- nguồn dữ liệu: boss thật hoặc máu giả
            bool visible;
            float ratio, health, max;
            string bossName;
            int phase = 1;
            if (demoMode)
            {
                demoTimer += dt;
                if (demoTimer > 1.7f)
                {
                    demoTimer = 0f;
                    demoHealth = demoHealth <= 0f ? 1500f : Mathf.Max(0f, demoHealth - Random.Range(110f, 360f));
                }
                max = 1500f;
                health = demoHealth;
                ratio = health / max;
                visible = true;
                bossName = demoName;
            }
            else if (boss != null)
            {
                max = Mathf.Max(1f, boss.MaxHealth);
                health = boss.Health;
                ratio = Mathf.Clamp01(health / max);
                if (boss.IsDefeated) lingerTimer -= dt; else lingerTimer = lingerAfterDefeat;
                visible = boss.IsEngaged || (boss.IsDefeated && lingerTimer > 0f);
                bossName = boss.DisplayName.ToUpperInvariant();
                phase = boss.Phase;
            }
            else
            {
                visible = false;
                ratio = 1f; health = max = 1f;
                bossName = "";
            }

            if (group != null) group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, fadeSpeed * dt);
            if (!visible && group != null && group.alpha <= 0f)
            {
                shown = ghostShown = lastRatio = ratio;   // lúc ẩn: đặt sẵn, lần hiện sau không chạy từ chỗ cũ
                return;
            }

            // ---- trúng đòn: nháy trắng + rung
            if (ratio < lastRatio - 0.004f)
            {
                flashTimer = FlashTime;
                shakeTimer = ShakeTime;
                ghostTimer = ghostDelay;
            }
            lastRatio = ratio;

            // ---- thanh chính và ghost
            shown = Mathf.MoveTowards(shown, ratio, fillSpeed * dt);
            if (ghostShown < shown) ghostShown = shown;               // hồi máu: ghost không thấp hơn thanh chính
            else
            {
                ghostTimer -= dt;
                if (ghostTimer <= 0f) ghostShown = Mathf.MoveTowards(ghostShown, shown, ghostSpeed * dt);
            }

            float width = barInner != null ? barInner.rect.width : 0f;
            if (fillMask != null) fillMask.padding = new Vector4(0f, 0f, width * (1f - shown), 0f);
            if (ghostMask != null) ghostMask.padding = new Vector4(0f, 0f, width * (1f - ghostShown), 0f);
            if (tipGlow != null)
            {
                tipGlow.gameObject.SetActive(shown > 0.01f);
                tipGlow.anchoredPosition = new Vector2(shown * width, 0f);
            }

            // ---- hiệu ứng nền: ánh nước chạy ngang, bọt khí nổi lên
            if (shimmer != null)
                shimmer.anchoredPosition = new Vector2(Mathf.Repeat(now / 2.8f, 1f) * width * 1.3f - width * 0.15f, 0f);
            float rise = barInner != null ? barInner.rect.height + 2f : 36f;   // bọt nổi tới mép trên của thanh
            for (int i = 0; i < bubbleImages.Length; i++)
            {
                float t = Mathf.Repeat(now * (0.45f + 0.05f * (i % 5)) + i * 0.37f, 1f);
                bubbles[i].anchoredPosition = new Vector2(bubbles[i].anchoredPosition.x, Mathf.Lerp(-3f, rise, t));
                if (bubbleImages[i] != null) bubbleImages[i].color = new Color(1f, 1f, 1f, Mathf.Sin(t * Mathf.PI) * 0.75f);
            }

            // ---- nháy trắng, rung
            if (flashTimer > 0f) flashTimer -= dt;
            if (flash != null) flash.color = new Color(1f, 1f, 1f, 0.7f * Mathf.Clamp01(flashTimer / FlashTime));
            if (shakeTimer > 0f) shakeTimer -= dt;
            if (panel != null)
            {
                float k = Mathf.Clamp01(shakeTimer / ShakeTime);
                panel.anchoredPosition = panelHome + new Vector2(Mathf.Sin(now * 70f) * shakeAmount * k, 0f);
            }

            // ---- máu thấp: viền đỏ nhấp nháy
            bool low = ratio > 0f && ratio < lowHealth;
            float pulse = low ? 0.5f + 0.5f * Mathf.Sin(now * 8f) : 0f;
            if (glow != null) glow.color = new Color(1f, 0.16f, 0.27f, pulse * 0.9f);
            if (frame != null) frame.color = Color.Lerp(Color.white, new Color(1f, 0.62f, 0.62f), pulse);

            // ---- chữ
            Set(nameLabel, bossName);
            Set(nameShadow, bossName);
            string percent = Mathf.CeilToInt(ratio * 100f) + "%";
            Set(percentLabel, percent);
            Set(percentShadow, percent);
            Set(phaseNumeral, Roman(phase));
        }

        private static void Set(TMP_Text label, string text)
        {
            if (label != null && label.text != text) label.text = text;
        }

        private static string Roman(int n) => n <= 1 ? "I" : n == 2 ? "II" : n == 3 ? "III" : n.ToString();
    }
}
