using Invasion.Data;
using Invasion.Player;
using UnityEditor;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>Import frame cá mập và điền kỹ năng cho súng cơ bản.</summary>
    public static class SkillBuilder
    {
        private const string Dir = "Assets/_Project/Art/Weapons/SharkSkill";

        [MenuItem("Invasion/Chiến đấu/Gắn kỹ năng cá mập cho súng cơ bản")]
        public static void Build()
        {
            var gun = AssetDatabase.LoadAssetAtPath<WeaponConfig>("Assets/_Project/Data/Weapons/GunBasic.asset");
            if (gun.skillIcon == null)
                gun.skillIcon = ImportIcon("Assets/_Project/Art/UI/SkillIcons/skill_icon_shark.png");
            gun.skillChargeFrames = Sequence("skill_charge", 12);
            gun.skillBurstFrames = Sequence("skill_burst", 4);
            gun.skillSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/gun_basic_skill.wav");
            if (gun.skillChargeTime <= 0f) gun.skillChargeTime = 0.6f;

            GameObject player = PrefabUtility.LoadPrefabContents("Assets/_Project/Prefabs/Player.prefab");
            if (player.GetComponent<PlayerSkillFx>() == null) player.AddComponent<PlayerSkillFx>();
            PrefabUtility.SaveAsPrefabAsset(player, "Assets/_Project/Prefabs/Player.prefab");
            PrefabUtility.UnloadPrefabContents(player);

            var frames = new Sprite[12];
            for (int i = 0; i < frames.Length; i++) frames[i] = Import($"{Dir}/skill_shark_{i:00}.png");
            gun.skillFrames = frames;
            if (gun.skillDamage <= 0f) // chỉ điền lần đầu, sau đó nhóm chỉnh trong asset
            {
                gun.skillDamage = 60f;
                gun.skillSpeed = 14f;
                gun.skillRange = 12f;
                gun.skillRadius = 0.7f;
                if (gun.skillCooldown <= 0f) gun.skillCooldown = 10f;
            }
            EditorUtility.SetDirty(gun);
            AssetDatabase.SaveAssets();
            Debug.Log("[SkillBuilder] Đã gắn kỹ năng cá mập.");
        }

        private static Sprite[] Sequence(string name, int count)
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                frames[i] = ImportIcon($"Assets/_Project/Art/Weapons/SkillCharge/{name}_{i:00}.png");
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(frames[i]));
                if (Mathf.Approximately(importer.spritePixelsPerUnit, 180f)) continue;
                importer.spritePixelsPerUnit = 180f;
                importer.SaveAndReimport();
                frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(importer.assetPath);
            }
            return frames;
        }

        private static Sprite ImportIcon(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite Import(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 190f; // thân cá dài khoảng 3 unit
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(550f / 820f, 0.48f); // giữa thân, hơi về đầu
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
