using System.IO;
using Invasion.CameraSystem;
using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using Invasion.UI;
using Invasion.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Invasion.EditorTools
{
    /// <summary>
    /// Dựng nhanh nội dung khởi đầu: config asset, sprite placeholder, prefab Player/trạm/điểm oxy,
    /// scene _Sandbox_A (greybox LVL-B1-01 để test MEC-01/03/06), scene MainMenu và Base1 rỗng.
    /// Menu: Invasion/...  · Chạy lại an toàn: asset có sẵn sẽ được giữ, scene được dựng lại.
    /// </summary>
    public static class SandboxBuilder
    {
        private const string Root = "Assets/_Project";
        private const string DataDir = Root + "/Data";
        private const string ArtDir = Root + "/Art/Placeholder";
        private const string PrefabDir = Root + "/Prefabs";
        private const string SceneDir = Root + "/Scenes";

        private static Sprite square, circle;
        private static PlayerConfig playerConfig;
        private static OxygenConfig oxygenConfig;

        [MenuItem("Invasion/Dựng lại tất cả (config, prefab, scene)")]
        public static void BuildAll()
        {
            PrepareAssets();
            BuildMainMenuScene();
            BuildBase1Scene();
            BuildSandboxScene();
            SetBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("[SandboxBuilder] Xong. Mở Assets/_Project/Scenes/_Sandbox_A.unity và bấm Play.");
        }

        [MenuItem("Invasion/Dựng lại scene _Sandbox_A")]
        public static void BuildSandboxOnly()
        {
            PrepareAssets();
            BuildSandboxScene();
        }

        // Gọi từ dòng lệnh: Unity -batchmode -quit -projectPath . -executeMethod Invasion.EditorTools.SandboxBuilder.BuildAllFromCommandLine
        public static void BuildAllFromCommandLine() => BuildAll();

        // ---------------------------------------------------------------- assets

        private static void PrepareAssets()
        {
            Directory.CreateDirectory(DataDir);
            Directory.CreateDirectory(ArtDir);
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(SceneDir);

            square = MakeSprite("Square", 32, (x, y, s) => true);
            circle = MakeSprite("Circle", 64, (x, y, s) =>
            {
                float r = s / 2f, dx = x + 0.5f - r, dy = y + 0.5f - r;
                return dx * dx + dy * dy <= r * r;
            });

            playerConfig = LoadOrCreate<PlayerConfig>(DataDir + "/PlayerConfig.asset");
            oxygenConfig = LoadOrCreate<OxygenConfig>(DataDir + "/OxygenConfig.asset");
        }

        private static Sprite MakeSprite(string name, int size, System.Func<int, int, int, bool> inside)
        {
            string path = $"{ArtDir}/{name}.png";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, inside(x, y, size) ? Color.white : Color.clear);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || !Mathf.Approximately(importer.spritePixelsPerUnit, size))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = size; // 1 sprite = 1 unit
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void Set(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(property);
            if (prop == null) { Debug.LogError($"Không tìm thấy field '{property}' trên {target.GetType().Name}"); return; }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string property, string value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string property, bool value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string property, float value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- building blocks

        private static GameObject Box(string name, Transform parent, Vector2 center, Vector2 size, Color color, bool solid, int order = 0)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = color;
            sr.sortingOrder = order;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = !solid;
            return go;
        }

        private static void AddStatusHud()
        {
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/UI/StatusHUD.prefab");
            if (hud != null) PrefabUtility.InstantiatePrefab(hud);
        }

        private static void AddCameraAndLight(Vector3 cameraPos, Transform follow = null)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(cameraPos.x, cameraPos.y, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.08f, 0.15f);
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<AudioListener>();
            if (follow != null)
            {
                var f = camGo.AddComponent<CameraFollow2D>();
                Set(f, "target", follow);
            }

            var lightGo = new GameObject("Global Light 2D");
            var light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
        }

        private static GameObject AddGameManager(bool withHud)
        {
            var gm = new GameObject("GameManager");
            gm.AddComponent<GameManager>();
            gm.AddComponent<DebugMenu>();
            if (withHud) gm.AddComponent<DebugHUD>();
            return gm;
        }

        private static GameObject PlayerPrefab()
        {
            string path = PrefabDir + "/Player.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var go = new GameObject("Player") { tag = "Player" };
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            var col = go.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(1.7f, 0.9f);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(1.1f, 0.6f, 1f);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = new Color(1f, 0.75f, 0.2f);
            sr.sortingOrder = 10;

            go.AddComponent<PlayerInputReader>();
            var health = go.AddComponent<PlayerHealth>();
            var oxygen = go.AddComponent<PlayerOxygen>();
            var movement = go.AddComponent<PlayerMovement>();
            go.AddComponent<PlayerInteractor>();
            Set(health, "config", playerConfig);
            Set(oxygen, "config", oxygenConfig);
            Set(movement, "config", playerConfig);
            Set(movement, "spriteRenderer", sr);

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject OxygenPointPrefab()
        {
            string path = PrefabDir + "/Interactables/OxygenPoint.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var go = new GameObject("OxygenPoint");
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 1.5f;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = Vector3.one * 0.9f;
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            sr.sortingOrder = 5;

            var light = visual.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(0.3f, 0.85f, 1f);
            light.intensity = 1.5f;
            light.pointLightOuterRadius = 3f;

            var point = go.AddComponent<OxygenPoint>();
            Set(point, "config", oxygenConfig);
            Set(point, "visual", sr);
            Set(point, "readyEffect", light);

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject StationPrefab()
        {
            string path = PrefabDir + "/Interactables/Station.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var go = new GameObject("Station");
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(6f, 7f);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(6f, 7f, 1f);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = new Color(0.3f, 0.8f, 1f, 0.18f);
            sr.sortingOrder = -5;

            go.AddComponent<SafeZone>();
            go.AddComponent<Checkpoint>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject Spawn(GameObject prefab, string name, Vector2 pos, Transform parent = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go;
        }

        // ---------------------------------------------------------------- scenes

        private static void BuildSandboxScene()
        {
            var playerPrefab = PlayerPrefab();
            var oxyPrefab = OxygenPointPrefab();
            var stationPrefab = StationPrefab();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var player = Spawn(playerPrefab, "Player", new Vector2(0f, 0f));
            AddCameraAndLight(player.transform.position, player.transform);
            AddGameManager(withHud: true);
            AddStatusHud();

            // Greybox LVL-B1-01 "Ống dẫn đổ nát": Trạm A → khe dash (có dòng chảy ngược) → điểm oxy → gai → điểm oxy → lối ra.
            var level = new GameObject("Level_B1_01_Greybox").transform;
            Color rock = new Color(0.16f, 0.24f, 0.3f);
            Color danger = new Color(0.9f, 0.2f, 0.2f);

            Box("Floor", level, new Vector2(28f, -4.5f), new Vector2(66f, 1f), rock, true);
            Box("Ceiling", level, new Vector2(28f, 4.5f), new Vector2(66f, 1f), rock, true);
            Box("WallLeft", level, new Vector2(-4.5f, 0f), new Vector2(1f, 10f), rock, true);
            Box("WallRight", level, new Vector2(60.5f, 0f), new Vector2(1f, 10f), rock, true);

            // Khe hẹp + dòng chảy ngược: bơi thường rất chậm, dash để vượt (GDD 5.2).
            Box("Gap_Upper", level, new Vector2(12f, 2.4f), new Vector2(1.5f, 3.2f), rock, true);
            Box("Gap_Lower", level, new Vector2(12f, -2.4f), new Vector2(1.5f, 3.2f), rock, true);
            var current = Box("Current_PushLeft", level, new Vector2(12f, 0f), new Vector2(5f, 1.6f), new Color(0.4f, 0.7f, 1f, 0.25f), false, -1);
            var cz = current.AddComponent<CurrentZone>();
            Set(cz, "strength", 70f);

            // Gai
            Box("Spikes_Floor", level, new Vector2(22f, -3.6f), new Vector2(3f, 0.8f), danger, true).AddComponent<Spikes>();
            Box("Spikes_Ceiling", level, new Vector2(28f, 3.6f), new Vector2(3f, 0.8f), danger, true).AddComponent<Spikes>();
            Box("Pillar", level, new Vector2(33f, -1.5f), new Vector2(2f, 5f), rock, true);

            // Trạm & điểm oxy
            var stationA = Spawn(stationPrefab, "Station_A", new Vector2(0f, 0f), level);
            Set(stationA.GetComponent<Checkpoint>(), "id", "b1_station_a");
            Set(stationA.GetComponent<Checkpoint>(), "isStartCheckpoint", true);

            Spawn(oxyPrefab, "OxygenPoint_1", new Vector2(17f, 0f), level);
            Spawn(oxyPrefab, "OxygenPoint_2", new Vector2(40f, -2f), level);

            var exit = Spawn(stationPrefab, "Station_Exit", new Vector2(56f, 0f), level);
            Set(exit.GetComponent<Checkpoint>(), "id", "b1_zone1_exit");

            EditorSceneManager.SaveScene(scene, SceneDir + "/_Sandbox_A.unity");
        }

        private static void BuildBase1Scene()
        {
            string path = SceneDir + "/Base1.unity";
            if (File.Exists(path)) return; // không ghi đè scene người B đang dựng

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddCameraAndLight(Vector3.zero);
            AddGameManager(withHud: true);

            // Grid + Tilemap sẵn collider cho người B vẽ map bằng Tile Palette.
            var grid = new GameObject("Grid").AddComponent<Grid>();
            foreach (var layer in new[] { "Background", "Ground", "Foreground" })
            {
                var tmGo = new GameObject(layer);
                tmGo.transform.SetParent(grid.transform, false);
                tmGo.AddComponent<Tilemap>();
                var r = tmGo.AddComponent<TilemapRenderer>();
                r.sortingOrder = layer == "Background" ? -10 : layer == "Ground" ? 0 : 20;
                if (layer == "Ground")
                {
                    var tc = tmGo.AddComponent<TilemapCollider2D>();
                    tc.compositeOperation = Collider2D.CompositeOperation.Merge;
                    var body = tmGo.AddComponent<Rigidbody2D>();
                    body.bodyType = RigidbodyType2D.Static;
                    tmGo.AddComponent<CompositeCollider2D>();
                }
            }

            foreach (var zone in new[] { "Zone1_OngDan", "Zone2_KhoangSinhVat", "Zone3_XacTau", "Zone4_TramNghienCuu_Boss" })
                new GameObject(zone);

            EditorSceneManager.SaveScene(scene, path);
        }

        private static void BuildMainMenuScene()
        {
            string path = SceneDir + "/MainMenu.unity";
            if (File.Exists(path)) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddCameraAndLight(Vector3.zero);
            EditorSceneManager.SaveScene(scene, path);
        }

        private static void SetBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(SceneDir + "/MainMenu.unity", true),
                new EditorBuildSettingsScene(SceneDir + "/Base1.unity", true),
                new EditorBuildSettingsScene(SceneDir + "/_Sandbox_A.unity", true),
            };
        }
    }
}
