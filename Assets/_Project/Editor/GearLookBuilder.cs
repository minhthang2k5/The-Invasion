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
    /// từng bậc (Art/Weapons/weapon_gun_t2, _t3 – vẽ trên súng cá mập trắng, cùng import với hình súng của GunBasic) – ảnh sinh bởi Docs/ArtPreview/gen_gear_looks.py – với đúng thiết lập
    /// import của frame gốc (cùng PPU, pivot), tạo bảng đổi sprite Data/Looks/Look_&lt;id&gt;.asset, gán vào EquipmentConfig
    /// và gắn PlayerGearLook vào Player.prefab. Chạy lại an toàn.
    /// </summary>
    public static class GearLookBuilder
    {
        private const string ArmorArt = "Assets/_Project/Art/Characters/PlayerArmor";
        private const string SwimArt = "Assets/_Project/Art/Characters/PlayerBasicSuit";
        private const string WalkArt = "Assets/_Project/Art/Characters/PlayerWalk";
        private const string WeaponArt = "Assets/_Project/Art/Weapons";
        private const string IconArt = "Assets/_Project/Art/UI/Station";
        private const string CombatArt = "Assets/_Project/Art/Combat";
        private const string HudArt = "Assets/_Project/Art/UI";
        private const string HudPrefabPath = "Assets/_Project/Prefabs/UI/StatusHUD.prefab";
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
            // Icon máy nâng cấp + đạn/tia nổ màu theo bậc (thiếu file thì bậc đó dùng hình mặc định).
            var tierArt = new Dictionary<int, (string icon, string bullet, string impact, string flash)>();
            for (int tier = 1; tier <= config.gunTiers.Length; tier++)
            {
                string Existing(string p) => File.Exists(p) ? p : null;
                tierArt[tier] = (Existing($"{IconArt}/gun_icon_t{tier}.png"),
                    tier > 1 ? Existing($"{CombatArt}/bullet_t{tier}.png") : null,
                    tier > 1 ? Existing($"{CombatArt}/impact_t{tier}.png") : null,
                    tier > 1 ? Existing($"{WeaponArt}/muzzle_flash_t{tier}.png") : null);
            }

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var list in armorPairs.Values)
                    foreach (var (from, to) in list) CopyImport(from, to);
                // Súng bậc 2/3 vẽ chồng lên đúng hình súng cơ bản đang dùng (hiện là súng cá mập trắng) -> chép import của hình đó.
                string baseGun = BaseGunPath();
                foreach (string path in gunPaths.Values) CopyImport(baseGun, path);
                foreach (var armor in config.armors)
                {
                    string p = HudHelmetPath(armor);
                    if (p != null) CopyImport($"{HudArt}/hud_helmet.png", p);
                }
                foreach (var art in tierArt.Values)
                {
                    if (art.icon != null) CopyImport($"{IconArt}/gun_beams.png", art.icon);
                    if (art.bullet != null) CopyImport($"{CombatArt}/bullet_basic.png", art.bullet);
                    if (art.impact != null) CopyImport($"{CombatArt}/impact_basic.png", art.impact);
                    if (art.flash != null) CopyImport($"{WeaponArt}/muzzle_flash.png", art.flash);
                }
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
            foreach (var armor in config.armors)
            {
                if (armor == null) continue;
                string p = HudHelmetPath(armor);
                armor.hudPortrait = p != null ? AssetDatabase.LoadAssetAtPath<Sprite>(p) : null;
            }
            AddHudPortrait();
            for (int tier = 1; tier <= config.gunTiers.Length; tier++)
            {
                var t = config.gunTiers[tier - 1];
                t.sprite = gunPaths.TryGetValue(tier, out string p) ? AssetDatabase.LoadAssetAtPath<Sprite>(p) : null;
                var art = tierArt[tier];
                t.icon = art.icon != null ? AssetDatabase.LoadAssetAtPath<Sprite>(art.icon) : null;
                t.projectileSprite = art.bullet != null ? AssetDatabase.LoadAssetAtPath<Sprite>(art.bullet) : null;
                t.impactSprite = art.impact != null ? AssetDatabase.LoadAssetAtPath<Sprite>(art.impact) : null;
                t.muzzleFlash = art.flash != null ? AssetDatabase.LoadAssetAtPath<Sprite>(art.flash) : null;
            }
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

        /// <summary>Đường dẫn hình súng cơ bản đang gán trong GunBasic (A đổi sang súng cá mập trắng); thiếu thì về súng cũ.</summary>
        private static string BaseGunPath()
        {
            var gun = AssetDatabase.LoadAssetAtPath<WeaponConfig>("Assets/_Project/Data/Weapons/GunBasic.asset");
            string path = gun != null && gun.sprite != null ? AssetDatabase.GetAssetPath(gun.sprite) : null;
            return string.IsNullOrEmpty(path) ? $"{WeaponArt}/weapon_gun_basic.png" : path;
        }

        private static string HudHelmetPath(EquipmentConfig.Armor armor)
        {
            if (armor == null || string.IsNullOrEmpty(armor.id)) return null;
            string p = $"{HudArt}/hud_helmet_{armor.id}.png";
            return File.Exists(p) ? p : null;
        }

        /// <summary>Gắn HudArmorPortrait lên Image "Helmet" của StatusHUD.prefab (chỉ thêm component, không sửa gì khác).</summary>
        private static void AddHudPortrait()
        {
            if (!File.Exists(HudPrefabPath))
            {
                Debug.LogWarning("[GearLookBuilder] Không thấy StatusHUD.prefab – mũ HUD sẽ không đổi theo giáp.");
                return;
            }
            var root = PrefabUtility.LoadPrefabContents(HudPrefabPath);
            try
            {
                Transform helmet = null;
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Helmet") { helmet = t; break; }
                if (helmet == null || helmet.GetComponent<UnityEngine.UI.Image>() == null)
                {
                    Debug.LogWarning("[GearLookBuilder] StatusHUD.prefab không có Image \"Helmet\".");
                    return;
                }
                if (helmet.GetComponent<Invasion.UI.HudArmorPortrait>() == null)
                {
                    helmet.gameObject.AddComponent<Invasion.UI.HudArmorPortrait>();
                    PrefabUtility.SaveAsPrefabAsset(root, HudPrefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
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
