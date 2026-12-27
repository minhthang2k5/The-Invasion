using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Invasion.Data;
using Invasion.Player;
using Invasion.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Invasion.EditorTools
{
    /// <summary>
    /// UI-MAP-01: bản đồ khu (phím M). Bước 1 xuất tường của Base1 ra json, Docs/ArtPreview/gen_maps.py vẽ ảnh,
    /// bước 2 dựng MapConfig, Prefabs/UI/MapScreen và gắn PlayerMapExplorer lên Player. Không sửa scene nào.
    /// </summary>
    public static class MapBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Base1.unity";
        private const string ArtDir = "Assets/_Project/Art/UI/Map";
        private const string DataDir = "Docs/ArtPreview/map";
        private const string ConfigPath = "Assets/_Project/Data/MapConfig.asset";
        private const string PrefabPath = "Assets/_Project/Prefabs/UI/MapScreen.prefab";
        private const string PlayerPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string FontPath = "Assets/_Project/Fonts/VietnameseUI SDF.asset";

        [Serializable] private class WallPath { public Vector2[] points; }
        [Serializable] private class Solid { public List<WallPath> paths = new List<WallPath>(); }
        [Serializable] private class WallFile { public List<Solid> solids = new List<Solid>(); }
        [Serializable] private class ZoneInfo { public string id, title, subtitle; public float x, y, width, height, heightScale; public string[] sections; }
        [Serializable] private class ZoneFile { public ZoneInfo[] zones; }

        [MenuItem("Invasion/Màn chơi/Bản đồ 1. Xuất tường")]
        public static void ExportFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ExportWalls();
        }

        public static void ExportWalls()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var file = new WallFile();
            foreach (var c in Object.FindObjectsByType<Collider2D>())
            {
                if (c.name != "Walls" || c.isTrigger) continue;
                var solid = new Solid();
                void Add(IEnumerable<Vector2> points) => solid.paths.Add(new WallPath
                    { points = points.Select(p => (Vector2)c.transform.TransformPoint(p + c.offset)).ToArray() });
                if (c is PolygonCollider2D polygon)
                    for (int i = 0; i < polygon.pathCount; i++) Add(polygon.GetPath(i));
                else if (c is BoxCollider2D box)
                {
                    Vector2 h = box.size * 0.5f;
                    Add(new[] { -h, new Vector2(h.x, -h.y), h, new Vector2(-h.x, h.y) });
                }
                file.solids.Add(solid);
            }
            Directory.CreateDirectory(DataDir);
            File.WriteAllText($"{DataDir}/walls.json", JsonUtility.ToJson(file));
            Debug.Log($"[MapBuilder] Đã xuất {file.solids.Count} khối tường. Chạy tiếp: python Docs/ArtPreview/gen_maps.py");
        }

        [MenuItem("Invasion/Màn chơi/Bản đồ 2. Dựng màn bản đồ")]
        public static void Build()
        {
            Import();
            MapConfig config = BuildConfig();
            MapScreen screen = BuildScreen();
            AddToPlayer(config, screen);
            AssetDatabase.SaveAssets();
            Debug.Log("[MapBuilder] Xong. Mở Base1, bấm Play rồi nhấn M.");
        }

        private static void Import()
        {
            AssetDatabase.Refresh();
            foreach (string file in Directory.GetFiles(ArtDir, "*.png"))
            {
                string path = file.Replace('\\', '/');
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (Path.GetFileName(path).StartsWith("sections_")) // đọc số trong code: giữ nguyên từng điểm ảnh
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.sRGBTexture = false;
                    importer.isReadable = true;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Point;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                    continue;
                }
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.spriteBorder = path.EndsWith("/frame.png") ? new Vector4(10f, 10f, 10f, 10f) : Vector4.zero;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
            }
        }

        // Danh sách khu luôn lấy theo zones.json; sửa mảng thì sửa SECTIONS trong gen_maps.py.
        private static MapConfig BuildConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<MapConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<MapConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            config.zones = JsonUtility.FromJson<ZoneFile>(File.ReadAllText($"{DataDir}/zones.json")).zones.Select(z => new MapConfig.Zone
            {
                id = z.id,
                title = z.title,
                subtitle = z.subtitle,
                area = new Rect(z.x, z.y, z.width, z.height),
                heightScale = z.heightScale,
                picture = Art("map_" + z.id),
                sections = z.sections,
                sectionMap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtDir}/sections_{z.id}.png"),
            }).ToArray();
            EditorUtility.SetDirty(config);
            return config;
        }

        private static MapScreen BuildScreen()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var go = new GameObject("MapScreen");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 65; // trên cả thông báo và lời nhắc phím E (60)
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // màn hẹp ngang vẫn thấy trọn bản đồ
            go.AddComponent<GraphicRaycaster>();
            var screen = go.AddComponent<MapScreen>();

            RectTransform root = Fill(New(go.transform, "Root"));
            var back = root.gameObject.AddComponent<Image>();
            back.color = new Color(0.02f, 0.043f, 0.078f);
            var title = Text(root, "Title", font, 56f, new Color(0.88f, 0.97f, 1f), new Vector2(0f, 482f), new Vector2(1600f, 72f));
            title.fontStyle = FontStyles.Bold;
            var subtitle = Text(root, "Subtitle", font, 28f, new Color(0.59f, 0.86f, 0.94f), new Vector2(0f, 432f), new Vector2(1600f, 40f));

            RectTransform frame = New(root, "Map");
            frame.anchoredPosition = new Vector2(0f, -10f);
            frame.sizeDelta = new Vector2(1720f, 611f);
            var picture = Fill(New(frame, "Picture")).gameObject.AddComponent<Image>();
            picture.raycastTarget = false;
            var fog = Fill(New(frame, "Fog")).gameObject.AddComponent<RawImage>();
            fog.raycastTarget = false;
            RectTransform icons = Fill(New(frame, "Icons"));
            Image template = Icon(icons, "IconTemplate", "icon_station", 40f);
            RectTransform player = New(frame, "Player");
            player.sizeDelta = new Vector2(44f, 44f);
            Icon(player, "Ring", "icon_player_ring", 44f);
            Image arrow = Icon(player, "Arrow", "icon_player_arrow", 34f);
            RectTransform borderRect = Fill(New(frame, "Border"));
            borderRect.offsetMin = new Vector2(-6f, -6f);
            borderRect.offsetMax = new Vector2(6f, 6f);
            var border = borderRect.gameObject.AddComponent<Image>();
            border.sprite = Art("frame");
            border.type = Image.Type.Sliced;
            border.raycastTarget = false;

            RectTransform legend = New(root, "Legend");
            legend.anchoredPosition = new Vector2(0f, -462f);
            legend.sizeDelta = new Vector2(1600f, 44f);
            var row = legend.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = 12f;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            Entry(legend, font, "icon_station", "Trạm", true);
            Entry(legend, font, "icon_oxygen", "Điểm hồi oxy", true);
            Entry(legend, font, "icon_player_arrow", "Vị trí nhân vật", false);
            Text(root, "Hint", font, 20f, new Color(0.62f, 0.7f, 0.8f), new Vector2(0f, -512f), new Vector2(1600f, 30f)).text = "M / Esc: đóng";

            var so = new SerializedObject(screen);
            void Set(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
            Set("root", root.gameObject);
            Set("title", title);
            Set("subtitle", subtitle);
            Set("frame", frame);
            Set("picture", picture);
            Set("fog", fog);
            Set("icons", icons);
            Set("iconTemplate", template);
            Set("stationIcon", Art("icon_station"));
            Set("oxygenIcon", Art("icon_oxygen"));
            Set("player", player);
            Set("playerArrow", arrow.rectTransform);
            so.ApplyModifiedPropertiesWithoutUndo();
            go.AddComponent<UITextScaler>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<MapScreen>();
        }

        private static void AddToPlayer(MapConfig config, MapScreen screen)
        {
            GameObject player = PrefabUtility.LoadPrefabContents(PlayerPath);
            if (!player.TryGetComponent(out PlayerMapExplorer explorer)) explorer = player.AddComponent<PlayerMapExplorer>();
            var so = new SerializedObject(explorer);
            so.FindProperty("config").objectReferenceValue = config;
            so.FindProperty("screenPrefab").objectReferenceValue = screen;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(player, PlayerPath);
            PrefabUtility.UnloadPrefabContents(player);
        }

        // ---------------------------------------------------------------- phần tử

        private static Sprite Art(string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/{name}.png");
            if (sprite == null) Debug.LogWarning($"[MapBuilder] Thiếu {ArtDir}/{name}.png – chạy Docs/ArtPreview/gen_maps.py");
            return sprite;
        }

        private static RectTransform New(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static RectTransform Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Image Icon(Transform parent, string name, string art, float size)
        {
            RectTransform rect = New(parent, name);
            rect.sizeDelta = new Vector2(size, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Art(art);
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Text(Transform parent, string name, TMP_FontAsset font, float size, Color color, Vector2 position, Vector2 box)
        {
            RectTransform rect = New(parent, name);
            rect.anchoredPosition = position;
            rect.sizeDelta = box;
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        private static void Entry(Transform legend, TMP_FontAsset font, string art, string label, bool gapAfter)
        {
            var size = Icon(legend, "Icon", art, 38f).gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = size.preferredHeight = 38f;
            Text(legend, "Label", font, 24f, new Color(0.8f, 0.88f, 0.92f), Vector2.zero, new Vector2(200f, 40f)).text = label;
            if (gapAfter) New(legend, "Gap").gameObject.AddComponent<LayoutElement>().preferredWidth = 24f;
        }
    }
}
