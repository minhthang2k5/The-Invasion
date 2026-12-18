using System.IO;
using Invasion.Data;
using Invasion.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>
    /// B3 (MEC-07, GDD 4.11): bảng rơi đồ cho quái và rương, LootRegistry (id quái → bảng), và LootDropper trong scene.
    /// Bảng đã có thì giữ nguyên số liệu nhóm đã chỉnh; chỉ tạo mới khi chưa có.
    /// </summary>
    public static class LootBuilder
    {
        private const string LootDir = "Assets/_Project/Data/Loot";
        private const string RegistryPath = LootDir + "/LootRegistry.asset";
        private const string ItemsData = "Assets/_Project/Data/Items";
        private const string PickupPrefabPath = "Assets/_Project/Prefabs/Interactables/ItemPickup.prefab";
        private const string FishPrefabPath = "Assets/_Project/Prefabs/Enemies/FishRed.prefab";
        private const string SandboxPath = "Assets/_Project/Scenes/_Sandbox_B.unity";
        private const string SandboxRootName = "B3_Loot";

        public const string FishRedTable = LootDir + "/Loot_FishRed.asset";
        public const string ChestCommonTable = LootDir + "/Loot_ChestCommon.asset";
        public const string ChestBranchTable = LootDir + "/Loot_ChestBranch.asset";
        public const string JellyPurpleTable = LootDir + "/Loot_JellyPurple.asset";
        public const string CrabOrangeTable = LootDir + "/Loot_CrabOrange.asset";

        [MenuItem("Invasion/B/4. Dựng bảng rơi đồ + cá thử (đặt vào _Sandbox_B)")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            InventoryBuilder.Build(); // cần vật phẩm + prefab ItemPickup
            Build();
            if (!File.Exists(SandboxPath))
            {
                Debug.LogWarning("[LootBuilder] Chưa có _Sandbox_B – chạy Invasion/B/2 trước.");
                return;
            }
            var scene = EditorSceneManager.OpenScene(SandboxPath);
            InventoryBuilder.PopulateSandbox(); // đặt lại rương (gọi PopulateSandbox bên dưới)
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[LootBuilder] Xong. Bảng rơi đồ: cá đỏ, sứa tím, cua cam, 2 loại rương. Mở _Sandbox_B, bắn cá đỏ để xem rơi đồ.");
        }

        /// <summary>Chỉ tạo bảng rơi đồ còn thiếu và đăng ký vào LootRegistry; không đụng prefab hay scene.</summary>
        [MenuItem("Invasion/B/4b. Cập nhật bảng rơi đồ (sứa, cua...)")]
        public static void BuildTablesFromMenu()
        {
            Build();
            var registry = AssetDatabase.LoadAssetAtPath<LootRegistry>(RegistryPath);
            Debug.Log($"[LootBuilder] LootRegistry có {registry.enemies.Count} loại quái: " +
                      string.Join(", ", registry.enemies.ConvertAll(e => $"{e.enemyId} ({(e.table != null ? e.table.xp : 0)} XP)")));
        }

        public static void Build()
        {
            Directory.CreateDirectory(LootDir);
            var fish = Table(FishRedTable, t =>
            {
                Add(t.random, "metal_silver", 1, 2, 0.6f);   // không phải lần nào cũng rơi
                Add(t.random, "gem_blue", 1, 1, 0.25f);
                Add(t.random, "gem_green", 1, 1, 0.1f);
                t.maxRandomDrops = 2;
            });
            // Sứa tím (50 máu, bắn điện từ xa): rơi đá nhiều hơn kim loại.
            var jelly = Table(JellyPurpleTable, t =>
            {
                Add(t.random, "gem_blue", 1, 1, 0.4f);
                Add(t.random, "metal_silver", 1, 2, 0.35f);
                Add(t.random, "gem_yellow", 1, 1, 0.12f);
                t.maxRandomDrops = 2;
                t.xp = 15;
            });
            // Cua cam (100 máu, đỡ đòn): khó hạ hơn nên rơi nhiều và quý hơn.
            var crab = Table(CrabOrangeTable, t =>
            {
                Add(t.random, "metal_silver", 1, 3, 0.65f);
                Add(t.random, "metal_gold", 1, 1, 0.3f);
                Add(t.random, "gem_red", 1, 1, 0.15f);
                t.maxRandomDrops = 2;
                t.xp = 25;
            });
            Table(ChestCommonTable, t =>
            {
                Add(t.guaranteed, "metal_silver", 2, 4, 1f);
                Add(t.random, "gem_blue", 1, 2, 0.5f);
                Add(t.random, "gem_green", 1, 1, 0.3f);
                Add(t.random, "metal_gold", 1, 1, 0.25f);
            });
            Table(ChestBranchTable, t =>
            {
                Add(t.guaranteed, "metal_gold", 1, 2, 1f);
                Add(t.random, "gem_red", 1, 1, 0.4f);
                Add(t.random, "gem_yellow", 1, 1, 0.25f);
                Add(t.random, "metal_diamond", 1, 1, 0.15f);
            });

            var registry = AssetDatabase.LoadAssetAtPath<LootRegistry>(RegistryPath);
            if (registry == null)
            {
                registry = ScriptableObject.CreateInstance<LootRegistry>();
                AssetDatabase.CreateAsset(registry, RegistryPath);
            }
            Register(registry, "fish_red", fish);
            Register(registry, "jelly_purple", jelly);
            Register(registry, "crab_orange", crab);
            EditorUtility.SetDirty(registry);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Thêm dòng id quái → bảng nếu registry chưa có id đó (không đè dòng nhóm đã chỉnh).</summary>
        private static void Register(LootRegistry registry, string enemyId, LootTable table)
        {
            if (table != null && registry.Get(enemyId) == null)
                registry.enemies.Add(new LootRegistry.Entry { enemyId = enemyId, table = table });
        }

        private static LootTable Table(string path, System.Action<LootTable> fill)
        {
            var table = AssetDatabase.LoadAssetAtPath<LootTable>(path);
            if (table != null) return table; // giữ số liệu đã chỉnh
            table = ScriptableObject.CreateInstance<LootTable>();
            fill(table);
            AssetDatabase.CreateAsset(table, path);
            return table;
        }

        private static void Add(System.Collections.Generic.List<LootTable.Entry> list, string itemId, int min, int max, float chance)
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemConfig>($"{ItemsData}/{itemId}.asset");
            if (item == null)
            {
                Debug.LogWarning($"[LootBuilder] Thiếu vật phẩm {itemId} – chạy Invasion/B/3 trước.");
                return;
            }
            list.Add(new LootTable.Entry { item = item, min = min, max = max, chance = chance });
        }

        /// <summary>Đặt LootDropper (quái chết rơi đồ) vào scene đang mở. Bỏ qua nếu chưa chạy menu B/4.</summary>
        public static void AddDropper(Transform parent = null)
        {
            var registry = AssetDatabase.LoadAssetAtPath<LootRegistry>(RegistryPath);
            var pickup = AssetDatabase.LoadAssetAtPath<ItemPickup>(PickupPrefabPath);
            if (registry == null || pickup == null) return;

            var dropper = new GameObject("LootDropper").AddComponent<LootDropper>();
            dropper.transform.SetParent(parent, false);
            var so = new SerializedObject(dropper);
            so.FindProperty("registry").objectReferenceValue = registry;
            so.FindProperty("pickupPrefab").objectReferenceValue = pickup;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Đặt LootDropper + 2 cá đỏ vào scene đang mở (_Sandbox_B) và gán bảng rơi đồ cho 2 rương thử.
        /// InventoryBuilder.PopulateSandbox gọi hàm này sau khi đặt rương.
        /// </summary>
        public static void PopulateSandbox(Transform chestGroup)
        {
            var registry = AssetDatabase.LoadAssetAtPath<LootRegistry>(RegistryPath);
            var pickup = AssetDatabase.LoadAssetAtPath<ItemPickup>(PickupPrefabPath);
            if (registry == null || pickup == null) return; // chưa chạy menu B/4

            var old = GameObject.Find(SandboxRootName);
            if (old != null) Object.DestroyImmediate(old);
            var group = new GameObject(SandboxRootName).transform;

            AddDropper(group);

            var fish = AssetDatabase.LoadAssetAtPath<GameObject>(FishPrefabPath);
            if (fish != null)
            {
                // Lòng hang trống (xem SandboxLayout của TilesetBuilder): sau cột đá đầu và trước xác tàu.
                foreach (var pos in new[] { new Vector3(26.5f, -5.5f, 0f), new Vector3(46.5f, -4.5f, 0f) })
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(fish, group);
                    go.transform.position = pos;
                }
            }

            SetChestTable(chestGroup, "Chest_A", ChestCommonTable);
            SetChestTable(chestGroup, "Chest_B", ChestBranchTable);
        }

        private static void SetChestTable(Transform group, string chestName, string tablePath)
        {
            var chest = group != null ? group.Find(chestName) : null;
            if (chest == null) return;
            var so = new SerializedObject(chest.GetComponent<Chest>());
            so.FindProperty("lootTable").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LootTable>(tablePath);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
