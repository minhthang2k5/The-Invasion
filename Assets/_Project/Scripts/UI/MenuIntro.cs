using UnityEngine;

namespace Invasion.UI
{
    /// <summary>
    /// UI-MENU-01: hiệu ứng mở menu: từng phần tử (tiêu đề, các nút...) lần lượt hiện dần và trượt vào từ bên trái.
    /// Chỉ chạy một lần khi scene mở.
    /// </summary>
    public class MenuIntro : MonoBehaviour
    {
        [SerializeField] private RectTransform[] items;
        [SerializeField] private float delay = 0.15f;
        [SerializeField] private float stagger = 0.07f;
        [SerializeField] private float duration = 0.45f;
        [SerializeField] private float offset = 60f;

        private CanvasGroup[] groups;
        private Vector2[] homes;
        private float time;
        private bool started;

        private void Awake()
        {
            groups = new CanvasGroup[items.Length];
            homes = new Vector2[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null) continue;
                groups[i] = items[i].GetComponent<CanvasGroup>();
                if (groups[i] == null) groups[i] = items[i].gameObject.AddComponent<CanvasGroup>();
                groups[i].alpha = 0f;
            }
        }

        private void Update()
        {
            if (!started)
            {
                // Lấy vị trí gốc sau khi layout (VerticalLayoutGroup của cột nút) đã xếp xong.
                Canvas.ForceUpdateCanvases();
                for (int i = 0; i < items.Length; i++)
                    if (items[i] != null) homes[i] = items[i].anchoredPosition;
                started = true;
            }
            time += Time.unscaledDeltaTime;
            Apply();
            if (time > delay + stagger * items.Length + duration) enabled = false;
        }

        private void Apply()
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null) continue;
                float t = Mathf.Clamp01((time - delay - i * stagger) / duration);
                float e = 1f - Mathf.Pow(1f - t, 3f);
                groups[i].alpha = e;
                items[i].anchoredPosition = homes[i] + new Vector2(-offset * (1f - e), 0f);
            }
        }
    }
}
