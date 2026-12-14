using Invasion.Data;
using Invasion.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>LVL-B1-01: đặt bọt biển phun hơi nóng ở lối xuống hốc rương của Khu 1. Chỉ đụng object "SteamVent".</summary>
    public static class SteamVentBuilder
    {
        private const string Dir = "Assets/_Project/Art/Levels/Zone1";
        private const string ConfigPath = "Assets/_Project/Data/SteamVentConfig.asset";
        private const string ScenePath = "Assets/_Project/Scenes/Base1.unity";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private static readonly Vector2 Position = new Vector2(34.3f, 8f);   // vách trái của lối xuống

        [MenuItem("Invasion/Màn chơi/Gắn khe hơi nóng vào Khu 1")]
        public static void Build()
        {
            var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);

            var scene = EditorSceneManager.OpenScene(ScenePath);
            // Nạp sau khi mở scene, mở scene có thể gỡ asset đã nạp trước đó.
            var config = AssetDatabase.LoadAssetAtPath<SteamVentConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SteamVentConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
                AssetDatabase.SaveAssets();
            }
            var zone = GameObject.Find("Khu1");
            if (zone == null)
            {
                Debug.LogError("[SteamVentBuilder] Chưa có Khu1 trong Base1. Chạy 'Dựng Khu 1 vào Base1' trước.");
                return;
            }
            Transform old = zone.transform.Find("SteamVent");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var root = new GameObject("SteamVent");
            root.transform.SetParent(zone.transform, false);
            root.transform.position = Position;

            var pivot = new Vector2(70f / 240f, 0.5f);
            Sprite[] idle = Frames("vent_idle", 14, 80f, pivot);
            Sprite[] warn = Frames("vent_warn", 10, 80f, pivot);
            Sprite[] fire = Frames("vent_fire", 14, 80f, pivot);
            Sprite[] steam = Frames("steam", 10, 128f, new Vector2(0.5f, 0.5f), "{0}_{1}");
            var bubble = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "/bubble.png");

            var body = new GameObject("Sponge").AddComponent<SpriteRenderer>();
            body.transform.SetParent(root.transform, false);
            body.sprite = idle[0];
            body.sharedMaterial = unlit;
            body.sortingOrder = 8;

            // Thân bọt biển là vật cản cứng: không lách được sát vách.
            var block = root.AddComponent<BoxCollider2D>();
            block.offset = new Vector2(0.6f, 0f);
            block.size = new Vector2(1.5f, 1.1f);

            var serialized = new SerializedObject(root.AddComponent<SteamVent>());
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.FindProperty("body").objectReferenceValue = body;
            serialized.FindProperty("bubble").objectReferenceValue = bubble;
            serialized.FindProperty("material").objectReferenceValue = unlit;
            Fill(serialized, "idleFrames", idle);
            Fill(serialized, "warnFrames", warn);
            Fill(serialized, "fireFrames", fire);
            Fill(serialized, "puffSprites", steam);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[SteamVentBuilder] Xong.");
        }

        private static void Fill(SerializedObject target, string field, Sprite[] sprites)
        {
            SerializedProperty array = target.FindProperty(field);
            array.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }

        private static Sprite[] Frames(string name, int count, float ppu, Vector2 pivot, string format = "{0}_{1:00}")
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                string path = $"{Dir}/{string.Format(format, name, i)}.png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
                frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return frames;
        }
    }
}
