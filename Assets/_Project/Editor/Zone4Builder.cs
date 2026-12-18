using System;
using System.Collections.Generic;
using System.IO;
using Invasion.CameraSystem;
using Invasion.Data;
using Invasion.UI;
using Invasion.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Invasion.EditorTools
{
    /// <summary>
    /// LVL-B4-01..03: dựng Khu 4 (bên trong lâu đài người cá): tiền sảnh có ba bẫy (hàm kẹp, hơi nước dưới sàn, đèn chùm rơi)
    /// rồi hai người cá lính canh trước cửa đại sảnh boss (đại sảnh làm sau). Ảnh do Docs/ArtPreview/zone4/export.py xuất.
    /// Nằm ngang ở x 300..420 (cách xa Khu 3). Vào bằng cổng lâu đài ở Khu 3, ra bằng mép trái. Chạy lại an toàn.
    /// </summary>
    public static partial class Zone4Builder
    {
        private const string Dir = "Assets/_Project/Art/Levels/Zone4";
        private const string Zone1Dir = "Assets/_Project/Art/Levels/Zone1";
        private const string Zone3Dir = "Assets/_Project/Art/Levels/Zone3";
        private const string ScenePath = "Assets/_Project/Scenes/Base1.unity";
        private const string Prefabs = "Assets/_Project/Prefabs";
        private const string DataDir = "Assets/_Project/Data";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        // Toạ độ world của hành lang: sàn ở y = FloorY, trần cao đúng 8 unit.
        private const float X0 = 300f, Length = 120f, FloorY = -146f, Height = 8f;
        private const float CeilY = FloorY + Height;
        private const string SfxDir = "Assets/_Project/Audio/SFX";
        // vị trí ngọn nến trên đèn chùm nền: (lệch x so với tâm, px từ đỉnh ảnh) - sinh bởi Docs/ArtPreview/zone4/compose_lamp.py
        private static readonly Vector2[] CandleSpots =
        {
            new Vector2(-68f, 217f), new Vector2(-40.8f, 208.2f), new Vector2(-13.6f, 206.2f), new Vector2(13.6f, 206.2f), new Vector2(40.8f, 208.2f), new Vector2(68f, 217f),
            new Vector2(-112f, 249f), new Vector2(-80f, 237.8f), new Vector2(-48f, 234.5f), new Vector2(-16f, 233.2f), new Vector2(16f, 233.2f), new Vector2(48f, 234.5f), new Vector2(80f, 237.8f), new Vector2(112f, 249f),
        };
        private const float LayerPpu = 90f, TrapPpu = 89.5f;

        [Serializable] private class Point { public float x, y; }
        [Serializable] private class Zone3Points { public Point door; }
        [Serializable] private class Zone3Info { public Zone3Points points; public Room[] rooms; }
        [Serializable] private class Room { public float x, y, w, h; }

        private static Material unlit;
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        [MenuItem("Invasion/Màn chơi/Dựng Khu 4 vào Base1")]
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
            var khu3 = GameObject.Find("Khu3");
            if (khu3 == null)
            {
                Debug.LogError("[Zone4Builder] Chưa có Khu3 trong Base1. Chạy 'Dựng Khu 3 vào Base1' trước.");
                return;
            }
            var z3 = JsonUtility.FromJson<Zone3Info>(File.ReadAllText(Zone3Dir + "/zone3.json"));
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "Khu4" || root.name == "Khu4_Boss") Object.DestroyImmediate(root);
            foreach (string stale in new[] { "Transition_Khu3_Khu4", "CastleGate" })
            {
                Transform old;
                while ((old = khu3.transform.Find(stale)) != null) Object.DestroyImmediate(old.gameObject);
            }
            var zone = new GameObject("Khu4").transform;

            Walls(zone);
            Background(zone);
            LimitBackground(zone, X0 - 30f, X0 + Length + 20f);
            Traps(zone);
            Creatures(zone);
            PlacePoints(zone, khu3.transform, z3);
            Camera(z3);
            BossHall(z3);
            BossDoorBuilder.Apply();   // cửa đại sảnh boss mở bằng E (huy hiệu đinh ba xoay, hai cánh mở)

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Zone4Builder] Xong. Mở Base1: vào cổng lâu đài ở Khu 3, hoặc dịch người chơi tới x=306, y=-143.");
        }

        // ---------------------------------------------------------------- sàn, trần, tường
        private static void Walls(Transform zone)
        {
            var walls = new GameObject("Walls");
            walls.transform.SetParent(zone, false);
            Box(walls, new Vector2(X0 + Length * 0.5f, FloorY - 1.5f), new Vector2(Length + 16f, 3f));
            Box(walls, new Vector2(X0 + Length * 0.5f, CeilY + 1.5f), new Vector2(Length + 16f, 3f));
            Box(walls, new Vector2(X0 - 4f, FloorY + Height * 0.5f), new Vector2(2f, Height + 8f));      // mặt trong x = X0 - 3
            Box(walls, new Vector2(X0 + Length + 1f, FloorY + Height * 0.5f), new Vector2(2f, Height + 8f)); // mặt trong x = X0 + Length
        }

        // Nền chỉ hiện khi camera ở trong khu này (nền parallax bám camera nên sẽ lộ ra khu khác).
        private static void LimitBackground(Transform zone, float minX, float maxX)
        {
            var limit = zone.gameObject.AddComponent<BackgroundZone>();
            var so = new SerializedObject(limit);
            so.FindProperty("background").objectReferenceValue = zone.Find("Background");
            so.FindProperty("minX").floatValue = minX;
            so.FindProperty("maxX").floatValue = maxX;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Box(GameObject go, Vector2 center, Vector2 size)
        {
            var box = go.AddComponent<BoxCollider2D>();
            box.offset = center;
            box.size = size;
        }

        // ---------------------------------------------------------------- nền parallax
        private static void Background(Transform zone)
        {
            var group = Group(zone, "Background");
            float anchorX = X0 + 7.1f;
            // (tên, file, bề rộng gạch px, follow x, order)
            var layers = new (string name, string file, float tilePx, float follow, int order)[]
            {
                ("Wall", "hall_wall", 480f, 0.94f, -50),
                ("Colonnade", "hall_colonnade", 320f, 0.78f, -45),
                ("Pillars", "hall_pillars", 1280f, 0.20f, -35),
                ("Foreground", "hall_foreground", 2400f, -0.60f, 30),
            };
            foreach (var l in layers)
            {
                var sprite = Import($"{Dir}/{l.file}", LayerPpu, new Vector2(0.5f, 108f / 820f), 4096, fullRect: true);
                var sr = Sprite(group, l.name, sprite, new Vector2(anchorX, FloorY), l.order);
                float tile = l.tilePx / LayerPpu;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(tile * Mathf.Max(3, Mathf.CeilToInt(40f / tile)), 820f / LayerPpu);
                Parallax(sr.gameObject, new Vector2(l.follow, 0f), anchorX, tile);
            }

            // đèn chùm và biểu ngữ nền giữa (follow 0.6), đung đưa; quầng ngọc trai nhấp nháy
            var mid = Group(group, "MidDecor");
            mid.position = new Vector3(anchorX, FloorY, 0f);
            Parallax(mid.gameObject, new Vector2(0.60f, 0f), anchorX, 0f);
            var sway = Group(mid, "Sway");
            sway.gameObject.AddComponent<SwayDecor>();
            var swayData = new SerializedObject(sway.GetComponent<SwayDecor>());
            swayData.FindProperty("angle").floatValue = 2.4f;
            swayData.FindProperty("speed").floatValue = 1.1f;
            swayData.ApplyModifiedPropertiesWithoutUndo();
            Sprite chandelier = Import(Dir + "/hall_chandelier", LayerPpu, new Vector2(0.5f, 1f));
            Sprite banner = Import(Dir + "/hall_banner", LayerPpu, new Vector2(0.5f, 1f));
            Sprite halo = Import(Dir + "/halo", 64f, Center);
            for (int i = -1; i <= 5; i++)
            {
                float x = anchorX + i * 14.22f;
                var c = Sprite(sway, "Chandelier", chandelier, new Vector2(x, FloorY + 7.9f), -40);
                for (int k = 0; k < CandleSpots.Length; k++)
                {
                    Vector2 spot = CandleSpots[k];
                    var g = Sprite(c.transform, "Pearl", halo, new Vector2(x + spot.x / LayerPpu, FloorY + 7.9f - spot.y / LayerPpu), -39);
                    g.transform.localScale = Vector3.one * 0.4f;
                    g.color = new Color(1f, 1f, 1f, 0f);
                    Flicker(g, 0.55f, 0.35f, 1f, true, i * 1.7f + k);
                }
                Sprite(sway, "Banner", banner, new Vector2(x + 6.4f, FloorY + 7.6f), -40);
            }

            // sàn và trần lát đá
            Sprite floorTile = Import(Dir + "/hall_floor", LayerPpu, new Vector2(0f, 1f), 2048, fullRect: true);
            var floor = Sprite(group, "Floor", floorTile, new Vector2(X0 - 4f, FloorY), 3);
            floor.drawMode = SpriteDrawMode.Tiled;
            floor.size = new Vector2(Length + 8f, 108f / LayerPpu);
            Sprite ceilTile = Import(Dir + "/hall_floor", LayerPpu, new Vector2(0f, 0f), 2048, fullRect: true);
            var ceil = Sprite(group, "Ceiling", ceilTile, new Vector2(X0 - 4f, CeilY), 3);
            ceil.drawMode = SpriteDrawMode.Tiled;
            ceil.flipY = true;
            ceil.size = new Vector2(Length + 8f, 108f / LayerPpu);

            // cửa đại sảnh boss (đóng)
            Sprite door = Import(Dir + "/boss_door", LayerPpu, new Vector2(0.5f, 0f));
            Sprite(group, "BossDoor", door, new Vector2(X0 + 116f, FloorY), -10);
        }

        private static void Parallax(GameObject go, Vector2 follow, float anchorX, float repeat)
        {
            var p = go.AddComponent<AnchoredParallax>();
            var so = new SerializedObject(p);
            so.FindProperty("follow").vector2Value = follow;
            so.FindProperty("anchor").vector2Value = new Vector2(anchorX, FloorY + Height * 0.5f);
            so.FindProperty("repeatWidth").floatValue = repeat;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- ba bẫy
        private static void Traps(Transform zone)
        {
            var group = Group(zone, "Traps");
            Sprite halo = Import(Dir + "/halo", 64f, Center);
            AudioClip Sfx(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDir + "/" + file + ".wav");
            var jawConfig = Config<JawTrapConfig>("JawTrapConfig", null);
            var steamConfig = Config<SteamVentConfig>("FloorSteamConfig", c => { c.damage = 15f; c.pushSpeed = 14f; });
            var chandelierConfig = Config<FallingQuartzConfig>("FallingChandelierConfig", c =>
            {
                var quartz = AssetDatabase.LoadAssetAtPath<FallingQuartzConfig>(DataDir + "/FallingQuartzConfig.asset");
                c.cycle = 4.2f; c.warnTime = 0.7f; c.gravity = 40f; c.regrowTime = 1.3f; c.damage = 25f;
                if (quartz != null) { c.fallSound = quartz.fallSound; c.smashSound = quartz.smashSound; }
            });
            // âm thanh bẫy đã chốt (ghi đè mỗi lần dựng để asset luôn khớp)
            jawConfig.slamSound = Sfx("trap_jaw_slam");
            steamConfig.fireSound = Sfx("trap_steam_vent");
            chandelierConfig.fallSound = Sfx("trap_chandelier_fall");   // đã gồm cả tiếng vỡ
            chandelierConfig.smashSound = null;
            foreach (ScriptableObject so in new ScriptableObject[] { jawConfig, steamConfig, chandelierConfig }) EditorUtility.SetDirty(so);
            AssetDatabase.SaveAssets();

            // ---- 1. hàm kẹp
            {
                var root = Group(group, "JawTrap");
                float x = X0 + 26f;
                root.position = new Vector3(x, FloorY, 0f);
                Sprite jaw = Import(Dir + "/jaw", TrapPpu, new Vector2(0.5f, 1f - 100f / 244f));
                Sprite rod = Import(Dir + "/rod", TrapPpu, new Vector2(0.5f, 1f), 2048, fullRect: true);
                var up = Sprite(root, "UpperJaw", jaw, new Vector2(x, CeilY), 6);
                var down = Sprite(root, "LowerJaw", jaw, new Vector2(x, FloorY), 6);
                down.flipY = true;
                var upRod = Sprite(root, "UpperRod", rod, new Vector2(x, CeilY), 5);
                var downRod = Sprite(root, "LowerRod", rod, new Vector2(x, FloorY), 5);
                downRod.flipY = true;
                foreach (var r in new[] { upRod, downRod }) { r.drawMode = SpriteDrawMode.Tiled; r.size = new Vector2(36f * 2f / TrapPpu, 1f); }
                var lampTop = Sprite(root, "LampTop", halo, new Vector2(x, CeilY - 0.25f), 7);
                var lampBottom = Sprite(root, "LampBottom", halo, new Vector2(x, FloorY + 0.25f), 7);
                lampTop.transform.localScale = lampBottom.transform.localScale = Vector3.one * 0.35f;
                var trap = root.gameObject.AddComponent<JawTrap>();
                var so = new SerializedObject(trap);
                so.FindProperty("config").objectReferenceValue = jawConfig;
                so.FindProperty("upper").objectReferenceValue = up;
                so.FindProperty("lower").objectReferenceValue = down;
                so.FindProperty("upperRod").objectReferenceValue = upRod;
                so.FindProperty("lowerRod").objectReferenceValue = downRod;
                so.FindProperty("lampTop").objectReferenceValue = lampTop;
                so.FindProperty("lampBottom").objectReferenceValue = lampBottom;
                so.FindProperty("ceilingY").floatValue = CeilY;
                so.FindProperty("floorY").floatValue = FloorY;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ---- 2. lỗ phun hơi nước dưới sàn
            {
                var root = Group(group, "FloorSteamVent");
                root.position = new Vector3(X0 + 44f, FloorY, 0f);
                Sprite off = Import(Dir + "/grate_off", TrapPpu, new Vector2(0.5f, 0.05f));
                Sprite on = Import(Dir + "/grate_on", TrapPpu, new Vector2(0.5f, 0.05f));
                var body = Sprite(root, "Grate", off, root.position, 31);
                var glow = Sprite(root, "Glow", halo, root.position + Vector3.up * 0.25f, 32);
                glow.transform.localScale = Vector3.one * 0.55f;
                glow.color = new Color(1f, 0.6f, 0.25f, 0f);
                var vent = root.gameObject.AddComponent<FloorSteamVent>();
                var so = new SerializedObject(vent);
                so.FindProperty("config").objectReferenceValue = steamConfig;
                so.FindProperty("body").objectReferenceValue = body;
                so.FindProperty("grateOff").objectReferenceValue = off;
                so.FindProperty("grateOn").objectReferenceValue = on;
                so.FindProperty("bubble").objectReferenceValue = Import(Zone1Dir + "/bubble", 64f, Center);
                so.FindProperty("glow").objectReferenceValue = glow;
                so.FindProperty("material").objectReferenceValue = unlit;
                SerializedProperty puffs = so.FindProperty("puffSprites");
                puffs.arraySize = 10;
                for (int i = 0; i < 10; i++) puffs.GetArrayElementAtIndex(i).objectReferenceValue = Import($"{Zone1Dir}/steam_{i}", 128f, Center);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ---- 3. đèn chùm pha lê rơi
            {
                var root = Group(group, "FallingChandelier");
                float x = X0 + 66f;
                root.position = new Vector3(x, FloorY, 0f);
                Sprite lampArt = Import(Dir + "/crystal_lamp", TrapPpu, new Vector2(0.5f, 1f - 128f / 300f));
                Sprite chainArt = Import(Dir + "/chain", TrapPpu, new Vector2(0.5f, 1f), 1024, fullRect: true);
                Sprite ringArt = Import(Dir + "/warn_ring", TrapPpu, Center);
                var lamp = Sprite(root, "Lamp", lampArt, new Vector2(x, CeilY - 1.9f), 7);
                var chain = Sprite(root, "Chain", chainArt, new Vector2(x, CeilY), 6);
                chain.drawMode = SpriteDrawMode.Tiled;
                chain.size = new Vector2(16f * 2f / TrapPpu, 1f);
                var ring = Sprite(root, "WarnRing", ringArt, new Vector2(x, FloorY + 0.12f), 4);
                var fall = root.gameObject.AddComponent<FallingChandelier>();
                var so = new SerializedObject(fall);
                so.FindProperty("config").objectReferenceValue = chandelierConfig;
                so.FindProperty("lamp").objectReferenceValue = lamp;
                so.FindProperty("chain").objectReferenceValue = chain;
                so.FindProperty("ring").objectReferenceValue = ring;
                so.FindProperty("material").objectReferenceValue = unlit;
                so.FindProperty("ceilingY").floatValue = CeilY;
                so.FindProperty("floorY").floatValue = FloorY;
                SerializedProperty shards = so.FindProperty("shards");
                shards.arraySize = 3;
                for (int i = 0; i < 3; i++) shards.GetArrayElementAtIndex(i).objectReferenceValue = Import($"{Dir}/shard_{i}", 64f, Center);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static T Config<T>(string name, Action<T> init) where T : ScriptableObject
        {
            string path = $"{DataDir}/{name}.asset";
            var config = AssetDatabase.LoadAssetAtPath<T>(path);
            if (config != null) return config; // giữ số nhóm đã chỉnh
            config = ScriptableObject.CreateInstance<T>();
            init?.Invoke(config);
            AssetDatabase.CreateAsset(config, path);
            return config;
        }

        // ---------------------------------------------------------------- quái, oxy, điểm lưu, rương, cổng
        private static void Creatures(Transform zone)
        {
            var group = Group(zone, "Enemies");
            const string merman = Prefabs + "/Enemies/MermanLancer.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(merman) != null)
            {
                Spawn(group, merman, "MermanLancer_Guard1", new Vector2(X0 + 95f, FloorY + 2.6f));
                Spawn(group, merman, "MermanLancer_Guard2", new Vector2(X0 + 102f, FloorY + 2.6f));
            }
            foreach (float u in new[] { 13f, 54f })
                Spawn(zone, Prefabs + "/Interactables/OxygenPoint.prefab", "OxygenPoint_Z4", new Vector2(X0 + u, FloorY + 0.8f));
        }

        private static void PlacePoints(Transform zone, Transform khu3, Zone3Info z3)
        {
            Sprite bubble = Import(Zone1Dir + "/bubble", 64f, Center);
            Checkpoint entry = MakeCheckpoint(zone, "Checkpoint_Z4_Entry", "b1_z4_entry", new Vector2(X0 + 7.5f, FloorY + 2f));
            MakeCheckpoint(zone, "Checkpoint_Z4_Guards", "b1_z4_guards", new Vector2(X0 + 76f, FloorY + 2f));

            // Cổng lâu đài (Khu 3) -> tiền sảnh; mép trái hành lang -> trở ra trước cổng lâu đài.
            Point door = z3.points.door;
            var plaza = khu3.Find("Checkpoint_Z3_Plaza");
            Checkpoint plazaCheckpoint = plaza != null ? plaza.GetComponent<Checkpoint>() : null;
            var passage = Gate(khu3, "Transition_Khu3_Khu4", new Vector2(door.x, door.y + 0.4f), new Vector2(1.4f, 3.4f),
                new Vector2(X0 + 6.5f, FloorY + 2.5f), entry, "KHU 4", "Bên trong lâu đài người cá", bubble);
            AddCastleGate(khu3, door, passage.GetComponent<Collider2D>());
            Gate(zone, "Transition_Khu4_Khu3", new Vector2(X0, FloorY + Height * 0.5f), new Vector2(0.5f, Height),
                new Vector2(door.x + 4.5f, door.y + 0.2f), plazaCheckpoint, "KHU 3", "Hào sâu dưới lâu đài", bubble);

            // rương trước cửa lính canh
            var chestObject = new GameObject("TreasureChest");
            chestObject.transform.SetParent(zone, false);
            chestObject.transform.position = new Vector2(X0 + 80f, FloorY + 0.1f);
            var trigger = chestObject.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 1.4f;
            trigger.offset = new Vector2(0f, 0.7f);
            var lid = Sprite(chestObject.transform, "Visual", null, chestObject.transform.position, 6);
            var burst = Vents(chestObject.transform, "Burst", bubble, new[] { (Vector2)chestObject.transform.position + Vector2.up * 0.8f }, 14, 2.4f);
            LevelChestBuilder.Add(chestObject, "b4_z4_chest", LootBuilder.ChestBranchTable, lid, "temple", burst);

            Hint(zone, new Vector2(X0 + 19f, FloorY + 4f), new Vector2(3f, 8f), "Hàm đá khép lại theo nhịp: chờ lúc hàm mở rồi bơi qua");
            Hint(zone, new Vector2(X0 + 38f, FloorY + 4f), new Vector2(3f, 8f), "Lỗ thông hơi dưới sàn: hơi nóng sắp phun lên tận trần");
            Hint(zone, new Vector2(X0 + 60f, FloorY + 4f), new Vector2(3f, 8f), "Xích đèn chùm đang rung: tránh khỏi vòng đỏ dưới sàn");
            Hint(zone, new Vector2(X0 + 86f, FloorY + 4f), new Vector2(3f, 8f), "Người cá lính canh phía trước, chúng đuổi rất nhanh");
            Hint(zone, new Vector2(X0 + 112f, FloorY + 4f), new Vector2(3f, 8f), "Cửa đại sảnh boss: nhấn E để mở cửa gặp Vua người cá");
        }

        // Nhấn E gần cổng: song sắt kéo lên, cổng mở rồi mới bơi vào được (lối sang Khu 4 bật sau khi mở).
        private static void AddCastleGate(Transform khu3, Point door, Collider2D passage)
        {
            Transform bars = khu3.Find("Castle/GateBars");
            if (bars == null) { Debug.LogWarning("[Zone4Builder] Không thấy Castle/GateBars: chạy lại 'Dựng Khu 3' sau khi xuất gate_bars.png."); passage.enabled = true; return; }
            var go = new GameObject("CastleGate");
            go.transform.SetParent(khu3, false);
            go.transform.position = new Vector2(door.x, door.y + 1.2f);
            var area = go.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(7f, 4.5f);
            var gate = go.AddComponent<CastleGate>();
            var so = new SerializedObject(gate);
            so.FindProperty("bars").objectReferenceValue = bars;
            so.FindProperty("passage").objectReferenceValue = passage;
            Sprite barsSprite = bars.GetComponent<SpriteRenderer>().sprite;
            so.FindProperty("lift").floatValue = barsSprite.bounds.size.y + 0.15f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Camera(Zone3Info z3)
        {
            var follow = Object.FindAnyObjectByType<CameraFollow2D>();
            var serialized = new SerializedObject(follow);
            SerializedProperty rooms = serialized.FindProperty("rooms");
            // 0 = Khu 1, 1 = Khu 2, các khung của Khu 3 theo sau, Khu 4 là khung cuối (cao đúng hành lang).
            int index = 2 + z3.rooms.Length;
            rooms.arraySize = index + 1;
            rooms.GetArrayElementAtIndex(index).rectValue = new Rect(X0, FloorY - 0.1f, Length, Height + 0.2f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- tiện ích
        private static Checkpoint MakeCheckpoint(Transform parent, string name, string id, Vector2 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var area = go.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(1.5f, 4f);
            var checkpoint = go.AddComponent<Checkpoint>();
            var saved = new SerializedObject(checkpoint);
            saved.FindProperty("id").stringValue = id;
            saved.ApplyModifiedPropertiesWithoutUndo();
            return checkpoint;
        }

        private static GameObject Gate(Transform parent, string name, Vector2 at, Vector2 size, Vector2 arrival, Checkpoint checkpoint,
            string title, string subtitle, Sprite bubble)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var area = go.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = size;
            var transition = go.AddComponent<ZoneTransition>();
            var data = new SerializedObject(transition);
            data.FindProperty("arrival").vector2Value = arrival;
            data.FindProperty("title").stringValue = title;
            data.FindProperty("subtitle").stringValue = subtitle;
            data.ApplyModifiedPropertiesWithoutUndo();
            Set(transition, "checkpoint", checkpoint);
            Set(transition, "font", AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Fonts/VietnameseUI SDF.asset"));
            Set(transition, "bubble", bubble);
            return go;
        }

        private static void Flicker(SpriteRenderer renderer, float alpha, float amount, float speed, bool pulse, float phase)
        {
            var flicker = renderer.gameObject.AddComponent<GlowFlicker>();
            var so = new SerializedObject(flicker);
            so.FindProperty("baseAlpha").floatValue = alpha;
            so.FindProperty("amount").floatValue = amount;
            so.FindProperty("speed").floatValue = speed;
            so.FindProperty("pulse").boolValue = pulse;
            so.FindProperty("phase").floatValue = phase;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Hint(Transform zone, Vector2 at, Vector2 size, string message)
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

        // Ảnh của Khu 1 đã import sẵn theo thông số riêng thì giữ nguyên; FullRect cho sprite vẽ lát (Tiled).
        private static Sprite Import(string pathNoExt, float ppu, Vector2 pivot, int maxSize = 2048, bool fullRect = true)
        {
            string path = pathNoExt + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            bool shared = path.StartsWith(Zone1Dir) && importer.textureType == TextureImporterType.Sprite;
            if (!shared && (importer.textureType != TextureImporterType.Sprite || Mathf.Abs(importer.spritePixelsPerUnit - ppu) > 0.01f
                || (settings.spritePivot - pivot).sqrMagnitude > 0.0001f || importer.mipmapEnabled || importer.maxTextureSize != maxSize))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = maxSize;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                settings.spriteMeshType = fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
