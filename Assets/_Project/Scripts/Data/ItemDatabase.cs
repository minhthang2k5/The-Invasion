using System.Collections.Generic;
using UnityEngine;

namespace Invasion.Data
{
    // MEC-02: danh sách mọi vật phẩm, tra theo id để dựng lại túi đồ từ bản lưu.
    [CreateAssetMenu(menuName = "Invasion/Item Database", fileName = "ItemDatabase")]
    public class ItemDatabase : ScriptableObject
    {
        public List<ItemConfig> items = new List<ItemConfig>();

        private Dictionary<string, ItemConfig> byId;

        public ItemConfig Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (byId == null) BuildIndex();
            return byId.TryGetValue(id, out var item) ? item : null;
        }

        private void BuildIndex()
        {
            byId = new Dictionary<string, ItemConfig>();
            foreach (var item in items)
            {
                if (item == null || string.IsNullOrEmpty(item.id)) continue;
                if (byId.ContainsKey(item.id))
                    Debug.LogWarning($"[ItemDatabase] Trùng id vật phẩm \"{item.id}\" ({item.name}).");
                else
                    byId.Add(item.id, item);
            }
        }

        private void OnEnable() => byId = null;
        private void OnValidate() => byId = null;
    }
}
