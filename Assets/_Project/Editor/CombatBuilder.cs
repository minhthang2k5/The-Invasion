using Invasion.Data;
using Invasion.Player;
using Invasion.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>ART + MEC-05: import đạn/bia, điền chỉ số vũ khí, gắn PlayerCombat, đặt bia tập vào _Sandbox_A.</summary>
    public static class CombatBuilder
    {
        private const string ArtDir = "Assets/_Project/Art/Combat";
        private const string DummyPath = "Assets/_Project/Prefabs/Interactables/TrainingDummy.prefab";
        private const string PlayerPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string ScenePath = "Assets/_Project/Scenes/_Sandbox_A.unity";

        [MenuItem("Invasion/Chiến đấu/Gắn bắn, chém và bia tập")]
        public static void Build()
        {
            Sprite bullet = Import("bullet_basic");
            Sprite impact = Import("impact_basic");
            Sprite dummy = Import("training_dummy");

            var gun = AssetDatabase.LoadAssetAtPath<WeaponConfig>("Assets/_Project/Data/Weapons/GunBasic.asset");
            var knife = AssetDatabase.LoadAssetAtPath<WeaponConfig>("Assets/_Project/Data/Weapons/KnifeBasic.asset");
            if (gun.cooldown <= 0f) // chỉ điền lần đầu, sau đó nhóm chỉnh trong asset
            {
                gun.damage = 10f;
                gun.cooldown = 0.25f;
                gun.projectileSprite = bullet;
                gun.impactSprite = impact;
                gun.projectileSpeed = 18f;
                gun.range = 9f;
                gun.projectileRadius = 0.12f;
                EditorUtility.SetDirty(gun);
            }
            if (knife.cooldown <= 0f)
            {
                knife.damage = 25f;
                knife.cooldown = 0.4f;
                knife.reach = 1f;
                knife.hitRadius = 0.8f;
                knife.hitDelay = 0.1f;
                EditorUtility.SetDirty(knife);
            }
            AssetDatabase.SaveAssets();

            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPath);
            if (root.GetComponent<PlayerCombat>() == null) root.AddComponent<PlayerCombat>();
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPath);
            PrefabUtility.UnloadPrefabContents(root);

            GameObject prefab = BuildDummy(dummy);
            var scene = EditorSceneManager.OpenScene(ScenePath);
            if (Object.FindAnyObjectByType<TrainingDummy>() == null)
            {
                foreach (var position in new[] { new Vector2(4.5f, -1.2f), new Vector2(7.5f, 1.5f) })
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    instance.transform.position = position;
                }
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("[CombatBuilder] Xong. Mở _Sandbox_A, bấm Play, bắn/chém vào bia.");
        }

        private static GameObject BuildDummy(Sprite sprite)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(DummyPath);
            if (existing != null) return existing;

            var square = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Placeholder/Square.png");
            var root = new GameObject("TrainingDummy");
            var col = root.AddComponent<CircleCollider2D>();
            col.radius = 0.6f;

            SpriteRenderer body = Renderer(root.transform, "Body", sprite, Color.white, 5);
            Renderer(root.transform, "HealthBack", square, new Color(0f, 0f, 0f, 0.7f), 6)
                .transform.SetLocalPositionAndRotation(new Vector3(0f, 1.05f), Quaternion.identity);
            root.transform.Find("HealthBack").localScale = new Vector3(1.24f, 0.18f, 1f);
            SpriteRenderer fill = Renderer(root.transform, "HealthFill", square, new Color(0.35f, 0.95f, 0.45f), 7);
            fill.transform.localPosition = new Vector3(0f, 1.05f);
            fill.transform.localScale = new Vector3(1.16f, 0.11f, 1f);

            var text = new GameObject("Damage").AddComponent<TextMesh>();
            text.transform.SetParent(root.transform, false);
            text.transform.localPosition = new Vector3(0f, 1.45f);
            text.anchor = TextAnchor.MiddleCenter;
            text.fontSize = 64;
            text.characterSize = 0.07f;
            text.color = new Color(1f, 0.85f, 0.3f);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var textRenderer = text.GetComponent<MeshRenderer>();
            textRenderer.sharedMaterial = text.font.material;
            textRenderer.sortingOrder = 25;

            var dummy = root.AddComponent<TrainingDummy>();
            var serialized = new SerializedObject(dummy);
            serialized.FindProperty("body").objectReferenceValue = body;
            serialized.FindProperty("healthFill").objectReferenceValue = fill.transform;
            serialized.FindProperty("label").objectReferenceValue = text;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, DummyPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static SpriteRenderer Renderer(Transform parent, string name, Sprite sprite, Color color, int order)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent, false);
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        private static Sprite Import(string name)
        {
            string path = $"{ArtDir}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 180f;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
