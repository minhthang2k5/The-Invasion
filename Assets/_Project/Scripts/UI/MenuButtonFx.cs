using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// UI-MENU-01: hiệu ứng nút menu: đang chọn (rê chuột hoặc phím mũi tên) thì vạch sáng bên trái hiện ra, chữ trượt sang
    /// phải và sáng lên. Rê chuột = chọn, nên chuột và bàn phím luôn chỉ cùng một nút.
    /// </summary>
    public class MenuButtonFx : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        [SerializeField] private Image accentBar;
        [SerializeField] private RectTransform label;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private float slide = 14f;
        [SerializeField] private float speed = 12f;
        [SerializeField] private Color normalColor = new Color(0.86f, 0.91f, 0.96f);
        [SerializeField] private Color selectedColor = Color.white;

        private Selectable selectable;
        private Vector2 labelHome;
        private float amount, target;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            labelHome = label.anchoredPosition;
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
            if (Mathf.Approximately(amount, target)) return;
            amount = Mathf.MoveTowards(amount, target, speed * Time.unscaledDeltaTime);
            Apply();
        }

        private void Apply()
        {
            float e = 1f - (1f - amount) * (1f - amount); // ease-out
            label.anchoredPosition = labelHome + new Vector2(slide * e, 0f);
            if (accentBar != null)
            {
                var c = accentBar.color;
                c.a = e;
                accentBar.color = c;
                accentBar.rectTransform.localScale = new Vector3(1f, Mathf.Lerp(0.3f, 1f, e), 1f);
            }
            if (labelText != null && (selectable == null || selectable.IsInteractable()))
            {
                float alpha = labelText.alpha;
                var c = Color.Lerp(normalColor, selectedColor, e);
                c.a = alpha;
                labelText.color = c;
            }
        }
    }
}
