using System.Collections.Generic;
using System.IO;
using Invasion.Data;
using Invasion.Player;
using UnityEditor;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>
    /// MEC-08: ngoại hình theo trang bị. Import frame từng bộ giáp (Art/Characters/PlayerArmor/&lt;id&gt;/) và hình súng
    /// từng bậc (Art/Weapons/weapon_gun_t2, _t3) – ảnh sinh bởi Docs/ArtPreview/gen_gear_looks.py – với đúng thiết lập
    /// import của frame gốc (cùng PPU, pivot), tạo bảng đổi sprite Data/Looks/Look_&lt;id&gt;.asset, gán vào EquipmentConfig
    /// và gắn PlayerGearLook vào Player.prefab. Chạy lại an toàn.
    /// </summary>
    public static class GearLookBuilder
    {
        private const string ArmorArt = "Assets/_Project/Art/Characters/PlayerArmor";
        private const string SwimArt = "Assets/_Project/Art/Characters/PlayerBasicSuit";
        private const string WalkArt = "Assets/_Project/Art/Characters/PlayerWalk";
        private const string WeaponArt = "Assets/_Project/Art/Weapons";
        private const string LookDir = "Assets/_Project/Data/Looks";
        private const string EquipmentConfigPath = "Assets/_Project/Data/EquipmentConfig.asset";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";

        [MenuItem("Invasion/B/8. Ngoại hình giáp & súng theo trang bị")]
        public static void Build()
        {
            var config = AssetDatabase.LoadAssetAtPath<EquipmentConfig>(EquipmentConfigPath);
            if (config == null)
            {
                Debug.LogError("[GearLookBuilder] Chưa có EquipmentConfig – chạy menu Invasion/B/7 trước.");
                return;
            }
            AssetDatabase.Refresh();

            // 1. Gom cặp (frame gốc, frame giáp) + hình súng từng bậc, import cùng thiết lập với ảnh gốc.
            var armorPairs = new Dictionary<string, List<(string from, string to)>>();
            foreach (var armor in config.armors)
            {
                if (armor == null || string.IsNullOrEmpty(armor.id)) continue;
                string dir = $"{ArmorArt}/{armor.id}";
                if (!Directory.Exists(dir)) continue;
                var list = new List<(string, string)>();
                foreach (string file in Directory.GetFiles(dir, "*.png"))
                {
                    string name = Path.GetFileNameWithoutExtension(file);
                    string rest = name.Substring(armor.id.Length + 1);
                    string basePath = BaseFrame(rest);
                    if (basePath == null)
                    {
                        Debug.LogWarning($"[GearLookBuilder] Không có frame gốc cho {name}, bỏ qua.");
                        continue;
                    }
                    list.Add((basePath, $"{dir}/{name}.png"));
                }
                armorPairs[armor.id] = list;
            }
            var gunPaths = new Dictionary<int, string>();
            for (int tier = 2; tier <= config.gunTiers.Length; tier++)
            {
                string path = $"{WeaponArt}/weapon_gun_t{tier}.png";
                if (File.Exists(path)) gunPaths[tier] = path;
            }

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var list in armorPairs.Values)
                    foreach (var (from, to) in list) CopyImport(from, to);
                foreach (string path in gunPaths.Values) CopyImport($"{WeaponArt}/weapon_gun_basic.png", path);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            // 2. Bảng đổi sprite cho từng giáp, gán vào config. Giáp không có thư mục ảnh -> hình gốc.
            Directory.CreateDirectory(LookDir);
            int frames = 0;
            foreach (var armor in config.armors)
            {
                if (armor == null) continue;
                if (!armorPairs.TryGetValue(armor.id ?? "", out var list) || list.Count == 0)
                {
                    armor.look = null;
                    continue;
                }
                string lookPath = $"{LookDir}/Look_{armor.id}.asset";
                var set = AssetDatabase.LoadAssetAtPath<SpriteSwapSet>(lookPath);
                if (set == null)
                {
                    set = ScriptableObject.CreateInstance<SpriteSwapSet>();
                    AssetDatabase.CreateAsset(set, lookPath);
                }
                set.pairs.Clear();
                foreach (var (from, to) in list)
                {
                    var a = AssetDatabase.LoadAssetAtPath<Sprite>(from);
                    var b = AssetDatabase.LoadAssetAtPath<Sprite>(to);
                    if (a != null && b != null) set.pairs.Add(new SpriteSwapSet.Pair { from = a, to = b });
                }
                frames += set.pairs.Count;
                EditorUtility.SetDirty(set);
                armor.look = set;
            }
            for (int tier = 1; tier <= config.gunTiers.Length; tier++)
                config.gunTiers[tier - 1].sprite = gunPaths.TryGetValue(tier, out string p) ? AssetDatabase.LoadAssetAtPath<Sprite>(p) : null;
            EditorUtility.SetDirty(config);

            // 3. PlayerGearLook trên Player.prefab, dùng chung renderer với PlayerWeaponVisual.
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var visual = root.GetComponent<PlayerWeaponVisual>();
                if (visual == null)
                {
                    Debug.LogError("[GearLookBuilder] Player.prefab chưa có PlayerWeaponVisual – chạy menu Invasion/Giáp cơ bản trước.");
                    return;
                }
                var look = root.GetComponent<PlayerGearLook>() ?? root.AddComponent<PlayerGearLook>();
                var src = new SerializedObject(visual);
                var dst = new SerializedObject(look);
                foreach (string field in new[] { "body", "arm", "weapon" })
                    dst.FindProperty(field).objectReferenceValue = src.FindProperty(field).objectReferenceValue;
                dst.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[GearLookBuilder] Xong: {armorPairs.Count} bộ giáp ({frames} frame), {gunPaths.Count} hình súng theo bậc.");
        }

        // "<anim>_<i>" -> frame bơi gốc, "walk_..."/"stand_..." -> frame đi bộ gốc.
        private static string BaseFrame(string rest)
        {
            foreach (string path in new[] { $"{SwimArt}/player_basic_{rest}.png", $"{WalkArt}/player_{rest}.png" })
                if (File.Exists(path)) return path;
            return null;
        }

        private static void CopyImport(string fromPath, string toPath)
        {
            var src = AssetImporter.GetAtPath(fromPath) as TextureImporter;
            var dst = AssetImporter.GetAtPath(toPath) as TextureImporter;
            if (src == null || dst == null)
            {
                Debug.LogWarning($"[GearLookBuilder] Không import được {toPath}");
                return;
            }
            var settings = new TextureImporterSettings();
            src.ReadTextureSettings(settings);
            dst.SetTextureSettings(settings);
            dst.textureCompression = src.textureCompression;
            dst.SaveAndReimport();
        }
    }
}
