using System.Collections.Generic;
using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using UnityEngine;

namespace Invasion.UI
{
    /// <summary>
    /// UI-HUD-01 (GDD 9.1): thông báo ngắn khi nhặt vật phẩm / nhận XP ở góc dưới phải, tự mờ đi rồi thu gọn.
    /// Nhặt cùng loại liên tiếp thì gộp số trên một dòng ("+3 Bạc"), không chồng thêm dòng.
    /// Thông báo thất bại (túi đầy...) vẫn đi qua toast của PromptToastHUD.
    /// </summary>
    public class PickupFeed : MonoBehaviour
    {
        private const string XpKey = "__xp";

        [SerializeField] private RectTransform container;
        [SerializeField] private PickupFeedRow rowTemplate;
        [SerializeField] private int maxRows = 5;
        [SerializeField] private float lifetime = 2.6f;
        [SerializeField] private float fadeIn = 0.12f;
        [SerializeField] private float fadeOut = 0.5f;
        [SerializeField] private Color itemColor = Color.white;
        [SerializeField] private Color xpColor = new Color(1f, 0.85f, 0.35f);

        private readonly List<PickupFeedRow> rows = new List<PickupFeedRow>();
        private ItemDatabase database;

        private void Awake() => rowTemplate.gameObject.SetActive(false);

        private void Start()
        {
            var inventory = FindAnyObjectByType<Inventory>();
            if (inventory != null) database = inventory.Database;
        }

        private void OnEnable()
        {
            GameEvents.ItemPicked += OnItemPicked;
            GameEvents.XpGained += OnXpGained;
        }

        private void OnDisable()
        {
            GameEvents.ItemPicked -= OnItemPicked;
            GameEvents.XpGained -= OnXpGained;
        }

        private void OnItemPicked(string id, int count)
        {
            var item = database != null ? database.Get(id) : null;
            Push(id, item != null ? item.icon : null, itemColor, count, item != null ? item.displayName : id);
        }

        private void OnXpGained(int amount, Vector2 source) => Push(XpKey, null, xpColor, amount, "XP");

        private void Push(string key, Sprite icon, Color color, int amount, string name)
        {
            PickupFeedRow row = rows.Find(r => r.Key == key);
            if (row == null)
            {
                while (rows.Count >= maxRows)
                {
                    Destroy(rows[0].gameObject);
                    rows.RemoveAt(0);
                }
                row = Instantiate(rowTemplate, container);
                row.gameObject.SetActive(true);
                row.Setup(key, icon, color);
                rows.Add(row);
            }
            row.Add(amount, name);
            row.Age = 0f;
            row.transform.SetAsLastSibling(); // mới nhất ở dưới cùng
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = rows.Count - 1; i >= 0; i--)
            {
                var r = rows[i];
                r.Age += dt;
                if (r.Age >= lifetime)
                {
                    Destroy(r.gameObject);
                    rows.RemoveAt(i);
                    continue;
                }
                float alpha = Mathf.Min(1f, r.Age / fadeIn) * Mathf.Clamp01((lifetime - r.Age) / fadeOut);
                float pop = 1f + 0.12f * (1f - Mathf.Clamp01(r.Age / (fadeIn * 2f)));
                r.Apply(alpha, pop);
            }
        }
    }
}
