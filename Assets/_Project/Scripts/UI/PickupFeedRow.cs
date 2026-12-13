using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    // UI-HUD-01: một dòng trong PickupFeed (icon + "+N tên"). PickupFeed tạo, gộp số lượng và xóa.
    public class PickupFeedRow : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text label;

        public string Key { get; private set; }
        public int Count { get; private set; }
        public float Age { get; set; }

        public void Setup(string key, Sprite sprite, Color color)
        {
            Key = key;
            Count = 0;
            icon.gameObject.SetActive(sprite != null);
            icon.sprite = sprite;
            label.color = color;
        }

        public void Add(int amount, string name)
        {
            Count += amount;
            label.text = $"+{Count} {name}";
        }

        public void Apply(float alpha, float scale)
        {
            group.alpha = alpha;
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
