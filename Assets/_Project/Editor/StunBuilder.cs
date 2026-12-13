using Invasion.Data;
using Invasion.Player;
using UnityEditor;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>ART: thêm state tê liệt cho Player và gắn lớp hiệu ứng điện vào Player.prefab.</summary>
    public static class StunBuilder
    {
        private const string Dir = "Assets/_Project/Art/VFX/Stun";
        private const string PlayerPath = "Assets/_Project/Prefabs/Player.prefab";

        [MenuItem("Invasion/Chiến đấu/Gắn hiệu ứng tê liệt cho Player")]
        public static void Build()
        {
            PlayerSuitBuilder.BuildAnimations();

            var frames = new Sprite[10];
            for (int i = 0; i < frames.Length; i++)
            {
                string path = $"{Dir}/stun_fx_{i:00}.png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 215.6f; // khớp tỉ lệ với frame nhân vật (PPU 180)
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(118f / 240f, 1f - 108f / 200f); // tâm thân
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
                frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }

            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPath);
            Transform child = root.transform.Find("StunFx");
            if (child == null)
            {
                child = new GameObject("StunFx").transform;
                child.SetParent(root.transform, false);
            }
            var renderer = child.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = child.gameObject.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 17;
            renderer.enabled = false;

            var stun = root.GetComponent<PlayerStun>();
            if (stun == null) stun = root.AddComponent<PlayerStun>();
            var serialized = new SerializedObject(stun);
            serialized.FindProperty("config").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<PlayerConfig>("Assets/_Project/Data/PlayerConfig.asset");
            serialized.FindProperty("effect").objectReferenceValue = renderer;
            SerializedProperty array = serialized.FindProperty("effectFrames");
            array.arraySize = frames.Length;
            for (int i = 0; i < frames.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[StunBuilder] Đã gắn hiệu ứng tê liệt.");
        }
    }
}
