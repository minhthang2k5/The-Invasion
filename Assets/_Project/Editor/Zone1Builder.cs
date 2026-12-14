using System;
using System.IO;
using Invasion.CameraSystem;
using Invasion.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Invasion.EditorTools
{
    /// <summary>
    /// LVL-B1-01: dựng Khu 1 (Ống dẫn đổ nát) vào Base1 từ hình và dữ liệu do Docs/ArtPreview/zone1/export.py xuất.
    /// Chạy lại an toàn: chỉ thay object "Khu1" và các thứ builder tự tạo.
    /// </summary>
    public static class Zone1Builder
    {
        private const string Dir = "Assets/_Project/Art/Levels/Zone1";
        private const string ScenePath = "Assets/_Project/Scenes/Base1.unity";
        private const string Prefabs = "Assets/_Project/Prefabs";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        [Serializable] private class Point { public float x, y; }
        [Serializable] private class Chunk { public string sprite; public float x, y; }
        [Serializable] private class Wall { public Vector2[] points; }
        [Serializable] private class Decor { public string kind, sprite; public float x, y, alpha; public int order; public bool flip; }
        [Serializable] private class Points { public Point station, spawn, chest, oxygen, current, hintMove, hintChest, hintDash, hintOxygen, exit; }
        [Serializable] private class Layout { public float width, height, ppu; public Chunk[] chunks; public Wall[] walls; public Decor[] decor; public Vector2[] vents; public Points points; }

        private static Material unlit;

        [MenuItem("Invasion/Màn chơi/Dựng Khu 1 vào Base1")]
        public static void Build()
        {
            var layout = JsonUtility.FromJson<Layout>(File.ReadAllText(Dir + "/zone1.json"));
            unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
            float ppu = layout.ppu;

            var scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "Khu1" || root.name == "Player" || root.name == "StatusHUD") Object.DestroyImmediate(root);
            var zone = new GameObject("Khu1").transform;

            // ---- nền nước, tàu và cột ở lớp sau, tia nắng
            var water = Sprite(zone, "Water", Import("water", 20f, new Vector2(0f, 0f)), Vector2.zero, -100);
            water.sortingOrder = -100;
            var rays = Group(zone, "LightRays");
            rays.gameObject.AddComponent<LightShimmer>();
            Sprite ray = Import("ray", 100f, new Vector2(0.5f, 1f));
            float[] rayX = { 6f, 11f, 21f, 27f, 31f, 37f, 57f, 63f, 70f };
            for (int i = 0; i < rayX.Length; i++)
            {
                var sr = Sprite(rays, "Ray", ray, new Vector2(rayX[i], layout.height - 2f), -80);
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, 16f + (i % 3) * 3f);
                sr.transform.localScale = new Vector3(1.6f + (i % 2) * 0.8f, 2.6f, 1f);
            }

            var still = Group(zone, "Ruins");
            var plants = Group(zone, "Plants");
            plants.gameObject.AddComponent<SwayDecor>();
            foreach (Decor d in layout.decor)
            {
                bool hanging = d.sprite.StartsWith("vine");
                var pivot = new Vector2(0.5f, hanging ? 1f : 0f);
                var sr = Sprite(d.kind == "sway" ? plants : still, d.sprite, Import(d.sprite, ppu, pivot), new Vector2(d.x, d.y), d.order);
                sr.flipX = d.flip;
            }

            // ---- đá và va chạm
            var rocks = Group(zone, "Rocks");
            foreach (Chunk c in layout.chunks)
                Sprite(rocks, c.sprite, Import(c.sprite, ppu, new Vector2(0f, 1f)), new Vector2(c.x, c.y), 0);

            var walls = new GameObject("Walls");
            walls.transform.SetParent(zone, false);
            var collider = walls.AddComponent<PolygonCollider2D>();
            // Khung ngoài + các vòng nước: luật chẵn lẻ khiến phần đá là đặc, nước là lỗ, mỏm đá lơ lửng lại đặc.
            collider.pathCount = layout.walls.Length + 1;
            collider.SetPath(0, new[] { new Vector2(-4f, -4f), new Vector2(layout.width + 4f, -4f),
                new Vector2(layout.width + 4f, layout.height + 4f), new Vector2(-4f, layout.height + 4f) });
            for (int i = 0; i < layout.walls.Length; i++) collider.SetPath(i + 1, layout.walls[i].points);

            // ---- hiệu ứng
            Sprite bubble = Import("bubble", 64f, new Vector2(0.5f, 0.5f));
            Vents(zone, "BubbleVents", bubble, layout.vents, 9, 3.5f);
            var snow = new GameObject("MarineSnow").AddComponent<MarineSnow>();
            snow.transform.SetParent(zone, false);
            Set(snow, "mote", Import("mote", 16f, new Vector2(0.5f, 0.5f)));
            Set(snow, "material", unlit);
            Fish(zone);

            // ---- trạm A, người chơi, camera, HUD
            Points p = layout.points;
            var station = Spawn(zone, Prefabs + "/Interactables/Station.prefab", "Station_A", new Vector2(p.station.x, p.station.y + 4f));
            var checkpoint = new SerializedObject(station.GetComponent<Checkpoint>());
            checkpoint.FindProperty("id").stringValue = "b1_station_a";
            checkpoint.FindProperty("isStartCheckpoint").boolValue = true;
            checkpoint.ApplyModifiedPropertiesWithoutUndo();

            var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Player.prefab"), scene);
            player.transform.position = new Vector3(p.spawn.x, p.spawn.y, 0f);
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/UI/StatusHUD.prefab"), scene);

            Camera cam = Object.FindAnyObjectByType<Camera>();
            cam.orthographicSize = 4f;
            cam.transform.position = new Vector3(p.spawn.x, p.spawn.y, -10f);
            var follow = cam.GetComponent<CameraFollow2D>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow2D>();
            Set(follow, "target", player.transform);
            var serialized = new SerializedObject(follow);
            serialized.FindProperty("bounds").rectValue = new Rect(0f, 0f, layout.width, layout.height);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // ---- oxy, rương, khe dash
            Spawn(zone, Prefabs + "/Interactables/OxygenPoint.prefab", "OxygenPoint_Z1", new Vector2(p.oxygen.x, p.oxygen.y + 0.8f));
            Chest(zone, ppu, bubble, new Vector2(p.chest.x, p.chest.y));
            Gap(zone, bubble, new Vector2(p.current.x, p.current.y));

            Hint(zone, p.hintMove, new Vector2(1f, 9f), "Bơi bằng W A S D");
            Hint(zone, p.hintChest, new Vector2(4f, 2f), "Dưới đáy có rương. Lại gần rồi bấm E");
            Hint(zone, p.hintDash, new Vector2(1f, 4f), "Nước đẩy ngược: bấm Space để dash qua");
            Hint(zone, p.hintOxygen, new Vector2(2f, 6f), "Bấm E ở con trai để nạp oxy");
            Hint(zone, p.exit, new Vector2(1f, 6f), "Hết Khu 1. Khu 2 đang được dựng");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            SteamVentBuilder.Build(); // bẫy hơi nóng ở lối xuống rương
            Zone2Builder.Build();     // Khu 2 nối tiếp bên phải
            Debug.Log("[Zone1Builder] Xong. Mở Base1 và bấm Play.");
        }

        // Khe dash: vùng đẩy ngắn (người chơi rộng ~1,7 nên tầm ảnh hưởng ~2,5 unit, dash qua được),
        // đẩy mạnh hơn lực bơi nên bơi thường không lọt.
        private static void Gap(Transform zone, Sprite bubble, Vector2 position)
        {
            var go = new GameObject("DashGapCurrent");
            go.transform.SetParent(zone, false);
            go.transform.position = position;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(0.8f, 4f);
            var current = go.AddComponent<CurrentZone>();
            var serialized = new SerializedObject(current);
            serialized.FindProperty("direction").vector2Value = Vector2.left;
            serialized.FindProperty("strength").floatValue = 110f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var flow = new GameObject("CurrentBubbles").AddComponent<CurrentBubbles>();
            flow.transform.SetParent(zone, false);
            flow.transform.position = position;
            Set(flow, "bubble", bubble);
            Set(flow, "material", unlit);
        }

        private static void Chest(Transform zone, float ppu, Sprite bubble, Vector2 position)
        {
            var go = new GameObject("TreasureChest");
            go.transform.SetParent(zone, false);
            go.transform.position = position;
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 1.4f;
            trigger.offset = new Vector2(0f, 0.7f);
            Sprite closed = Import("chest_closed", ppu, new Vector2(0.5f, 0.12f));
            Sprite open = Import("chest_open", ppu, new Vector2(0.5f, 0.12f));
            var body = Sprite(go.transform, "Visual", closed, position, 2);
            var burst = Vents(go.transform, "Burst", bubble, new[] { position + new Vector2(0f, 0.8f) }, 14, 2.4f);
            var chest = go.AddComponent<TreasureChest>();
            Set(chest, "body", body);
            Set(chest, "closedSprite", closed);
            Set(chest, "openSprite", open);
            Set(chest, "burst", burst);
        }

        private static BubbleVents Vents(Transform parent, string name, Sprite bubble, Vector2[] positions, int perVent, float height)
        {
            var vents = new GameObject(name).AddComponent<BubbleVents>();
            vents.transform.SetParent(parent, false);
            var serialized = new SerializedObject(vents);
            serialized.FindProperty("bubble").objectReferenceValue = bubble;
            serialized.FindProperty("material").objectReferenceValue = unlit;
            SerializedProperty array = serialized.FindProperty("vents");
            array.arraySize = positions.Length;
            for (int i = 0; i < positions.Length; i++) array.GetArrayElementAtIndex(i).vector2Value = positions[i];
            serialized.FindProperty("perVent").intValue = perVent;
            serialized.FindProperty("height").floatValue = height;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return vents;
        }

        private static void Fish(Transform zone)
        {
            var go = new GameObject("BackgroundFish");
            go.transform.SetParent(zone, false);
            var serialized = new SerializedObject(go.AddComponent<BackgroundFish>());
            SerializedProperty frames = serialized.FindProperty("frames");
            frames.arraySize = 8;
            for (int i = 0; i < 8; i++)
                frames.GetArrayElementAtIndex(i).objectReferenceValue = Import($"fish_{i}", 240f, new Vector2(0.5f, 0.5f));
            serialized.FindProperty("material").objectReferenceValue = unlit;
            // Đường bơi từng đàn để mặc định trong BackgroundFish (chỉnh ở Inspector nếu cần).
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Hint(Transform zone, Point at, Vector2 size, string message)
        {
            var go = new GameObject("Hint");
            go.transform.SetParent(zone, false);
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size;
            var serialized = new SerializedObject(go.AddComponent<HintZone>());
            serialized.FindProperty("message").stringValue = message;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject Spawn(Transform parent, string prefabPath, string name, Vector2 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath), parent);
            go.name = name;
            go.transform.position = position;
            return go;
        }

        private static Transform Group(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static SpriteRenderer Sprite(Transform parent, string name, Sprite sprite, Vector2 position, int order)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent, false);
            sr.transform.position = position;
            sr.sprite = sprite;
            sr.sharedMaterial = unlit; // hình đã vẽ sẵn sáng tối, không cần đèn 2D
            sr.sortingOrder = order;
            return sr;
        }

        private static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Sprite Import(string name, float ppu, Vector2 pivot)
        {
            string path = $"{Dir}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (importer.textureType == TextureImporterType.Sprite && importer.spritePixelsPerUnit == ppu
                && settings.spritePivot == pivot && !importer.mipmapEnabled)
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
