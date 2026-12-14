using Invasion.Data;
using Invasion.World;
using UnityEditor;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>
    /// Gắn rương phát đồ (Chest) lên rương của các khu: đồ theo bảng rơi đồ, hình theo khu (ảnh ở
    /// Art/Interactables/Chests, sinh bằng Docs/ArtPreview/chest/gen_chests.py): "wreck" đắm tàu, "temple" đền thờ.
    /// </summary>
    public static class LevelChestBuilder
    {
        private const string PickupPrefabPath = "Assets/_Project/Prefabs/Interactables/ItemPickup.prefab";

        private const string ArtDir = "Assets/_Project/Art/Interactables/Chests";
        private const string OpenSoundPath = "Assets/_Project/Audio/SFX/chest_open.wav";
        private const string LootSoundPath = "Assets/_Project/Audio/SFX/chest_loot.wav";

        public static void Add(GameObject go, string id, string tablePath, SpriteRenderer visual, string style, Behaviour openEffect)
        {
            var chest = go.GetComponent<Chest>();
            var so = new SerializedObject(chest != null ? chest : go.AddComponent<Chest>());
            Sprite closed = Import($"chest_{style}_closed"), open = Import($"chest_{style}_open");
            visual.sprite = closed;
            so.FindProperty("dropHeight").floatValue = 2f; // trên nắp rương đang mở
            so.FindProperty("id").stringValue = id;
            so.FindProperty("lootTable").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LootTable>(tablePath);
            so.FindProperty("pickupPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ItemPickup>(PickupPrefabPath);
            so.FindProperty("visual").objectReferenceValue = visual;
            so.FindProperty("closedSprite").objectReferenceValue = closed;
            so.FindProperty("openSprite").objectReferenceValue = open;
            so.FindProperty("openEffect").objectReferenceValue = openEffect;
            so.FindProperty("openSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(OpenSoundPath);
            so.FindProperty("lootSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(LootSoundPath);
            so.ApplyModifiedPropertiesWithoutUndo();
            openEffect.enabled = false; // bong bóng chỉ phun khi rương đã mở
        }

        private static Sprite Import(string name)
        {
            string path = $"{ArtDir}/{name}.png";
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spritePixelsPerUnit = 200f;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0.5f, 0.075f); // chân rương, lớp cát lún nhẹ xuống nền
            settings.alphaIsTransparency = true;
            settings.mipmapEnabled = false;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
