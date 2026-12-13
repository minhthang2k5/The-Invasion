using System.Collections.Generic;
using Invasion.Core;
using Invasion.Player;
using Invasion.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// UI-HUD-01 (GDD 9.1): gợi ý tương tác và thông báo ngắn bằng uGUI (thay phần OnGUI của DebugHUD).
    /// - Gợi ý nổi ngay trên vật thể gần nhất, phím E vẽ thành nút bàn phím; ẩn khi tạm dừng / đã gục.
    /// - Thông báo xếp chồng giữa phía trên màn hình, màu và biểu tượng theo ToastKind
    ///   (Warning cam đỏ "!", Success xanh lá "+", Info xanh lam "i"). Cùng nội dung lặp lại thì nảy lên và kéo dài, không chồng thêm.
    /// Chạy theo thời gian thực (unscaled) để vẫn hiện khi game tạm dừng.
    /// </summary>
    public class PromptToastHUD : MonoBehaviour
    {
        [Header("Gợi ý tương tác")]
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private RectTransform prompt;
        [SerializeField] private CanvasGroup promptGroup;
        [SerializeField] private GameObject promptKey;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private Image promptBorder;
        [Tooltip("Khoảng cách (unit) từ đỉnh vùng tương tác tới gợi ý.")]
        [SerializeField] private float promptGap = 0.25f;
        [SerializeField] private Color promptColor = new Color(0.55f, 0.86f, 0.95f);
        [SerializeField] private Color promptDisabledColor = new Color(0.5f, 0.55f, 0.62f);

        [Header("Thông báo")]
        [SerializeField] private RectTransform toastContainer;
        [SerializeField] private ToastView toastTemplate;
        [SerializeField] private int maxToasts = 4;
        [SerializeField] private float infoTime = 2.2f;
        [SerializeField] private float warningTime = 3f;
        [SerializeField] private float fadeIn = 0.15f;
        [SerializeField] private float fadeOut = 0.35f;
        [SerializeField] private Color infoColor = new Color(0.45f, 0.8f, 1f);
        [SerializeField] private Color successColor = new Color(0.42f, 0.95f, 0.55f);
        [SerializeField] private Color warningColor = new Color(1f, 0.48f, 0.32f);

        private readonly List<ToastView> toasts = new List<ToastView>();
        private PlayerInteractor interactor;
        private PlayerHealth health;
        private Camera cam;
        private bool paused;
        private float promptAlpha;
        private string shownPrompt;

        private void Awake()
        {
            toastTemplate.gameObject.SetActive(false);
            promptGroup.alpha = 0f;
        }

        private void Start()
        {
            interactor = FindAnyObjectByType<PlayerInteractor>();
            if (interactor != null) health = interactor.GetComponent<PlayerHealth>();
        }

        private void OnEnable()
        {
            GameEvents.ToastShown += OnToast;
            GameEvents.PauseChanged += OnPause;
        }

        private void OnDisable()
        {
            GameEvents.ToastShown -= OnToast;
            GameEvents.PauseChanged -= OnPause;
        }

        private void OnPause(bool value) => paused = value;

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            UpdatePrompt(dt);
            UpdateToasts(dt);
        }

        // ---------------------------------------------------------------- gợi ý tương tác

        private void UpdatePrompt(float dt)
        {
            InteractableBase target = interactor != null ? interactor.Current : null;
            string text = target != null ? target.Prompt : null;
            bool visible = !string.IsNullOrEmpty(text) && !paused && (health == null || !health.IsDead);

            if (visible)
            {
                if (text != shownPrompt) SetPromptText(text);
                PlaceAbove(target);
            }
            promptAlpha = Mathf.MoveTowards(promptAlpha, visible ? 1f : 0f, dt / 0.12f);
            promptGroup.alpha = promptAlpha;
            float pop = visible ? Mathf.Lerp(0.85f, 1f, promptAlpha) : 1f;
            prompt.localScale = new Vector3(pop, pop, 1f);
        }

        private void SetPromptText(string text)
        {
            shownPrompt = text;
            // "[E] Mở rương" → nút E + "Mở rương". Không có [E] (vd "Điểm oxy đang hồi (5s)") → chữ xám, không có nút.
            bool usable = text.StartsWith("[E]");
            promptKey.SetActive(usable);
            promptText.text = usable ? text.Substring(3).Trim() : text;
            promptText.color = usable ? Color.white : promptDisabledColor;
            promptBorder.color = usable ? promptColor : promptDisabledColor;
        }

        private void PlaceAbove(InteractableBase target)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            var col = target.GetComponent<Collider2D>();
            Vector3 world = col != null
                ? new Vector3(col.bounds.center.x, col.bounds.max.y + promptGap, 0f)
                : target.transform.position + Vector3.up;
            Vector2 screen = cam.WorldToScreenPoint(world);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local)) return;
            // Giữ gợi ý trong màn hình.
            Vector2 half = canvasRect.rect.size * 0.5f;
            float w = prompt.rect.width * 0.5f + 20f;
            local.x = Mathf.Clamp(local.x, -half.x + w, half.x - w);
            local.y = Mathf.Clamp(local.y, -half.y + 20f, half.y - prompt.rect.height - 20f);
            prompt.anchoredPosition = local;
        }

        // ---------------------------------------------------------------- thông báo

        private void OnToast(string message, ToastKind kind)
        {
            if (string.IsNullOrEmpty(message)) return;
            float life = kind == ToastKind.Warning ? warningTime : infoTime;

            foreach (var existing in toasts) // lặp lại cùng nội dung: làm mới, không thêm thẻ
            {
                if (existing.Message != message) continue;
                existing.Age = Mathf.Min(existing.Age, fadeIn);
                existing.Lifetime = life;
                existing.transform.SetAsLastSibling();
                return;
            }

            while (toasts.Count >= maxToasts)
            {
                Destroy(toasts[0].gameObject);
                toasts.RemoveAt(0);
            }

            var view = Instantiate(toastTemplate, toastContainer);
            view.gameObject.SetActive(true);
            switch (kind)
            {
                case ToastKind.Warning: view.Setup(message, warningColor, "!"); break;
                case ToastKind.Success: view.Setup(message, successColor, "+"); break;
                default: view.Setup(message, infoColor, "i"); break;
            }
            view.Age = 0f;
            view.Lifetime = life;
            view.Apply(0f, 1.15f);
            toasts.Add(view);
        }

        private void UpdateToasts(float dt)
        {
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var t = toasts[i];
                t.Age += dt;
                if (t.Age >= t.Lifetime)
                {
                    Destroy(t.gameObject);
                    toasts.RemoveAt(i);
                    continue;
                }
                float alpha = Mathf.Min(1f, t.Age / fadeIn) * Mathf.Clamp01((t.Lifetime - t.Age) / fadeOut);
                float pop = 1f + 0.15f * (1f - Mathf.Clamp01(t.Age / (fadeIn * 1.6f)));
                t.Apply(alpha, pop);
            }
        }
    }
}
