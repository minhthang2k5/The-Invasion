using System;
using System.Collections.Generic;
using System.IO;
using Invasion.CameraSystem;
using Invasion.Data;
using Invasion.Enemies;
using Invasion.UI;
using TMPro;
using Invasion.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Invasion.EditorTools
{
    /// <summary>
    /// LVL-B1-02: dựng Khu 2 (khoang sinh vật biến dị) nối sau Khu 1 trong Base1, từ dữ liệu do
    /// Docs/ArtPreview/zone2/export.py xuất. Chạy lại an toàn: chỉ thay object "Khu2".
    /// </summary>
    public static class Zone2Builder
    {
        private const string Dir = "Assets/_Project/Art/Levels/Zone2";
        private const string Zone1Dir = "Assets/_Project/Art/Levels/Zone1";
        private const string ScenePath = "Assets/_Project/Scenes/Base1.unity";
        private const string Prefabs = "Assets/_Project/Prefabs";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string DarkMaterialPath = "Assets/_Project/Art/Levels/Zone2/Darkness.mat";

        [Serializable] private class Point { public float x, y; }
        [Serializable] private class Sized { public float x, y, w, h, ppu; }
        [Serializable] private class Chunk { public string sprite; public float x, y, ppu; public int order; }
        [Serializable] private class Wall { public Vector2[] points; }
        [Serializable] private class Decor { public string kind, sprite; public float x, y, ppu, px, py; public int order; public bool flip; }
        [Serializable] private class Glow { public string sprite, halo; public float x, y, radius, r, g, b; }
        [Serializable] private class Falling { public string point, root; public float x, y, floor, delay; }
        [Serializable] private class Piece { public string sprite; public float x, y; }
        [Serializable] private class Bounds2 { public float x0, y0, x1, y1; }
        [Serializable] private class Points { public Point tutor, checkpoint, arrival, chest, hintAttack, hintRock, hintDark, hintChest, exit; }
        [Serializable]
        private class Layout
        {
            public float ox, oy, width, height, waterLead;
            public Chunk[] chunks; public Sized[] solids; public Wall[] walls; public Bounds2 world;
            public Decor[] decor; public Vector2[] vents, fish, jelly, clams;
            public Glow[] glows; public Falling[] falling; public Piece[] pieces;
            public Sized darkness, boulder; public Points points;
        }

        private static Material unlit;

        [MenuItem("Invasion/Màn chơi/Dựng Khu 2 vào Base1")]
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            // Nạp sau khi mở scene, mở scene có thể gỡ asset đã nạp trước đó.
            var layout = JsonUtility.FromJson<Layout>(File.ReadAllText(Dir + "/zone2.json"));
            unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);

            var khu1 = GameObject.Find("Khu1");
            if (khu1 == null)
            {
                Debug.LogError("[Zone2Builder] Chưa có Khu1 trong Base1. Chạy 'Dựng Khu 1 vào Base1' trước.");
                return;
            }
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "Khu2") Object.DestroyImmediate(root);
            var zone = new GameObject("Khu2").transform;

            Terrain(zone, khu1.transform, layout);
            Scenery(zone, layout);
            Creatures(zone, layout);
            Puzzles(zone, layout);
            QuartzCave(zone, layout);
            Camera(layout);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Zone2Builder] Xong. Mở Base1 và bấm Play.");
        }

        private static void Terrain(Transform zone, Transform khu1, Layout layout)
        {
            var origin = new Vector2(layout.ox, layout.oy);
            Sprite(zone, "Water", Import(Dir + "/water", 16f, Vector2.zero), origin - new Vector2(layout.waterLead, 0f), -99);
            Sprite solid = Import(Dir + "/solid", 16f, new Vector2(0f, 1f));
            foreach (Sized s in layout.solids)
                Sprite(zone, "DeepRock", solid, new Vector2(s.x, s.y), -1).transform.localScale = new Vector3(s.w, s.h, 1f);
            var rocks = Group(zone, "Rocks");
            foreach (Chunk c in layout.chunks)
                Sprite(rocks, c.sprite, Import($"{Dir}/{c.sprite}", c.ppu, new Vector2(0f, 1f)), new Vector2(c.x, c.y), c.order);

            // Một collider chung cho cả hai khu để chỗ nối không bị bịt.
            Transform oldWalls = khu1.Find("Walls");
            if (oldWalls != null) Object.DestroyImmediate(oldWalls.gameObject);
            var walls = new GameObject("Walls");
            walls.transform.SetParent(zone, false);
            var collider = walls.AddComponent<PolygonCollider2D>();
            Bounds2 b = layout.world;
            collider.pathCount = layout.walls.Length + 1;
            collider.SetPath(0, new[] { new Vector2(b.x0 - 4f, b.y0 - 4f), new Vector2(b.x1 + 4f, b.y0 - 4f),
                new Vector2(b.x1 + 4f, b.y1 + 4f), new Vector2(b.x0 - 4f, b.y1 + 4f) });
            for (int i = 0; i < layout.walls.Length; i++) collider.SetPath(i + 1, layout.walls[i].points);

            // Lời nhắn cuối Khu 1 không còn đúng.
            foreach (var hint in khu1.GetComponentsInChildren<HintZone>())
            {
                var so = new SerializedObject(hint);
                SerializedProperty message = so.FindProperty("message");
                if (!message.stringValue.StartsWith("Hết Khu 1")) continue;
                message.stringValue = "Phía trước là khoang sinh vật biến dị";
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void Scenery(Transform zone, Layout layout)
        {
            var still = Group(zone, "Ruins");
            var plants = Group(zone, "Plants");
            plants.gameObject.AddComponent<SwayDecor>();
            foreach (Decor d in layout.decor)
            {
                bool fromZone1 = d.sprite.StartsWith("blade_") || d.sprite.StartsWith("vine_") || d.sprite.StartsWith("coral_");
                var sr = Sprite(d.kind == "sway" ? plants : still, d.sprite,
                    Import($"{(fromZone1 ? Zone1Dir : Dir)}/{d.sprite}", d.ppu, new Vector2(d.px, d.py)), new Vector2(d.x, d.y), d.order);
                sr.flipX = d.flip;
            }

            var rays = Group(zone, "LightRays");
            rays.gameObject.AddComponent<LightShimmer>();
            Sprite ray = Import(Zone1Dir + "/ray", 100f, new Vector2(0.5f, 1f));
            float[] rayX = { 6f, 12f, 25f, 33f, 40f, 47f, 54f };
            for (int i = 0; i < rayX.Length; i++)
            {
                var sr = Sprite(rays, "Ray", ray, new Vector2(layout.ox + rayX[i], layout.oy + layout.height - 1.5f), -80);
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, 16f + (i % 3) * 3f);
                sr.transform.localScale = new Vector3(1.6f + (i % 2) * 0.8f, 2.8f, 1f);
            }

            Vents(zone, "BubbleVents", Import(Zone1Dir + "/bubble", 64f, Center), layout.vents, 8, 3f);

            // Đàn cá xa: mỗi đàn một đường bơi cố định trong Khu 2.
            var school = new GameObject("BackgroundFish");
            school.transform.SetParent(zone, false);
            var serialized = new SerializedObject(school.AddComponent<BackgroundFish>());
            SerializedProperty frames = serialized.FindProperty("frames");
            frames.arraySize = 8;
            for (int i = 0; i < 8; i++)
                frames.GetArrayElementAtIndex(i).objectReferenceValue = Import($"{Zone1Dir}/fish_{i}", 240f, Center);
            serialized.FindProperty("material").objectReferenceValue = unlit;
            // x, y (tính từ góc trên trái của Khu 2), nửa đường bơi, tốc độ, số con, dài cá, độ đậm, lệch pha
            float[][] lanes =
            {
                new[] { 9f, 6.5f, 5f, 1.2f, 22f, 0.22f, 0.7f, 0f },
                new[] { 40f, 4.5f, 12f, 1.8f, 40f, 0.25f, 0.8f, 0.6f },
                new[] { 66f, 22f, 6f, 1.1f, 24f, 0.2f, 0.55f, 1.3f },
                new[] { 84f, 24f, 8f, 1.4f, 28f, 0.21f, 0.55f, 0.4f },
            };
            SerializedProperty list = serialized.FindProperty("lanes");
            list.arraySize = lanes.Length;
            for (int i = 0; i < lanes.Length; i++)
            {
                SerializedProperty lane = list.GetArrayElementAtIndex(i);
                float[] v = lanes[i];
                lane.FindPropertyRelative("center").vector2Value = new Vector2(layout.ox + v[0], layout.oy + layout.height - v[1]);
                lane.FindPropertyRelative("halfWidth").floatValue = v[2];
                lane.FindPropertyRelative("speed").floatValue = v[3];
                lane.FindPropertyRelative("count").intValue = (int)v[4];
                lane.FindPropertyRelative("spread").vector2Value = new Vector2(0.65f, 0.3f);
                lane.FindPropertyRelative("length").floatValue = v[5];
                lane.FindPropertyRelative("alpha").floatValue = v[6];
                lane.FindPropertyRelative("phase").floatValue = v[7];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Creatures(Transform zone, Layout layout)
        {
            var group = Group(zone, "Enemies");
            foreach (Vector2 at in layout.fish) Spawn(group, Prefabs + "/Enemies/FishRed.prefab", "FishRed", at);
            foreach (Vector2 at in layout.jelly) Spawn(group, Prefabs + "/Enemies/JellyPurple.prefab", "JellyPurple", at);

            // Con cá tập: trâu hơn và cắn nhẹ để kịp thử súng, dao.
            var config = AssetDatabase.LoadAssetAtPath<EnemyConfig>("Assets/_Project/Data/Enemies/FishRedTutorial.asset");
            if (config == null)
            {
                config = Object.Instantiate(AssetDatabase.LoadAssetAtPath<EnemyConfig>("Assets/_Project/Data/Enemies/FishRed.asset"));
                config.maxHealth = 160f;
                config.damage = 6f;
                config.contactDamage = 4f;
                config.patrolRadius = 1.5f;
                config.chaseSpeed = 3f;
                config.lungeSpeed = 8f;
                config.recoverTime = 1.4f;
                AssetDatabase.CreateAsset(config, "Assets/_Project/Data/Enemies/FishRedTutorial.asset");
            }
            var tutor = Spawn(group, Prefabs + "/Enemies/FishRed.prefab", "FishRed_Tutorial", new Vector2(layout.points.tutor.x, layout.points.tutor.y));
            Set(tutor.GetComponent<FishChaser>(), "config", config);
        }

        private static void Puzzles(Transform zone, Layout layout)
        {
            Points p = layout.points;
            Sprite bubble = Import(Zone1Dir + "/bubble", 64f, Center);

            // ---- tảng đá nứt xanh
            var rock = new GameObject("BreakableRock");
            rock.transform.SetParent(zone, false);
            rock.transform.position = new Vector2(layout.boulder.x, layout.boulder.y);
            var capsule = rock.AddComponent<CapsuleCollider2D>();
            capsule.direction = CapsuleDirection2D.Vertical;
            capsule.size = new Vector2(layout.boulder.w * 0.82f, layout.boulder.h);
            var frames = new Sprite[20];
            for (int i = 0; i < frames.Length; i++) frames[i] = Import($"{Dir}/boulder_{i:00}", layout.boulder.ppu, Center);
            var body = Sprite(rock.transform, "Visual", frames[0], rock.transform.position, 6);
            var breakable = rock.AddComponent<BreakableRock>(); // tự thêm AudioSource
            rock.GetComponent<AudioSource>().playOnAwake = false;
            Set(breakable, "body", body);
            Set(breakable, "bubble", bubble);
            Set(breakable, "material", unlit);
            Set(breakable, "knockSound", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/crab_orange_block.wav"));
            Set(breakable, "breakSound", Clip("rock_break"));
            var serialized = new SerializedObject(breakable);
            Fill(serialized, "frames", frames);
            var pieces = new Sprite[layout.pieces.Length];
            SerializedProperty offsets = serialized.FindProperty("pieceOffsets");
            offsets.arraySize = pieces.Length;
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i] = Import($"{Dir}/{layout.pieces[i].sprite}", layout.boulder.ppu, Center);
                offsets.GetArrayElementAtIndex(i).vector2Value = new Vector2(layout.pieces[i].x, layout.pieces[i].y);
            }
            Fill(serialized, "pieces", pieces);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // ---- điểm lưu, trai oxy, gợi ý
            var checkpoint = new GameObject("Checkpoint_Z2");
            checkpoint.transform.SetParent(zone, false);
            checkpoint.transform.position = new Vector2(p.checkpoint.x, p.checkpoint.y);
            var area = checkpoint.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(1.5f, 6f);
            var entry = checkpoint.AddComponent<Checkpoint>();
            var saved = new SerializedObject(entry);
            saved.FindProperty("id").stringValue = "b1_z2_entry";
            saved.ApplyModifiedPropertiesWithoutUndo();

            // ---- chuyển cảnh thác bong bóng hai chiều. Cổng nằm ngay mép màn: bơi chạm mép mới chuyển.
            var station = GameObject.Find("Khu1/Station_A");
            Gate(zone, "Transition_Khu1_Khu2", new Vector2(Zone1Right, p.checkpoint.y), new Vector2(p.arrival.x, p.arrival.y),
                entry, "KHU 2", "Khoang sinh vật biến dị", bubble);
            Gate(zone, "Transition_Khu2_Khu1", new Vector2(layout.ox, p.checkpoint.y), new Vector2(Zone1Right - 3.5f, p.checkpoint.y),
                station != null ? station.GetComponent<Checkpoint>() : null, "KHU 1", "Ống dẫn đổ nát", bubble);

            foreach (Vector2 at in layout.clams)
                Spawn(zone, Prefabs + "/Interactables/OxygenPoint.prefab", "OxygenPoint_Z2", at + Vector2.up * 0.8f);

            Hint(zone, p.hintAttack, new Vector2(1.5f, 7f), "Chuột trái: bắn súng. Chuột phải: chém dao");
            Hint(zone, p.hintRock, new Vector2(1.5f, 6f), "Đá chặn lối! Súng không phá được. Bấm Q");
            Hint(zone, p.hintDark, new Vector2(4f, 2f), "Phía dưới tối đen, bám theo ánh thạch anh");
            Hint(zone, p.hintChest, new Vector2(2f, 4f), "Coi chừng thạch anh rơi trên đầu");
            Hint(zone, p.exit, new Vector2(1.5f, 7f), "Hết Khu 2. Khu 3 đang được dựng");
        }

        private static void QuartzCave(Transform zone, Layout layout)
        {
            var cave = Group(zone, "QuartzCave");
            Points p = layout.points;

            // ---- rương
            var chestObject = new GameObject("TreasureChest");
            chestObject.transform.SetParent(cave, false);
            chestObject.transform.position = new Vector2(p.chest.x, p.chest.y);
            var trigger = chestObject.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 1.4f;
            trigger.offset = new Vector2(0f, 0.7f);
            var pivot = new Vector2(0.5f, 0.12f);
            Sprite closed = Import(Zone1Dir + "/chest_closed", 80f, pivot), open = Import(Zone1Dir + "/chest_open", 80f, pivot);
            var lid = Sprite(chestObject.transform, "Visual", closed, chestObject.transform.position, 2);
            var burst = Vents(chestObject.transform, "Burst", Import(Zone1Dir + "/bubble", 64f, Center),
                new[] { (Vector2)chestObject.transform.position + Vector2.up * 0.8f }, 14, 2.4f);
            var chest = chestObject.AddComponent<TreasureChest>();
            var chestData = new SerializedObject(chest);
            chestData.FindProperty("id").stringValue = "b1_z2_chest";
            chestData.ApplyModifiedPropertiesWithoutUndo();
            Set(chest, "body", lid);
            Set(chest, "closedSprite", closed);
            Set(chest, "openSprite", open);
            Set(chest, "burst", burst);

            // ---- tinh thể phát sáng và bóng tối
            var lamps = new Vector3[layout.glows.Length];
            var colors = new Color[layout.glows.Length];
            var halos = new SpriteRenderer[layout.glows.Length];
            var crystals = Group(cave, "GlowCrystals");
            for (int i = 0; i < layout.glows.Length; i++)
            {
                Glow g = layout.glows[i];
                var at = new Vector2(g.x, g.y);
                halos[i] = Sprite(crystals, "Halo", Import($"{Dir}/{g.halo}", 48f, Center), at, 21);
                Sprite(crystals, "Crystal", Import($"{Dir}/{g.sprite}", 48f, Center), at, 22);
                lamps[i] = new Vector3(g.x, g.y, g.radius);
                colors[i] = new Color(g.r, g.g, g.b);
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(DarkMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Invasion/Darkness"));
                AssetDatabase.CreateAsset(material, DarkMaterialPath);
            }
            var dark = Sprite(cave, "Darkness", Import(Dir + "/darkness", 8f, new Vector2(0f, 1f)),
                new Vector2(layout.darkness.x, layout.darkness.y), 20);
            dark.sharedMaterial = material;
            var overlay = new SerializedObject(dark.gameObject.AddComponent<DarknessOverlay>());
            SerializedProperty lampList = overlay.FindProperty("lamps"), colorList = overlay.FindProperty("colors"), haloList = overlay.FindProperty("halos");
            lampList.arraySize = colorList.arraySize = haloList.arraySize = lamps.Length;
            for (int i = 0; i < lamps.Length; i++)
            {
                lampList.GetArrayElementAtIndex(i).vector3Value = lamps[i];
                colorList.GetArrayElementAtIndex(i).colorValue = colors[i];
                haloList.GetArrayElementAtIndex(i).objectReferenceValue = halos[i];
            }
            overlay.FindProperty("chest").objectReferenceValue = chestObject.transform;
            overlay.ApplyModifiedPropertiesWithoutUndo();

            // ---- thạch anh rơi
            var config = AssetDatabase.LoadAssetAtPath<FallingQuartzConfig>("Assets/_Project/Data/FallingQuartzConfig.asset");
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<FallingQuartzConfig>();
                AssetDatabase.CreateAsset(config, "Assets/_Project/Data/FallingQuartzConfig.asset");
            }
            if (config.fallSound == null) config.fallSound = Clip("quartz_fall");
            if (config.smashSound == null) config.smashSound = Clip("quartz_smash");
            EditorUtility.SetDirty(config);
            var shards = new Sprite[4];
            for (int i = 0; i < 4; i++) shards[i] = Import($"{Dir}/shard_{i}", 80f, Center);
            foreach (Falling f in layout.falling)
            {
                var holder = new GameObject("FallingQuartz");
                holder.transform.SetParent(cave, false);
                holder.transform.position = new Vector2(f.x, f.y);
                Sprite(holder.transform, "Root", Import($"{Dir}/{f.root}", 80f, new Vector2(0.5f, 0.86f)), holder.transform.position, 22);
                var point = Sprite(holder.transform, "Crystal", Import($"{Dir}/{f.point}", 80f, new Vector2(0.5f, 1f)), holder.transform.position, 21);
                var quartz = holder.AddComponent<FallingQuartz>();
                var data = new SerializedObject(quartz);
                data.FindProperty("config").objectReferenceValue = config;
                data.FindProperty("crystal").objectReferenceValue = point;
                data.FindProperty("material").objectReferenceValue = unlit;
                data.FindProperty("floorY").floatValue = f.floor;
                data.FindProperty("delay").floatValue = f.delay;
                Fill(data, "shards", shards);
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.SaveAssets();
        }

        // Camera: mỗi khu một khung, nối liền nhau ở ống ra Khu 1.
        private static void Camera(Layout layout)
        {
            var follow = Object.FindAnyObjectByType<CameraFollow2D>();
            var serialized = new SerializedObject(follow);
            SerializedProperty rooms = serialized.FindProperty("rooms");
            rooms.arraySize = 2;
            rooms.GetArrayElementAtIndex(0).rectValue = new Rect(0f, 0f, Zone1Right, 27f); // Khu 1
            rooms.GetArrayElementAtIndex(1).rectValue = new Rect(layout.ox, layout.oy, layout.width, layout.height);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Gate(Transform zone, string name, Vector2 edge, Vector2 arrival, Checkpoint checkpoint,
            string title, string subtitle, Sprite bubble)
        {
            var go = new GameObject(name);
            go.transform.SetParent(zone, false);
            go.transform.position = edge;
            var area = go.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(0.5f, 9f); // chỉ lấn vào trong 0,25 unit
            var transition = go.AddComponent<ZoneTransition>();
            var data = new SerializedObject(transition);
            data.FindProperty("arrival").vector2Value = arrival;
            data.FindProperty("title").stringValue = title;
            data.FindProperty("subtitle").stringValue = subtitle;
            data.ApplyModifiedPropertiesWithoutUndo();
            Set(transition, "checkpoint", checkpoint);
            Set(transition, "font", AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Fonts/VietnameseUI SDF.asset"));
            Set(transition, "bubble", bubble);
        }

        // ---------------------------------------------------------------- tiện ích

        private static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/SFX/{name}.wav");

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private const float Zone1Right = 76f;   // mép phải của Khu 1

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

        private static BubbleVents Vents(Transform parent, string name, Sprite bubble, IReadOnlyList<Vector2> positions, int perVent, float height)
        {
            var vents = new GameObject(name).AddComponent<BubbleVents>();
            vents.transform.SetParent(parent, false);
            var serialized = new SerializedObject(vents);
            serialized.FindProperty("bubble").objectReferenceValue = bubble;
            serialized.FindProperty("material").objectReferenceValue = unlit;
            SerializedProperty array = serialized.FindProperty("vents");
            array.arraySize = positions.Count;
            for (int i = 0; i < positions.Count; i++) array.GetArrayElementAtIndex(i).vector2Value = positions[i];
            serialized.FindProperty("perVent").intValue = perVent;
            serialized.FindProperty("height").floatValue = height;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return vents;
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
            sr.sharedMaterial = unlit;
            sr.sortingOrder = order;
            return sr;
        }

        private static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Fill(SerializedObject target, string field, Sprite[] sprites)
        {
            SerializedProperty array = target.FindProperty(field);
            array.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }

        // Ảnh của Khu 1 đã import sẵn theo thông số riêng thì giữ nguyên, chỉ import ảnh chưa đúng.
        private static Sprite Import(string pathNoExt, float ppu, Vector2 pivot)
        {
            string path = pathNoExt + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            bool shared = path.StartsWith(Zone1Dir) && importer.textureType == TextureImporterType.Sprite;
            if (!shared && (importer.textureType != TextureImporterType.Sprite || Mathf.Abs(importer.spritePixelsPerUnit - ppu) > 0.01f
                || (settings.spritePivot - pivot).sqrMagnitude > 0.0001f || importer.mipmapEnabled))
            {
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
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
