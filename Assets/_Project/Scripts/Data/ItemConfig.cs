using UnityEngine;

namespace Invasion.Data
{
    /// <summary>Nhóm vật phẩm, quyết định chỗ dùng (nâng cấp giáp/súng, mở cửa boss, đọc nhật ký...).</summary>
    public enum ItemKind
    {
        Metal,      // kim loại bạc/vàng/kim cương – nâng cấp giáp (MEC-07)
        Gem,        // đá đột biến – nâng cấp súng (MEC-07)
        BossItem,   // vật phẩm rơi từ boss
        Journal,    // nhật ký nghiên cứu, đọc trong Tab
        Consumable, // vật phẩm dùng được (để dành)
        Special     // vật phẩm đặc biệt – gắn vào ô trang bị của súng / giáp ở trạm (MEC-08)
    }

    // MEC-02 / UI-BASE-01: một loại vật phẩm. Mỗi loại một asset trong Data/Items, liệt kê trong ItemDatabase.
    [CreateAssetMenu(menuName = "Invasion/Item", fileName = "Item")]
    public class ItemConfig : ScriptableObject
    {
        [Tooltip("Id duy nhất, được ghi vào bản lưu. Đừng đổi sau khi đã có người chơi lưu game.")]
        public string id;
        public string displayName;
        public ItemKind kind;
        public Sprite icon;
        [Tooltip("Màu quầng sáng sau icon trong túi đồ (chỉ để nhìn).")]
        public Color accentColor = Color.white;
        [Tooltip("Số lượng tối đa trong một ô túi đồ. 1 = không gộp chồng.")]
        [Min(1)] public int maxStack = 99;
        [TextArea(2, 6)] public string description;

        public static string KindName(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.Metal: return "Kim loại";
                case ItemKind.Gem: return "Đá đột biến";
                case ItemKind.BossItem: return "Vật phẩm boss";
                case ItemKind.Journal: return "Nhật ký";
                case ItemKind.Special: return "Vật phẩm đặc biệt";
                default: return "Vật phẩm";
            }
        }
    }
}
