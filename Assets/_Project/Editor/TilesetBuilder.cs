using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Invasion.CameraSystem;
using Invasion.Core;
using Invasion.UI;
using Invasion.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace Invasion.EditorTools
{
    /// <summary>
    /// ART-ENV-B1: import tileset sinh bởi Docs/ArtPreview/gen_tiles.py, tạo Rule Tile (blob 47 ô) cho đá/trạm/xác tàu,
    /// Tile cho gai/ống/trang trí, Tile Palette "Palette_Base1", prefab nền parallax và scene thử _Sandbox_B.
    /// Chạy lại an toàn: asset có sẵn được cập nhật tại chỗ (giữ GUID nên tile đã vẽ trong scene không mất).
    /// </summary>
    public static class TilesetBuilder
    {
        private const string ArtDir = "Assets/_Project/Art/Environment";
        private const string TilesDir = ArtDir + "/Tiles";
        private const string DecorDir = ArtDir + "/Decor";
        private const string BgDir = ArtDir + "/Backgrounds";
        private const string DataDir = "Assets/_Project/Data/Tiles";
        private const string PalettePath = TilesDir + "/Palette_Base1.prefab";
        private const string BackgroundPrefabPath = "Assets/_Project/Prefabs/Environment/Background_Base1.prefab";
        private const string SandboxPath = "Assets/_Project/Scenes/_Sandbox_B.unity";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        private const int TilePixels = 128;  // 1 tile = 128 px = 1 unit
        private const int BackgroundPixelsPerUnit = 64;
        private const int DecorSinkPixels = 8;  // trang trí lún vào mép đất/trần vài px để không hở chân

        // Bit hàng xóm trong tên file (trùng gen_tiles.py). N = phía trên.
        private const int N = 1, NE = 2, E = 4, SE = 8, S = 16, SW = 32, W = 64, NW = 128;

        // Giá trị RuleTile.TilingRuleOutput.Neighbor.This / NotThis.
        private const int NeighborThis = 1, NeighborNotThis = 2;

        private static readonly string[] Materials = { "Rock", "Station", "Wreck" };

        public class Result
        {
            public readonly Dictionary<string, RuleTile> rules = new Dictionary<string, RuleTile>();
            public readonly Dictionary<string, Tile> tiles = new Dictionary<string, Tile>();
        }

        [MenuItem("Invasion/B/1. Dựng tileset (Rule Tile, palette, nền)")]
        public static void BuildFromMenu()
        {
            Build();
            Debug.Log("[TilesetBuilder] Xong. Mở Window → 2D → Tile Palette, chọn Palette_Base1 để vẽ.");
        }

        [MenuItem("Invasion/B/2. Dựng scene _Sandbox_B (thử tileset)")]
        public static void BuildSandboxFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildSandbox(Build());
            Debug.Log("[TilesetBuilder] Đã dựng " + SandboxPath + ". Bấm Play để bơi thử.");
        }

        public static Result Build()
        {
            Directory.CreateDirectory(DataDir);
            AssetDatabase.Refresh();
            var result = new Result();

            foreach (var mat in Materials)
                result.rules[mat] = BuildRuleTile(mat);

            foreach (var path in Pngs(TilesDir + "/Hazard"))
                result.tiles[Path.GetFileNameWithoutExtension(path)] =
                    MakeTile(ImportTile(path), $"{DataDir}/Hazard/{Path.GetFileNameWithoutExtension(path)}.asset", Tile.ColliderType.Grid);

            foreach (var path in Pngs(TilesDir + "/Pipe"))
                result.tiles[Path.GetFileNameWithoutExtension(path)] =
                    MakeTile(ImportTile(path), $"{DataDir}/Pipe/{Path.GetFileNameWithoutExtension(path)}.asset", Tile.ColliderType.Sprite);

            foreach (var path in Pngs(DecorDir))
                result.tiles[Path.GetFileNameWithoutExtension(path)] =
                    MakeTile(ImportDecor(path), $"{DataDir}/Decor/{Path.GetFileNameWithoutExtension(path)}.asset", Tile.ColliderType.None);

            BuildPalette(result);
            BuildBackgroundPrefab();
            AssetDatabase.SaveAssets();
            return result;
        }

        // ---------------------------------------------------------------- import

        private static IEnumerable<string> Pngs(string dir) =>
            Directory.Exists(dir) ? Directory.GetFiles(dir, "*.png").Select(p => p.Replace('\\', '/')).OrderBy(p => p) : Enumerable.Empty<string>();

        private static Sprite Import(string path, float ppu, Vector2 pivot)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                Debug.LogError("[TilesetBuilder] Không tìm thấy ảnh " + path + " – chạy Docs/ArtPreview/gen_tiles.py trước.");
                return null;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;   // tránh viền màu của mép đối diện lọt vào khi lọc
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect; // cần cho Tilemap và Draw Mode Tiled
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite ImportTile(string path) => Import(path, TilePixels, new Vector2(0.5f, 0.5f));

        /// <summary>
        /// Trang trí: Tilemap đặt pivot của sprite vào tâm ô, nên pivot nằm cách đáy ảnh nửa ô (+ vài px lún xuống)
        /// để san hô/rong mọc từ mặt đất của ô bên dưới. Ảnh tên "hang_*" (thạch nhũ, rêu rủ) thì ngược lại: treo từ trần.
        /// </summary>
        private static Sprite ImportDecor(string path)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            float height = tex != null ? tex.height : TilePixels;
            float fromEdge = (0.5f * TilePixels + DecorSinkPixels) / height;
            bool hanging = Path.GetFileNameWithoutExtension(path).StartsWith("hang_");
            return Import(path, TilePixels, new Vector2(0.5f, hanging ? 1f - fromEdge : fromEdge));
        }

        private static T SaveAsset<T>(T fresh, string path) where T : Object
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(fresh, path);
                return fresh;
            }
            EditorUtility.CopySerialized(fresh, existing); // giữ GUID
            Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static Tile MakeTile(Sprite sprite, string path, Tile.ColliderType collider)
        {
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = Path.GetFileNameWithoutExtension(path);
            tile.sprite = sprite;
            tile.colliderType = collider;
            return SaveAsset(tile, path);
        }

        // ---------------------------------------------------------------- Rule Tile (blob 47 ô)

        private static RuleTile BuildRuleTile(string mat)
        {
            string prefix = mat.ToLowerInvariant();
            var baseSprites = new Dictionary<int, Sprite>();
            var variants = new List<Sprite>();
            var nameRx = new Regex($"^{prefix}_(\\d{{3}})(_v\\d+)?$");

            foreach (var path in Pngs($"{TilesDir}/{mat}"))
            {
                var m = nameRx.Match(Path.GetFileNameWithoutExtension(path));
                if (!m.Success) continue;
                var sprite = ImportTile(path);
                if (m.Groups[2].Success) variants.Add(sprite);
                else baseSprites[int.Parse(m.Groups[1].Value)] = sprite;
            }
            if (baseSprites.Count != 47)
                Debug.LogWarning($"[TilesetBuilder] {mat}: có {baseSprites.Count}/47 ô – chạy lại gen_tiles.py.");

            var tile = ScriptableObject.CreateInstance<RuleTile>();
            tile.name = mat + "_Rule";
            baseSprites.TryGetValue(0, out tile.m_DefaultSprite);
            tile.m_DefaultColliderType = Tile.ColliderType.Grid;
            tile.m_TilingRules = new List<RuleTile.TilingRule>();

            int id = 0;
            foreach (var pair in baseSprites.OrderByDescending(p => p.Key))
            {
                var rule = new RuleTile.TilingRule
                {
                    m_Id = id++,
                    m_ColliderType = Tile.ColliderType.Grid,
                    m_Neighbors = new List<int>(),
                    m_NeighborPositions = new List<Vector3Int>(),
                };
                AddNeighbors(rule, pair.Key);

                if (pair.Key == 255 && variants.Count > 0)
                {
                    // Random dùng nhiễu Perlin, giá trị hay rơi vào giữa → để biến thể ở hai đầu cho hiếm.
                    var list = new List<Sprite>();
                    list.Add(variants[0]);
                    for (int i = 0; i < 4; i++) list.Add(pair.Value);
                    for (int i = 1; i < variants.Count - 1; i++) { list.Add(variants[i]); for (int k = 0; k < 4; k++) list.Add(pair.Value); }
                    if (variants.Count > 1) list.Add(variants[variants.Count - 1]);
                    rule.m_Sprites = list.ToArray();
                    rule.m_Output = RuleTile.TilingRuleOutput.OutputSprite.Random;
                    rule.m_PerlinScale = 0.9f;
                }
                else
                {
                    rule.m_Sprites = new[] { pair.Value };
                    rule.m_Output = RuleTile.TilingRuleOutput.OutputSprite.Single;
                }
                tile.m_TilingRules.Add(rule);
            }
            return SaveAsset(tile, $"{DataDir}/{mat}_Rule.asset");
        }

        /// <summary>Cạnh: luôn xét (có/không). Góc chéo: chỉ xét khi cả hai cạnh kề đều có ô.</summary>
        private static void AddNeighbors(RuleTile.TilingRule rule, int mask)
        {
            void Add(int bit, int x, int y)
            {
                rule.m_NeighborPositions.Add(new Vector3Int(x, y, 0));
                rule.m_Neighbors.Add((mask & bit) != 0 ? NeighborThis : NeighborNotThis);
            }
            bool Has(int bit) => (mask & bit) != 0;

            Add(N, 0, 1);
            Add(E, 1, 0);
            Add(S, 0, -1);
            Add(W, -1, 0);
            if (Has(N) && Has(E)) Add(NE, 1, 1);
            if (Has(S) && Has(E)) Add(SE, 1, -1);
            if (Has(S) && Has(W)) Add(SW, -1, -1);
            if (Has(N) && Has(W)) Add(NW, -1, 1);
        }

        // ---------------------------------------------------------------- Tile Palette

        private static void BuildPalette(Result r)
        {
            var root = new GameObject("Palette_Base1");
            root.AddComponent<Grid>();
            var layer = new GameObject("Layer1");
            layer.transform.SetParent(root.transform, false);
            var map = layer.AddComponent<Tilemap>();
            layer.AddComponent<TilemapRenderer>();

            // Hàng 1: Rule Tile vật liệu · hàng 2: gai · hàng 3: ống · hàng 5: trang trí (cách 2 ô vì hình to).
            int x = 0;
            foreach (var mat in Materials) map.SetTile(new Vector3Int(x++ * 2, 0, 0), r.rules[mat]);
            Row(map, r, -2, 1, "spikes_up", "spikes_down", "spikes_left", "spikes_right");
            Row(map, r, -3, 1, "pipe_h", "pipe_v", "pipe_elbow_ne", "pipe_elbow_nw", "pipe_elbow_se", "pipe_elbow_ws",
                "pipe_broken_e", "pipe_broken_w", "pipe_broken_n", "pipe_broken_s");
            Row(map, r, -6, 2, "coral_branch", "coral_fan", "seaweed_a", "seaweed_b", "rock_small", "crystal_green");
            Row(map, r, -10, 2, "shells", "starfish", "anemone", "kelp_tall", "hang_stalactite", "hang_moss");

            Directory.CreateDirectory(Path.GetDirectoryName(PalettePath));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PalettePath);
            Object.DestroyImmediate(root);

            if (!AssetDatabase.LoadAllAssetsAtPath(PalettePath).OfType<GridPalette>().Any())
            {
                var palette = ScriptableObject.CreateInstance<GridPalette>();
                palette.name = "Palette Settings";
                palette.cellSizing = GridPalette.CellSizing.Automatic;
                AssetDatabase.AddObjectToAsset(palette, prefab);
            }
            // Phải ghi xuống đĩa, nếu không sub-asset GridPalette chỉ nằm trong bộ nhớ
            // và cửa sổ Tile Palette không nhận prefab này là palette.
            EditorUtility.SetDirty(prefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(PalettePath, ImportAssetOptions.ForceUpdate);
        }

        private static void Row(Tilemap map, Result r, int y, int step, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
                if (r.tiles.TryGetValue(names[i], out var t)) map.SetTile(new Vector3Int(i * step, y, 0), t);
        }

        // ---------------------------------------------------------------- nền parallax

        private static GameObject BuildBackgroundPrefab()
        {
            var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
            var root = new GameObject("Background_Base1");
            // (ảnh, thứ tự vẽ, hệ số parallax X/Y): lớp xa gần như dính camera, lớp gần trôi nhiều nhất.
            Layer(root, "Far", "bg_far", -100, new Vector2(0.95f, 1f), unlit);
            Layer(root, "Mid", "bg_mid", -90, new Vector2(0.75f, 0.85f), unlit);
            Layer(root, "Near", "bg_near", -80, new Vector2(0.5f, 0.7f), unlit);

            Directory.CreateDirectory(Path.GetDirectoryName(BackgroundPrefabPath));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, BackgroundPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void Layer(GameObject root, string name, string image, int order, Vector2 factor, Material material)
        {
            var sprite = Import($"{BgDir}/{image}.png", BackgroundPixelsPerUnit, new Vector2(0.5f, 0.5f));
            if (sprite == null) return;
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (material != null) sr.sharedMaterial = material; // nền không chịu ánh sáng 2D
            sr.sortingOrder = order;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(sprite.bounds.size.x * 3f, sprite.bounds.size.y);
            var layer = go.AddComponent<ParallaxLayer>();
            var so = new SerializedObject(layer);
            so.FindProperty("factor").vector2Value = factor;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- scene thử

        // Mỗi ký tự = 1 ô, hàng đầu là trên cùng. R đá · S trạm · W xác tàu · ^ gai hướng lên · v gai hướng xuống.
        private static readonly string[] SandboxLayout =
        {
            "RRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRR",
            "RRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRR",
            "RR...............RRRRRRR...RRRRR.vvv.RRRRRRR.....RRRR.WWWWWWRRRR",
            "R.................RRRRR.....RRR.......RRRRR.......RR....WWWW..RR",
            "R..................RRR.......R.........RRR..............WW.....R",
            "R...................R...................R......................R",
            "R..............................RR..............................R",
            "R.............................RRRR.............................R",
            "R..................RRR.........RR...........R.........W........R",
            "R.................RRRRR.................R..RRR.......WWW.......R",
            "R..............RRRRRRRR..^^^^..RRR....RRRRRRRR..^^.WWWWWWW....RR",
            "SSSSSSSSSSSSSRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRWWWWWWWWWWRRRR",
            "SSSSSSSSSSSSSRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRR",
            "RRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRR",
        };

        private static Vector3Int Cell(int col, int row) => new Vector3Int(col, -row, 0);

        private static void BuildSandbox(Result r)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var grid = new GameObject("Grid").AddComponent<Grid>();
            var backWall = MakeTilemap(grid, "BackWall", -20);       // vách đá tối phía sau, không va chạm
            backWall.color = BackWallTint;
            var background = MakeTilemap(grid, "Background", -10);
            var decor = MakeTilemap(grid, "Decor", -5);              // trang trí sau đất: chân lún vào mép đất
            var ground = MakeTilemap(grid, "Ground", 0);
            var hazard = MakeTilemap(grid, "Hazard", 1);
            var decorFront = MakeTilemap(grid, "DecorFront", 15);    // vài cây rong tối màu trước Player tạo chiều sâu
            decorFront.color = FrontDecorTint;
            MakeTilemap(grid, "Foreground", 20);
            AddSolidCollider(ground);
            AddSolidCollider(hazard);
            hazard.gameObject.AddComponent<Spikes>();

            var byChar = new Dictionary<char, TileBase> { { 'R', r.rules["Rock"] }, { 'S', r.rules["Station"] }, { 'W', r.rules["Wreck"] } };
            for (int row = 0; row < SandboxLayout.Length; row++)
            for (int col = 0; col < SandboxLayout[row].Length; col++)
            {
                char ch = SandboxLayout[row][col];
                if (byChar.TryGetValue(ch, out var t)) ground.SetTile(Cell(col, row), t);
                else if (ch == '^') hazard.SetTile(Cell(col, row), r.tiles["spikes_up"]);
                else if (ch == 'v') hazard.SetTile(Cell(col, row), r.tiles["spikes_down"]);
            }

            // Ống dẫn đổ nát làm nền (Khu 1).
            for (int col = 3; col < 9; col++) background.SetTile(Cell(col, 4), r.tiles["pipe_h"]);
            background.SetTile(Cell(9, 4), r.tiles["pipe_broken_e"]);
            background.SetTile(Cell(2, 4), r.tiles["pipe_elbow_se"]);
            for (int row = 5; row < 11; row++) background.SetTile(Cell(2, row), r.tiles["pipe_v"]);

            PaintBackWall(backWall, r.rules["Rock"]);
            var lights = new GameObject("Lights").transform;
            ScatterDecor(r, decor, decorFront, lights);

            // Trạm A: mặt đất trạm ở y = -10, gốc prefab cao hơn mặt đất 4 unit.
            var station = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Interactables/Station.prefab");
            if (station != null)
            {
                var st = (GameObject)PrefabUtility.InstantiatePrefab(station);
                st.name = "Station_A";
                st.transform.position = new Vector3(6.5f, -6f, 0f);
                var cp = new SerializedObject(st.GetComponent<Checkpoint>());
                cp.FindProperty("id").stringValue = "sandbox_b_station_a";
                cp.FindProperty("isStartCheckpoint").boolValue = true;
                cp.ApplyModifiedPropertiesWithoutUndo();
            }

            Transform playerTransform = null;
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            if (playerPrefab != null)
            {
                var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                player.transform.position = new Vector3(9f, -8.5f, 0f);
                playerTransform = player.transform;
            }

            var camPos = new Vector3(9f, -6f, -10f);
            AddCamera(camPos, playerTransform);
            var bg = AssetDatabase.LoadAssetAtPath<GameObject>(BackgroundPrefabPath);
            // Nền đặt giữa map (không phải ở camera) để trong Scene view phủ đều hai đầu; lúc chạy ParallaxLayer tự dời theo camera.
            int mapWidth = SandboxLayout[0].Length, mapHeight = SandboxLayout.Length;
            var mapCenter = new Vector3(mapWidth * 0.5f, 1f - mapHeight * 0.5f, 0f);
            if (bg != null) ((GameObject)PrefabUtility.InstantiatePrefab(bg)).transform.position = mapCenter;

            var gm = new GameObject("GameManager");
            gm.AddComponent<GameManager>();
            gm.AddComponent<DebugMenu>();
            gm.AddComponent<DebugHUD>();
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/StatusHUD.prefab");
            if (hud != null) PrefabUtility.InstantiatePrefab(hud);

            BakeColliders(ground);
            BakeColliders(hazard);
            InventoryBuilder.PopulateSandbox(); // rương + vật phẩm thử của B2 (bỏ qua nếu chưa chạy menu B/3)
            EditorSceneManager.SaveScene(scene, SandboxPath);
        }

        private static Tilemap MakeTilemap(Grid grid, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(grid.transform, false);
            var map = go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>().sortingOrder = order;
            return map;
        }

        /// <summary>Giống Ground của Base1: TilemapCollider2D gộp vào CompositeCollider2D (mép liền, không kẹt góc ô).</summary>
        private static void AddSolidCollider(Tilemap map)
        {
            var go = map.gameObject;
            var tc = go.AddComponent<TilemapCollider2D>();
            tc.compositeOperation = Collider2D.CompositeOperation.Merge;
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            var composite = go.AddComponent<CompositeCollider2D>();
            // Polygons = khối đặc: vật thể nhanh (dash) không lọt qua mép mỏng như kiểu Outlines.
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        }

        /// <summary>
        /// Tính va chạm ngay sau khi vẽ tile, trước khi lưu scene. Nếu không, composite được lưu với đường viền rỗng
        /// và phải chờ lúc chạy mới dựng lại.
        /// </summary>
        private static void BakeColliders(Tilemap map)
        {
            var tc = map.GetComponent<TilemapCollider2D>();
            if (tc != null) tc.ProcessTilemapChanges();
            var composite = map.GetComponent<CompositeCollider2D>();
            if (composite != null) composite.GenerateGeometry();
        }

        private static readonly Color BackWallTint = new Color(0.13f, 0.19f, 0.28f, 0.6f);
        private static readonly Color FrontDecorTint = new Color(0.22f, 0.32f, 0.38f, 0.9f);
        private const int StationAreaLastCol = 13;  // không rải trang trí/vách nền đè lên Trạm A

        private static bool InLayout(int col, int row) =>
            row >= 0 && row < SandboxLayout.Length && col >= 0 && col < SandboxLayout[row].Length;

        private static char At(int col, int row) => InLayout(col, row) ? SandboxLayout[row][col] : 'R';
        private static bool IsSolid(int col, int row) => "RSW".IndexOf(At(col, row)) >= 0;
        private static bool IsOpen(int col, int row) => At(col, row) == '.';

        /// <summary>Vách đá tối phía sau: phủ dưới toàn bộ đất và lan ra lòng hang thành mảng không đều (nhiễu Perlin).</summary>
        private static void PaintBackWall(Tilemap map, TileBase rock)
        {
            for (int row = 0; row < SandboxLayout.Length; row++)
            for (int col = 0; col < SandboxLayout[row].Length; col++)
            {
                bool fill = IsSolid(col, row);
                if (!fill && col > StationAreaLastCol)
                {
                    float noise = Mathf.PerlinNoise(col * 0.21f + 7.3f, row * 0.21f + 2.1f);
                    bool nearWall = false;
                    for (int dy = -1; dy <= 1 && !nearWall; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if (IsSolid(col + dx, row + dy)) { nearWall = true; break; }
                    fill = noise > 0.72f || (nearWall && noise > 0.52f);
                }
                if (fill) map.SetTile(Cell(col, row), rock);
            }
        }

        /// <summary>
        /// Rải trang trí lên mọi mặt sàn và trần đá/xác tàu (cố định seed để dựng lại vẫn ra cùng kết quả).
        /// San hô/tinh thể đặt ở ô trống ngay trên đất; thạch nhũ/rêu treo ở ô trống ngay dưới trần.
        /// </summary>
        private static void ScatterDecor(Result r, Tilemap decor, Tilemap front, Transform lights)
        {
            var rng = new System.Random(20261214);
            string[] rockFloor = { "seaweed_a", "seaweed_b", "coral_branch", "rock_small", "crystal_green", "starfish", "shells", "anemone", "kelp_tall", "seaweed_a" };
            string[] wreckFloor = { "coral_fan", "anemone", "shells", "coral_branch", "starfish", "seaweed_b" };
            string[] rockCeiling = { "hang_stalactite", "hang_stalactite", "hang_moss" };
            string[] wreckCeiling = { "hang_moss" };

            for (int row = 0; row < SandboxLayout.Length; row++)
            {
                int lastFloorCol = -10;  // cách ít nhất 1 ô giữa hai vật trang trí trên cùng một hàng
                for (int col = StationAreaLastCol + 1; col < SandboxLayout[row].Length; col++)
                {
                    if (!IsOpen(col, row)) continue;

                    char below = At(col, row + 1), above = At(col, row - 1);
                    bool onFloor = below == 'R' || below == 'W';
                    if (onFloor && col - lastFloorCol > 1 && rng.NextDouble() < 0.6)
                    {
                        var pool = below == 'W' ? wreckFloor : rockFloor;
                        string name = pool[rng.Next(pool.Length)];
                        if (name == "kelp_tall" && !(IsOpen(col, row - 1) && IsOpen(col, row - 2))) name = "seaweed_b";
                        if (Put(decor, r, name, col, row))
                        {
                            lastFloorCol = col;
                            if (name == "crystal_green") AddPointLight(lights, decor, col, row, new Color(0.35f, 1f, 0.55f), 2.6f);
                            if (name == "anemone") AddPointLight(lights, decor, col, row, new Color(1f, 0.45f, 0.8f), 1.8f);
                        }
                    }
                    else if (onFloor && rng.NextDouble() < 0.12)
                    {
                        bool roomy = IsOpen(col, row - 1) && IsOpen(col, row - 2);
                        Put(front, r, roomy && rng.NextDouble() < 0.5 ? "kelp_tall" : "seaweed_a", col, row);
                    }

                    // Ô 1 tầng (vừa có sàn vừa có trần) để trống cho dễ bơi qua.
                    if ((above == 'R' || above == 'W') && !onFloor && rng.NextDouble() < 0.45)
                    {
                        var pool = above == 'W' ? wreckCeiling : rockCeiling;
                        Put(decor, r, pool[rng.Next(pool.Length)], col, row);
                    }
                }
            }
        }

        private static bool Put(Tilemap map, Result r, string name, int col, int row)
        {
            if (!r.tiles.TryGetValue(name, out var t)) return false;
            map.SetTile(Cell(col, row), t);
            return true;
        }

        private static void AddPointLight(Transform parent, Tilemap map, int col, int row, Color color, float radius)
        {
            var go = new GameObject("Light_" + col + "_" + row);
            go.transform.SetParent(parent, false);
            go.transform.position = map.GetCellCenterWorld(Cell(col, row));
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = 0.9f;
            light.pointLightInnerRadius = 0.2f;
            light.pointLightOuterRadius = radius;
        }

        private static void AddCamera(Vector3 pos, Transform follow)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = pos;
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.08f, 0.15f);
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<AudioListener>();
            if (follow != null)
            {
                var so = new SerializedObject(camGo.AddComponent<CameraFollow2D>());
                so.FindProperty("target").objectReferenceValue = follow;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
        }
    }
}
