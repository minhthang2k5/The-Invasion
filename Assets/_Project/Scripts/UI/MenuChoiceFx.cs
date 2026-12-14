using Invasion.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// UI-MENU-01: một mục của menu chính. Đang chọn (rê chuột hoặc phím mũi tên) thì chữ to và sáng lên, hai con cá
    /// hiện ra hai bên. Mục bị khoá thì mờ đi. Cỡ chữ theo Cài đặt.
    /// </summary>
    public class MenuChoiceFx : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        [SerializeField] private Image label;
        [SerializeField] private Image glow;
        [SerializeField] private Image leftMarker;
        [SerializeField] private Image rightMarker;
        [Tooltip("Nửa bề rộng của chữ trong ảnh (để đặt hai con cá sát chữ).")]
        [SerializeField] private float halfWidth = 90f;
        [SerializeField] private float speed = 8f;
        [SerializeField] private Color normalColor = new Color(0.78f, 0.9f, 0.94f);

        private Selectable selectable;
        private float amount, target;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            Apply();
        }

        private void OnDisable()
        {
            target = amount = 0f;
            Apply();
        }

        public void OnSelect(BaseEventData eventData) => target = 1f;
        public void OnDeselect(BaseEventData eventData) => target = 0f;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (selectable != null && selectable.IsInteractable()) UIHelpers.Select(selectable);
        }

        private void Update()
        {
            amount = Mathf.MoveTowards(amount, target, speed * Time.unscaledDeltaTime);
            Apply();
        }

        private void Apply()
        {
            float scale = Settings.TextScale;
            Vector3 size = Vector3.one * (Mathf.Lerp(0.9f, 1f, amount) * scale);
            label.rectTransform.localScale = size;
            glow.rectTransform.localScale = size;

            Color color = Color.Lerp(normalColor, Color.white, amount);
            color.a = selectable == null || selectable.IsInteractable() ? 1f : 0.4f;
            label.color = color;
            glow.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.15f, 1f, amount) * color.a);

            float x = halfWidth * scale + 52f + 5f * Mathf.Sin(Time.unscaledTime * 4f);
            Place(leftMarker, -x);
            Place(rightMarker, x);
        }

        private void Place(Image marker, float x)
        {
            var rect = marker.rectTransform;
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
            marker.color = new Color(1f, 1f, 1f, amount);
        }
    }
}
