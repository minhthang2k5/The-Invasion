using Invasion.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// UI-HUD-01: cảnh báo hết oxy. Khung đỏ nhấp nháy, hơi nước đọng góc kính, mũi tên, sóng nhịp tim và huy hiệu
    /// bình khí cạn + chữ "HẾT OXY". Giữa màn hình để trống; canvas nằm dưới HUD nên thanh máu/oxy vẫn rõ.
    /// Vị trí theo khung 1920x1080.
    /// </summary>
    public class OxygenWarning : MonoBehaviour
    {
        private const float Loop = 2.4f;

        [SerializeField] private CanvasGroup group;
        [SerializeField] private Graphic fog;
        [SerializeField] private Graphic redEdge;
        [SerializeField] private Graphic frame;
        [Tooltip("Thứ tự: trên-trái, trên-phải, dưới-trái, dưới-phải.")]
        [SerializeField] private Graphic[] corners;
        [Tooltip("3 mũi tên bên trái rồi 3 mũi tên bên phải, từ ngoài vào trong.")]
        [SerializeField] private Graphic[] chevrons;
        [SerializeField] private RawImage heartbeat;

        [Header("Huy hiệu")]
        [SerializeField] private RectTransform tank;
        [SerializeField] private Graphic tankBar;
        [SerializeField] private RectTransform needle;
        [SerializeField] private Graphic iconGlow;
        [SerializeField] private Graphic textGlow;
        [SerializeField] private Graphic glitchLeft;
        [SerializeField] private Graphic glitchRight;

        [SerializeField] private float fadeSpeed = 3f;

        private PlayerHealth health;
        private PlayerOxygen oxygen;
        private Vector2 tankHome;
        private Vector2[] cornerHomes;
        private float time;

        private void Start()
        {
            health = FindAnyObjectByType<PlayerHealth>();
            if (health != null) oxygen = health.GetComponent<PlayerOxygen>();
            tankHome = tank.anchoredPosition;
            cornerHomes = new Vector2[corners.Length];
            for (int i = 0; i < corners.Length; i++) cornerHomes[i] = corners[i].rectTransform.anchoredPosition;
            group.alpha = 0f;
        }

        private void Update()
        {
            bool show = oxygen != null && oxygen.IsEmpty && !health.IsDead;
            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, fadeSpeed * Time.deltaTime);
            if (group.alpha <= 0f)
            {
                time = 0f;
                return;
            }

            time += Time.deltaTime; // tạm dừng thì đứng yên
            float t = time / Loop;
            float wave = Mathf.Sin(t * 3f * 2f * Mathf.PI);
            float on = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.35f, 0.35f, wave));
            float breathe = Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI));

            Alpha(fog, 0.35f + 0.3f * breathe);
            Alpha(redEdge, on);
            Alpha(frame, 0.2f + 0.43f * on);
            for (int i = 0; i < corners.Length; i++)
            {
                Alpha(corners[i], 0.47f + 0.53f * on);
                Vector2 inward = new Vector2(i % 2 == 0 ? 1f : -1f, i < 2 ? -1f : 1f);
                corners[i].rectTransform.anchoredPosition = cornerHomes[i] + inward * (12f * on);
            }
            for (int i = 0; i < chevrons.Length; i++)
                Alpha(chevrons[i], 0.9f * Mathf.Max(0f, Mathf.Sin((3f * t - (i % 3) * 0.16f) * 2f * Mathf.PI)));
            heartbeat.uvRect = new Rect(t * 4f, 0f, 2f, 1f);

            // bình rung từng cơn, vạch cuối và quầng đỏ nhấp nháy, kim rung quanh vạch 0
            float jitter = 3.3f * Mathf.Sin(t * 14f * 2f * Mathf.PI) * Mathf.Max(0f, Mathf.Sin(t * 2f * 2f * Mathf.PI));
            tank.anchoredPosition = tankHome + new Vector2(jitter, 0f);
            float blink = wave > 0f ? 1f : 0f;
            Alpha(tankBar, blink);
            needle.localRotation = Quaternion.Euler(0f, 0f, -140f - 6f * Mathf.Sin(t * 9f * 2f * Mathf.PI));
            Alpha(iconGlow, 0.45f + 0.4f * blink);
            Alpha(textGlow, Mathf.Min(1f, 0.75f + 0.25f * blink));
            bool glitch = Mathf.Repeat(t * 2f, 1f) < 0.09f;
            Alpha(glitchLeft, glitch ? 0.85f : 0f);
            Alpha(glitchRight, glitch ? 0.85f : 0f);
        }

        private static void Alpha(Graphic graphic, float alpha)
        {
            Color color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }
    }
}
