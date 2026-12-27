using System;
using System.Collections.Generic;
using System.IO;
using Invasion.CameraSystem;
using Invasion.Enemies;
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
    /// LVL-B1-03: dựng Khu 3 (hang uốn lượn, bậc đá ven vách, đại lộ tượng và lâu đài người cá) nối sau Khu 2 trong Base1,
    /// từ dữ liệu do Docs/ArtPreview/zone3/export.py xuất. Chạy lại an toàn: chỉ thay object "Khu3".
    /// Cổng vào lâu đài là lối sang Khu 4 (chưa dựng), tạm là lời nhắn.
    /// </summary>
    public static class Zone3Builder
    {
        private const string Dir = "Assets/_Project/Art/Levels/Zone3";
        private const string Zone1Dir = "Assets/_Project/Art/Levels/Zone1";
        private const string Zone2Dir = "Assets/_Project/Art/Levels/Zone2";
        private const string ScenePath = "Assets/_Project/Scenes/Base1.unity";
        private const string Prefabs = "Assets/_Project/Prefabs";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        [Serializable] private class Point { public float x, y; }
        [Serializable] private class Chunk { public string sprite; public float x, y, ppu; public int order; }
        [Serializable] private class Wall { public Vector2[] points; }
        [Serializable] private class Decor { public string kind, sprite; public float x, y, ppu, px, py; public int order; public bool flip; }
        [Serializable] private class Glow { public string sprite, halo; public float x, y, radius, r, g, b; }
        [Serializable] private class Bounds2 { public float x0, y0, x1, y1; }
        [Serializable] private class GateBars { public float dx, dy, w, h; }
        [Serializable] private class Placed { public string sprite; public float x, y, ppu, px, py, h; public int order; public bool flip; public GateBars bars; }
        [Serializable] private class Lamp { public float x, y; }
        [Serializable] private class Room { public float x, y, w, h; }
        [Serializable] private class Anemone { public int variant; public float x, y, scale, phase; public bool flip; }
        [Serializable] private class AnemoneMeta { public float ppu; public int frames, variants; public float[] pivot; }
        [Serializable] private class CastleGlow { public float x, y, r, k, ph; public string kind; }
        [Serializable]
        private class Points
        {
            public Point arrival, entryCheckpoint, gateBack, shelfCheckpoint, plazaCheckpoint, chest;
            public Point hintCave, hintShelf, hintPlaza, hintDoor, door;
        }
        [Serializable]
        private class Layout
        {
            public float ox, oy, width, height;
            public Chunk[] chunks; public Wall[] walls; public Bounds2 world;
            public Placed deep, castle;
            public CastleGlow[] castleGlows;
            public Placed[] statues, paves;
            public Lamp[] lamps;
            public Room[] rooms;
            public Anemone[] anemones;
            public Decor[] decor; public Vector2[] vents, fish, jelly, clams, rays, mermen;
            public Glow[] glows; public Points points;
        }
        [Serializable] private class AnglerMeta { public float ppu; public Vector2[] lure; }
        // Chỉ lấy các giá trị cần của Khu 2.
        [Serializable] private class Zone2Info { public float ox, oy, width, height; public Zone2Points points; }
        [Serializable] private class Zone2Points { public Point exit; }

        private static Material unlit;
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        [MenuItem("Invasion/Màn chơi/Dựng Khu 3 vào Base1")]
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var layout = JsonUtility.FromJson<Layout>(File.ReadAllText(Dir + "/zone3.json"));
            var z2 = JsonUtility.FromJson<Zone2Info>(File.ReadAllText(Zone2Dir + "/zone2.json"));
            unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);

            var khu2 = GameObject.Find("Khu2");
            if (khu2 == null)
            {
                Debug.LogError("[Zone3Builder] Chưa có Khu2 trong Base1. Chạy 'Dựng Khu 2 vào Base1' trước.");
                return;
            }
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "Khu3") Object.DestroyImmediate(root);
            // Hai thứ này đặt bên Khu2 nên phải xóa riêng, không thì mỗi lần dựng lại chồng thêm một bản.
            foreach (string stale in new[] { "Checkpoint_Z2_Exit", "Transition_Khu2_Khu3" })
            {
                Transform old;
                while ((old = khu2.transform.Find(stale)) != null) Object.DestroyImmediate(old.gameObject);
            }
            var zone = new GameObject("Khu3").transform;

            Terrain(zone, layout);
            Scenery(zone, layout);
            Creatures(zone, layout);
            PlacePoints(zone, khu2.transform, layout, z2);
            Camera(layout);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Zone3Builder] Xong. Mở Base1 và bấm Play.");
            // Khu 4 (trong lâu đài) nối sau Khu 3.
            if (File.Exists("Assets/_Project/Art/Levels/Zone4/zone4.json")) Zone4Builder.Build();
        }

        private static void Terrain(Transform zone, Layout layout)
        {
            Sprite(zone, "Water", Import(Dir + "/water", 16f, Vector2.zero, 4096), new Vector2(layout.ox, layout.oy), -99);
            Sprite(zone, "DeepRock", Import(Dir + "/deep", layout.deep.ppu, new Vector2(0f, 1f)), new Vector2(layout.deep.x, layout.deep.y), -2);
            var rocks = Group(zone, "Rocks");
            foreach (Chunk c in layout.chunks)
                Sprite(rocks, c.sprite, Import($"{Dir}/{c.sprite}", c.ppu, new Vector2(0f, 1f)), new Vector2(c.x, c.y), c.order);

            // Bể nước là các lỗ trong khung đá.
            var walls = new GameObject("Walls");
            walls.transform.SetParent(zone, false);
            var collider = walls.AddComponent<PolygonCollider2D>();
            Bounds2 b = layout.world;
            collider.pathCount = layout.walls.Length + 1;
            collider.SetPath(0, new[] { new Vector2(b.x0 - 4f, b.y0 - 4f), new Vector2(b.x1 + 4f, b.y0 - 4f),
                new Vector2(b.x1 + 4f, b.y1 + 4f), new Vector2(b.x0 - 4f, b.y1 + 4f) });
            for (int i = 0; i < layout.walls.Length; i++) collider.SetPath(i + 1, layout.walls[i].points);
        }

        private static void Scenery(Transform zone, Layout layout)
        {
            Sprite halo = Import(Dir + "/halo", 48f, Center);

            // ---- lâu đài hậu cảnh + ánh đèn cửa sổ nhấp nháy
            var castleGroup = Group(zone, "Castle");
            Placed c = layout.castle;
            var castle = Sprite(castleGroup, "CastleBody", Import(Dir + "/castle", c.ppu, new Vector2(c.px, c.py), 8192, true), new Vector2(c.x, c.y), c.order);
            castle.color = new Color(0.8f, 0.9f, 0.93f);
            // Song sắt cổng: sprite riêng, cắt trong vòm cổng bằng SpriteMask để kéo lên khuất vào tường (script CastleGate).
            if (c.bars != null && File.Exists(Dir + "/gate_bars.png"))
            {
                Vector2 at = new Vector2(c.x + c.bars.dx, c.y + c.bars.dy);
                var maskObject = new GameObject("GateMask");
                maskObject.transform.SetParent(castleGroup, false);
                maskObject.transform.position = at;
                maskObject.AddComponent<SpriteMask>().sprite = Import(Dir + "/gate_mask", c.ppu, Center, 4096);
                var gateBars = Sprite(castleGroup, "GateBars", Import(Dir + "/gate_bars", c.ppu, Center, 4096), at, c.order + 2);
                gateBars.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            }
            var lights = Group(castleGroup, "Lights");
            foreach (CastleGlow g in layout.castleGlows)
            {
                var sr = Sprite(lights, "Light", halo, new Vector2(g.x, g.y), c.order + 1);
                float scale = Mathf.Max(1.2f, g.r * 2f) / 5.33f;
                sr.transform.localScale = new Vector3(scale, scale, 1f);
                sr.color = g.kind == "pulse" ? new Color(0.8f, 1f, 0.94f, 0f) : new Color(0.35f, 0.93f, 0.82f, 0f);
                Flicker(sr, g.kind == "pulse" ? 0.55f : 0.42f, 0.35f, g.kind == "pulse" ? 0.7f : 1.1f, g.kind == "pulse", g.ph);
            }

            // ---- tượng bên đại lộ
            var statues = Group(zone, "Statues");
            foreach (Placed s in layout.statues)
            {
                Sprite art = Import($"{Dir}/{s.sprite}", 100f, new Vector2(0.5f, 0f));
                var sr = Sprite(statues, s.sprite, art, new Vector2(s.x, s.y), s.order);
                float scale = s.h * 100f / art.rect.height;
                sr.transform.localScale = new Vector3(scale * (s.flip ? -1f : 1f), scale, 1f);
            }

            // ---- nền lát trên các thềm
            var paving = Group(zone, "Paving");
            foreach (Placed p in layout.paves)
                Sprite(paving, p.sprite, Import($"{Dir}/{p.sprite}", p.ppu, new Vector2(0f, 1f)), new Vector2(p.x, p.y), p.order);

            // ---- đèn ngọc trai dọc đại lộ
            var lamps = Group(zone, "Lamps");
            Sprite lampArt = Import(Dir + "/lamp", 240f, new Vector2(0.5f, 0f));
            for (int i = 0; i < layout.lamps.Length; i++)
            {
                Lamp l = layout.lamps[i];
                Sprite(lamps, "Lamp", lampArt, new Vector2(l.x, l.y), 4);
                var glow = Sprite(lamps, "Halo", halo, new Vector2(l.x, l.y + 2.67f), 5);
                glow.transform.localScale = Vector3.one * 0.95f;
                glow.color = new Color(1f, 1f, 1f, 0f);
                Flicker(glow, 0.8f, 0.25f, 1.2f, false, i * 1.7f);
            }

            // ---- tinh thể phát sáng ở hang và bậc đá
            var crystals = Group(zone, "GlowCrystals");
            for (int i = 0; i < layout.glows.Length; i++)
            {
                Glow g = layout.glows[i];
                var at = new Vector2(g.x, g.y);
                var haloRenderer = Sprite(crystals, "Halo", Import($"{Zone2Dir}/{g.halo}", 48f, Center), at, 21);
                haloRenderer.color = new Color(1f, 1f, 1f, 0f);
                Flicker(haloRenderer, 0.85f, 0.3f, 0.8f, true, i * 0.9f);
                Sprite(crystals, "Crystal", Import($"{Zone2Dir}/{g.sprite}", 48f, Center), at, 22);
            }

            Anemones(zone, layout);

            // ---- rong, dây leo, san hô
            var still = Group(zone, "Ruins");
            var plants = Group(zone, "Plants");
            plants.gameObject.AddComponent<SwayDecor>();
            foreach (Decor d in layout.decor)
            {
                string folder = d.sprite.StartsWith("deep_") ? Zone2Dir
                    : d.sprite.StartsWith("blade_") || d.sprite.StartsWith("vine_") || d.sprite.StartsWith("coral_") ? Zone1Dir : Dir;
                var sr = Sprite(d.kind == "sway" ? plants : still, d.sprite, Import($"{folder}/{d.sprite}", d.ppu, new Vector2(d.px, d.py)), new Vector2(d.x, d.y), d.order);
                sr.flipX = d.flip;
            }

            // ---- tia sáng yếu từ trần bể xuống, bong bóng, đàn cá xa
            var rays = Group(zone, "LightRays");
            rays.gameObject.AddComponent<LightShimmer>();
            Sprite ray = Import(Zone1Dir + "/ray", 100f, new Vector2(0.5f, 1f));
            for (int i = 0; i < layout.rays.Length; i++)
            {
                var sr = Sprite(rays, "Ray", ray, layout.rays[i], -80);
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, 14f + (i % 3) * 3f);
                sr.transform.localScale = new Vector3(1.4f + (i % 2) * 0.7f, 2.6f, 1f);
                sr.color = new Color(1f, 1f, 1f, 0.7f);
            }
            Vents(zone, "BubbleVents", Import(Zone1Dir + "/bubble", 64f, Center), layout.vents, 8, 3f);

            Angler(zone, layout, halo);
        }

        // Hải quỳ phát sáng rải dọc hang và bậc đá của đường xuống: tím hồng ở đầu hang, lam ngọc dần về cuối.
        private static void Anemones(Transform zone, Layout layout)
        {
            if (layout.anemones == null || layout.anemones.Length == 0 || !File.Exists(Dir + "/anemone.json")) return;
            var meta = JsonUtility.FromJson<AnemoneMeta>(File.ReadAllText(Dir + "/anemone.json"));
            var group = Group(zone, "Anemones");
            var pivot = new Vector2(meta.pivot[0], meta.pivot[1]);
            var sets = new Sprite[meta.variants][];
            for (int v = 0; v < meta.variants; v++)
            {
                sets[v] = new Sprite[meta.frames];
                for (int i = 0; i < meta.frames; i++) sets[v][i] = Import($"{Dir}/anemone_{v}_{i:00}", meta.ppu, pivot, 512);
            }
            foreach (Anemone a in layout.anemones)
            {
                var sr = Sprite(group, "Anemone", sets[a.variant][0], new Vector2(a.x, a.y), 4);
                sr.flipX = a.flip;
                sr.transform.localScale = new Vector3(a.scale, a.scale, 1f);
                var loop = sr.gameObject.AddComponent<SpriteLoop>();
                var so = new SerializedObject(loop);
                SerializedProperty frames = so.FindProperty("frames");
                frames.arraySize = meta.frames;
                for (int i = 0; i < meta.frames; i++) frames.GetArrayElementAtIndex(i).objectReferenceValue = sets[a.variant][i];
                so.FindProperty("offset").floatValue = a.phase;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // Một bóng cá lồng đèn bơi qua bể phía sau lâu đài (thay cho đàn cá nhỏ).
        private static void Angler(Transform zone, Layout layout, Sprite halo)
        {
            var meta = JsonUtility.FromJson<AnglerMeta>(File.ReadAllText(Dir + "/angler.json"));
            var go = new GameObject("BackgroundAngler");
            go.transform.SetParent(zone, false);
            var angler = go.AddComponent<BackgroundAngler>();
            var so = new SerializedObject(angler);
            SerializedProperty frames = so.FindProperty("frames");
            frames.arraySize = meta.lure.Length;
            for (int i = 0; i < meta.lure.Length; i++)
                frames.GetArrayElementAtIndex(i).objectReferenceValue = Import($"{Dir}/angler_{i:00}", meta.ppu, Center);
            SerializedProperty lure = so.FindProperty("lure");
            lure.arraySize = meta.lure.Length;
            for (int i = 0; i < meta.lure.Length; i++) lure.GetArrayElementAtIndex(i).vector2Value = meta.lure[i];
            so.FindProperty("halo").objectReferenceValue = halo;
            so.FindProperty("material").objectReferenceValue = unlit;
            // y theo hệ "từ mép trên Khu 3 xuống": bơi ngang phía sau lâu đài (x 21..63), đi qua rồi quay lại
            so.FindProperty("from").vector2Value = new Vector2(layout.ox + 3f, layout.oy + layout.height - 82f);
            so.FindProperty("to").vector2Value = new Vector2(layout.ox + 86f, layout.oy + layout.height - 82f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Creatures(Transform zone, Layout layout)
        {
            var group = Group(zone, "Enemies");
            foreach (Vector2 at in layout.fish) Spawn(group, Prefabs + "/Enemies/FishRed.prefab", "FishRed", at);
            foreach (Vector2 at in layout.jelly) Spawn(group, Prefabs + "/Enemies/JellyPurple.prefab", "JellyPurple", at);
            // Người cá thương thủ canh hai bên cổng lâu đài (cần prefab từ MermanBuilder).
            const string mermanPrefab = Prefabs + "/Enemies/MermanLancer.prefab";
            if (layout.mermen != null && AssetDatabase.LoadAssetAtPath<GameObject>(mermanPrefab) != null)
                for (int i = 0; i < layout.mermen.Length; i++) Spawn(group, mermanPrefab, "MermanLancer_Gate" + (i + 1), layout.mermen[i]);
            foreach (Vector2 at in layout.clams) Spawn(zone, Prefabs + "/Interactables/OxygenPoint.prefab", "OxygenPoint_Z3", at + Vector2.up * 0.8f);
        }

        private static void PlacePoints(Transform zone, Transform khu2, Layout layout, Zone2Info z2)
        {
            Points p = layout.points;
            Sprite bubble = Import(Zone1Dir + "/bubble", 64f, Center);

            Checkpoint entry = MakeCheckpoint(zone, "Checkpoint_Z3_Entry", "b1_z3_entry", p.entryCheckpoint);
            MakeCheckpoint(zone, "Checkpoint_Z3_Shelf", "b1_z3_shelf", p.shelfCheckpoint);
            MakeCheckpoint(zone, "Checkpoint_Z3_Plaza", "b1_z3_plaza", p.plazaCheckpoint);

            // Điểm lưu ở lối ra Khu 2, để quay lại từ Khu 3 không bị đưa về đầu Khu 2.
            var exit = z2.points.exit;
            Checkpoint z2Exit = MakeCheckpoint(khu2, "Checkpoint_Z2_Exit", "b1_z2_exit", new Point { x = exit.x - 2f, y = exit.y });

            // ---- chuyển cảnh hai chiều bằng thác bong bóng, cổng đặt sát mép màn
            float right = z2.ox + z2.width;
            Gate(khu2, "Transition_Khu2_Khu3", new Vector2(right, exit.y), new Vector2(0.5f, 9f),
                new Vector2(p.arrival.x, p.arrival.y), entry, "KHU 3", "Hào sâu dưới lâu đài", bubble);
            // Cổng nằm đúng mép trái khung máy quay của hang: bơi chạm mép màn hình mới chuyển, giống Khu 2.
            Gate(zone, "Transition_Khu3_Khu2", new Vector2(p.gateBack.x, p.gateBack.y), new Vector2(0.5f, 8f),
                new Vector2(exit.x - 2.5f, exit.y), z2Exit, "KHU 2", "Khoang sinh vật biến dị", bubble);

            // ---- rương trên đại lộ
            var chestObject = new GameObject("TreasureChest");
            chestObject.transform.SetParent(zone, false);
            chestObject.transform.position = new Vector2(p.chest.x, p.chest.y);
            var trigger = chestObject.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 1.4f;
            trigger.offset = new Vector2(0f, 0.7f);
            var lid = Sprite(chestObject.transform, "Visual", null, chestObject.transform.position, 6);
            var burst = Vents(chestObject.transform, "Burst", Import(Zone1Dir + "/bubble", 64f, Center),
                new[] { (Vector2)chestObject.transform.position + Vector2.up * 0.8f }, 14, 2.4f);
            LevelChestBuilder.Add(chestObject, "b1_z3_chest", LootBuilder.ChestBranchTable, lid, "temple", burst);

            Hint(zone, p.hintCave, new Vector2(4f, 4f), "Hang uốn lượn xuống sâu, bám theo ánh tinh thể");
            Hint(zone, p.hintShelf, new Vector2(6f, 3f), "Bơi xuống theo các bậc đá ven vách");
            Hint(zone, p.hintPlaza, new Vector2(3f, 6f), "Đại lộ tượng dẫn tới lâu đài người cá");
            Hint(zone, p.hintDoor, new Vector2(5f, 6f), "Bước vào cổng để vào bên trong lâu đài người cá");
        }

        private static void Camera(Layout layout)
        {
            var follow = Object.FindAnyObjectByType<CameraFollow2D>();
            var serialized = new SerializedObject(follow);
            SerializedProperty rooms = serialized.FindProperty("rooms");
            // 0 = Khu 1, 1 = Khu 2 (do Zone1/Zone2Builder đặt); Khu 3 gồm khung hang rồi khung bể nước, chồng nhau.
            rooms.arraySize = 2 + layout.rooms.Length;
            for (int i = 0; i < layout.rooms.Length; i++)
            {
                Room r = layout.rooms[i];
                rooms.GetArrayElementAtIndex(2 + i).rectValue = new Rect(r.x, r.y, r.w, r.h);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- tiện ích

        private static Checkpoint MakeCheckpoint(Transform parent, string name, string id, Point at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector2(at.x, at.y);
            var area = go.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(1.5f, 4f);
            var checkpoint = go.AddComponent<Checkpoint>();
            var saved = new SerializedObject(checkpoint);
            saved.FindProperty("id").stringValue = id;
            saved.ApplyModifiedPropertiesWithoutUndo();
            return checkpoint;
        }

        private static void Gate(Transform parent, string name, Vector2 at, Vector2 size, Vector2 arrival, Checkpoint checkpoint,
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

        // Ảnh của Khu 1 đã import sẵn theo thông số riêng thì giữ nguyên, chỉ import ảnh chưa đúng.
        private static Sprite Import(string pathNoExt, float ppu, Vector2 pivot, int maxSize = 2048, bool compress = false)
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
                importer.textureCompression = compress ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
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
