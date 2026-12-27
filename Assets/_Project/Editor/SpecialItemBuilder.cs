using System.Collections.Generic;
using Invasion.Data;
using UnityEditor;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>
    /// MEC-08: 6 vật phẩm đặc biệt gắn vào ô trang bị của súng / giáp. StationInteriorBuilder (menu Invasion/B/7) gọi.
    /// - Tạo Data/Items/special_*.asset (hình: Docs/ArtPreview/gen_specials.py) và thêm vào ItemDatabase.
    /// - Điền EquipmentConfig.specials nếu đang trống.
    /// - Thêm vào bảng rơi đồ, chỉ khi vừa tạo vật phẩm lần đầu.
    /// Chạy lại không ghi đè số nhóm đã chỉnh.
    /// </summary>
    public static class SpecialItemBuilder
    {
        private const string ItemsData = "Assets/_Project/Data/Items";
        private const string ItemsArt = "Assets/_Project/Art/Items";
        private const string LootDir = "Assets/_Project/Data/Loot";

        private class Def
        {
            public string id, name, desc, loot;
            public Color accent;
            public float chance;
            public EquipmentConfig.Special stats;
        }

        // Số khởi điểm, chỉnh trong EquipmentConfig.asset và bảng rơi đồ sau khi chơi thử.
        private static readonly Def[] Defs =
        {
            new Def { id = "special_fang", name = "Nanh cá mập", accent = new Color(1f, 0.4f, 0.3f), loot = "Loot_CrabOrange", chance = 0.06f,
                desc = "Chiếc nanh mẻ kẹt trong mai cua. Lắp vào nòng súng thì đạn cắm sâu hơn.",
                stats = new EquipmentConfig.Special { slot = GearSlot.Gun, source = "Cua cam", damage = 0.2f } },
            new Def { id = "special_coil", name = "Cuộn điện sứa", accent = new Color(1f, 0.85f, 0.3f), loot = "Loot_JellyPurple", chance = 0.06f,
                desc = "Cuộn dây còn giữ điện của sứa tím. Lắp vào cơ cấu nạp thì súng bắn nhanh hơn.",
                stats = new EquipmentConfig.Special { slot = GearSlot.Gun, source = "Sứa tím", fireRate = 0.2f } },
            new Def { id = "special_prism", name = "Lăng kính san hô", accent = new Color(1f, 0.45f, 0.7f), loot = "Loot_ChestBranch", chance = 0.2f,
                desc = "Tinh thể mọc trên san hô đột biến, vừa dồn năng lượng vừa làm mát nòng súng.",
                stats = new EquipmentConfig.Special { slot = GearSlot.Gun, source = "Rương nhánh phụ", damage = 0.12f, fireRate = 0.12f } },
            new Def { id = "special_scale", name = "Vảy giáp cua", accent = new Color(1f, 0.6f, 0.25f), loot = "Loot_CrabOrange", chance = 0.06f,
                desc = "Mảnh mai cua cam ghép thành tấm lót, giáp chịu đòn tốt hơn.",
                stats = new EquipmentConfig.Special { slot = GearSlot.Armor, source = "Cua cam", health = 40f } },
            new Def { id = "special_gill", name = "Mang nhân tạo", accent = new Color(0.3f, 0.75f, 1f), loot = "Loot_FishRed", chance = 0.04f,
                desc = "Màng lọc nuôi từ mang cá đỏ, tự lấy thêm oxy từ nước biển.",
                stats = new EquipmentConfig.Special { slot = GearSlot.Armor, source = "Cá đỏ", oxygen = 40f } },
            new Def { id = "special_fin", name = "Vây phản lực", accent = new Color(0.35f, 1f, 0.55f), loot = "Loot_ChestBranch", chance = 0.2f,
                desc = "Vây gắn động cơ đẩy nhỏ, bơi nhanh và lấy đà dash sớm hơn.",
                stats = new EquipmentConfig.Special { slot = GearSlot.Armor, source = "Rương nhánh phụ", dash = 0.15f, speed = 0.08f } },
        };

        public static void Build(EquipmentConfig equipment)
        {
            var db = AssetDatabase.LoadAssetAtPath<ItemDatabase>($"{ItemsData}/ItemDatabase.asset");
            var specials = new List<EquipmentConfig.Special>();
            foreach (var def in Defs)
            {
                string path = $"{ItemsData}/{def.id}.asset";
                var item = AssetDatabase.LoadAssetAtPath<ItemConfig>(path);
                bool created = item == null;
                if (created)
                {
                    item = ScriptableObject.CreateInstance<ItemConfig>();
                    item.id = def.id;
                    item.displayName = def.name;
                    item.kind = ItemKind.Special;
                    item.maxStack = 10;
                    item.accentColor = def.accent;
                    item.description = $"{def.desc} {(def.stats.slot == GearSlot.Gun ? "Gắn ở máy súng" : "Gắn ở máy giáp")} trong trạm.";
                    AssetDatabase.CreateAsset(item, path);
                }
                if (item.icon == null) item.icon = StationInteriorBuilder.ImportSprite($"{ItemsArt}/{def.id}.png", 128);
                EditorUtility.SetDirty(item);
                if (db != null && !db.items.Contains(item)) db.items.Add(item);
                if (created) AddLoot(def, item);
                def.stats.item = item;
                specials.Add(def.stats);
            }
            if (db != null) EditorUtility.SetDirty(db);
            if (equipment.specials == null || equipment.specials.Length == 0) equipment.specials = specials.ToArray();
        }

        // Thêm ở cuối danh sách: các dòng cũ vẫn tung ra đúng kết quả như trước với cùng seed.
        private static void AddLoot(Def def, ItemConfig item)
        {
            var table = AssetDatabase.LoadAssetAtPath<LootTable>($"{LootDir}/{def.loot}.asset");
            if (table == null)
            {
                Debug.LogWarning($"[SpecialItemBuilder] Không thấy {def.loot} – chạy Invasion/B/4b trước.");
                return;
            }
            table.random.Add(new LootTable.Entry { item = item, min = 1, max = 1, chance = def.chance });
            EditorUtility.SetDirty(table);
        }
    }
}
