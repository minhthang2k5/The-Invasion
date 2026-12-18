using Invasion.Data;
using Invasion.Player;
using UnityEditor;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>
    /// MEC-01: hiệu ứng nước động khi bơi. Import hình Art/VFX/SwimWake (sinh bởi Docs/ArtPreview/gen_swim_wake.py),
    /// tạo Data/SwimWakeConfig.asset nếu chưa có, gắn PlayerSwimWake vào Player.prefab.
    /// Chạy lại an toàn: không ghi đè số đã chỉnh trong config.
    /// </summary>
    public static class SwimWakeBuilder
    {
        private const string Art = "Assets/_Project/Art/VFX/SwimWake";
        private const string ConfigPath = "Assets/_Project/Data/SwimWakeConfig.asset";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";

        [MenuItem("Invasion/B/9. Hiệu ứng nước động khi bơi")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            var config = AssetDatabase.LoadAssetAtPath<SwimWakeConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SwimWakeConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            if (config.strand.material == null) config.strand.material = StrandMaterial();
            if (config.ripple.sprite == null) config.ripple.sprite = Import("wake_ripple");
            if (config.bubble.sprite == null) config.bubble.sprite = Import("wake_bubble");
            EditorUtility.SetDirty(config);

            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                if (!root.TryGetComponent(out PlayerSwimWake wake)) wake = root.AddComponent<PlayerSwimWake>();
                var so = new SerializedObject(wake);
                so.FindProperty("config").objectReferenceValue = config;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[SwimWakeBuilder] Xong: Player.prefab có hiệu ứng nước động, chỉnh số ở Data/SwimWakeConfig.");
        }

        private static Material StrandMaterial()
        {
            string path = $"{Art}/WaterStrand.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sprite = Import("wake_strand");
            var shader = Shader.Find("Invasion/WaterStrand");
            if (sprite == null || shader == null)
            {
                Debug.LogError("[SwimWakeBuilder] Thiếu wake_strand.png hoặc shader Invasion/WaterStrand – sẽ không có dải nước.");
                return null;
            }
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.mainTexture = sprite.texture;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Sprite Import(string name)
        {
            string path = $"{Art}/{name}.png";
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
            {
                Debug.LogError($"[SwimWakeBuilder] Thiếu {path} – chạy Docs/ArtPreview/gen_swim_wake.py.");
                return null;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 128f;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true; // bọt và gợn sóng hiện nhỏ hơn ảnh gốc nhiều
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
