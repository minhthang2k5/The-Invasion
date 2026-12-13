using Invasion.Data;
using UnityEditor;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>ART: đổi hình súng cơ bản sang súng cá mập trắng (chỉ số bắn giữ nguyên).</summary>
    public static class SharkGunBuilder
    {
        private const string SpritePath = "Assets/_Project/Art/Weapons/weapon_gun_shark.png";

        [MenuItem("Invasion/Chiến đấu/Dùng hình súng cá mập trắng")]
        public static void Build()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 180f;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0.3309f, 0.4086f); // chỗ tay trước cầm
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            var gun = AssetDatabase.LoadAssetAtPath<WeaponConfig>("Assets/_Project/Data/Weapons/GunBasic.asset");
            gun.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            gun.muzzleOffset = new Vector2(0.623f, 0.05f); // trong miệng cá
            gun.displayName = "Súng cá mập trắng";
            EditorUtility.SetDirty(gun);
            AssetDatabase.SaveAssets();
            Debug.Log("[SharkGunBuilder] Súng cơ bản đã dùng hình cá mập trắng.");
        }
    }
}
