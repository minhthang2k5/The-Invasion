using System.IO;
using Invasion.Data;
using Invasion.UI;
using Invasion.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.EditorTools
{
    /// <summary>
    /// UI-TRAVEL-01: tàu ngầm + bãi đáp cạnh Trạm A. Ảnh do Docs/ArtPreview/gen_submarine.py xuất từ SVG.
    /// Dựng prefab Submarine, SubmarineDock, màn TravelScreen, SubmarineConfig, tab Tàu ngầm trong hành trang,
    /// gắn SubmarineTravel lên Player rồi đặt bãi đáp vào Base1 (thay bản cũ nếu có).
    /// </summary>
    public static class SubmarineBuilder
    {
        private const string ArtDir = "Assets/_Project/Art/Environment/Submarine";
        private const string UiArt = "Assets/_Project/Art/UI/Inventory";
        private const string ConfigPath = "Assets/_Project/Data/SubmarineConfig.asset";
        private const string ScreenPath = "Assets/_Project/Prefabs/UI/TravelScreen.prefab";
        private const string InventoryPath = "Assets/_Project/Prefabs/UI/InventoryScreen.prefab";
        private const string PlayerPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string ShipPath = "Assets/_Project/Prefabs/Environment/Submarine.prefab";
        private const string DockPath = "Assets/_Project/Prefabs/Interactables/SubmarineDock.prefab";
        private const string ScenePath = "Assets/_Project/Scenes/Base1.unity";
        private const string FontPath = "Assets/_Project/Fonts/VietnameseUI SDF.asset";
        private const string SoundPath = "Assets/_Project/Audio/SFX/submarine_engine.wav";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string RootName = "SubmarineDock_A";

        private const float PixelsPerUnit = 177.8f; // tàu dài khoảng 8,5 unit
        // Gốc prefab = góc trái trên của ảnh bãi đáp. Mặt sàn ở y = 190 px, đáy tàu nằm trên giá đỡ ở y = 80 px.
        private static readonly Vector2 DockPosition = new Vector2(15.28f, 14.62f);
        private static readonly Vector2 SubmarineOffset = Pixels(80f, 80f - 652f);
        private static readonly Vector2 DoorCenter = Pixels(880f, -90f);
        private static readonly Vector2 ShipDoor = Pixels(800f, 482f);

        private static readonly Color Muted = new Color(0.62f, 0.7f, 0.8f);
        private static readonly Color Accent = new Color(0.55f, 0.86f, 0.95f);

        private static Vector2 Pixels(float x, float y) => new Vector2(x, -y) / PixelsPerUnit;

        [MenuItem("Invasion/Màn chơi/Dựng tàu ngầm + bãi đáp vào Base1")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static void Build()
        {
            AssetDatabase.Refresh();
            SubmarineConfig config = BuildConfig();
            TravelScreen screen = BuildScreen();
            Submarine ship = BuildShip();
            GameObject dock = BuildDock(screen, ship);
            AddToPlayer(config, ship);
            PatchInventory();
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == RootName) Object.DestroyImmediate(root);
            var placed = (GameObject)PrefabUtility.InstantiatePrefab(dock, scene);
            placed.name = RootName;
            placed.transform.position = DockPosition;
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[SubmarineBuilder] Xong. Mở Base1, bấm Play, bơi sang phải trạm rồi nhấn E ở cửa tàu.");
        }

        // Danh sách nơi đến chỉ điền khi còn trống, để số nhóm đã chỉnh được giữ.
        private static SubmarineConfig BuildConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<SubmarineConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SubmarineConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            if (config.destinations.Length == 0)
                config.destinations = new[]
                {
                    To("KHU 1", "Trạm A", "b1_khu1", "b1_station_a", true),
                    To("KHU 2", "Khoang sinh vật biến dị", "b1_khu2", "b1_z2_entry"),
                    To("KHU 3", "Hào sâu dưới lâu đài", "b1_khu3", "b1_z3_entry"),
                    To("VÙNG BIỂN MỚI", "Tín hiệu lạ ngoài khơi", "", ""),
                };
            if (config.engineSound == null) config.engineSound = AssetDatabase.LoadAssetAtPath<AudioClip>(SoundPath);
            EditorUtility.SetDirty(config);
            return config;
        }

        private static SubmarineConfig.Destination To(string title, string subtitle, string zone, string checkpoint, bool open = false) =>
            new SubmarineConfig.Destination { title = title, subtitle = subtitle, zoneId = zone, checkpointId = checkpoint, openFromStart = open };

        private static Submarine BuildShip()
        {
            var root = new GameObject("Submarine");
            // Sau đá (0) và cây (-5), trước xác tàu nền (-55).
            SpriteRenderer glow = Picture(root.transform, "EngineGlow", "submarine_glow", -8);
            Picture(root.transform, "Hull", "submarine", -7);
            var sfx = root.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;
            var ship = root.AddComponent<Submarine>();
            Wire(ship, ("engineGlow", glow), ("sfx", sfx));
            var so = new SerializedObject(ship);
            so.FindProperty("doorOffset").vector2Value = ShipDoor;
            so.ApplyModifiedPropertiesWithoutUndo();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ShipPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Submarine>();
        }

        private static GameObject BuildDock(TravelScreen screen, Submarine ship)
        {
            var root = new GameObject("SubmarineDock");
            Picture(root.transform, "Dock", "dock", -9); // chân cột chìm sau đá (0)
            var parked = (Submarine)PrefabUtility.InstantiatePrefab(ship, root.transform);
            parked.transform.localPosition = SubmarineOffset;

            var trigger = root.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.offset = DoorCenter;
            trigger.size = new Vector2(4.5f, 3.6f);
            Wire(root.AddComponent<SubmarineDock>(), ("screenPrefab", screen), ("submarine", parked));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, DockPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void AddToPlayer(SubmarineConfig config, Submarine ship)
        {
            GameObject player = PrefabUtility.LoadPrefabContents(PlayerPath);
            if (!player.TryGetComponent(out SubmarineTravel travel)) travel = player.AddComponent<SubmarineTravel>();
            Wire(travel, ("config", config), ("submarinePrefab", ship), ("font", AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath)));
            PrefabUtility.SaveAsPrefabAsset(player, PlayerPath);
            PrefabUtility.UnloadPrefabContents(player);
        }

        private static SpriteRenderer Picture(Transform parent, string name, string art, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Import(art);
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
            renderer.sortingOrder = order;
            return renderer;
        }

        private static Sprite Import(string name)
        {
            string path = $"{ArtDir}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.TopLeft;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ---------------------------------------------------------------- màn chọn khu

        private static TravelScreen BuildScreen()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            Sprite Ui(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{UiArt}/{name}.png");

            var go = new GameObject("TravelScreen");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50; // cùng lớp hành trang, dưới thông báo (60) để thấy lý do khu bị khóa
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            var screen = go.AddComponent<TravelScreen>();

            RectTransform root = InventoryBuilder.Stretch(new GameObject("Root", typeof(RectTransform)), go.transform);
            root.gameObject.AddComponent<Image>().color = new Color(0.01f, 0.04f, 0.08f, 0.78f);
            var panel = new GameObject("Panel", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(root, false);
            panel.sizeDelta = new Vector2(980f, 830f);
            InventoryBuilder.Sliced(panel.gameObject.AddComponent<Image>(), Ui("inv_panel"));

            InventoryBuilder.Label(panel, "Title", font, "TÀU NGẦM", new Vector2(48f, 32f), new Vector2(560f, 56f), 42f, Color.white);
            InventoryBuilder.Label(panel, "Subtitle", font, "Chọn nơi muốn đến", new Vector2(50f, 88f), new Vector2(560f, 32f), 24f, Muted);
            RectTransform art = InventoryBuilder.Place(new GameObject("Picture", typeof(RectTransform)), panel, new Vector2(640f, 20f), new Vector2(300f, 124f));
            var picture = art.gameObject.AddComponent<Image>();
            picture.sprite = Import("submarine");
            picture.preserveAspect = true;
            picture.raycastTarget = false;

            TravelList list = BuildList(panel, font, new Vector2(48f, 160f), 884f, "Khởi hành");
            Button close = InventoryBuilder.TabButton(panel, "Close", font, "Đóng", new Vector2(385f, 716f), Ui("inv_slot"));
            InventoryBuilder.Label(panel, "Hint", font, "Tàu chỉ tới được khu bạn đã từng bơi tới   ·   Esc: đóng", new Vector2(48f, 784f),
                new Vector2(884f, 28f), 20f, Muted, TextAlignmentOptions.Center);

            Wire(screen, ("root", root.gameObject), ("list", list), ("closeButton", close));
            go.AddComponent<UITextScaler>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, ScreenPath);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<TravelScreen>();
        }

        // Danh sách nơi đến, mỗi dòng sinh từ mẫu lúc chạy.
        private static TravelList BuildList(Transform parent, TMP_FontAsset font, Vector2 topLeft, float width, string readyText)
        {
            Sprite Ui(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{UiArt}/{name}.png");
            RectTransform list = InventoryBuilder.Place(new GameObject("List", typeof(RectTransform)), parent, topLeft, new Vector2(width, 536f));
            var column = list.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 16f;
            column.childControlWidth = true;
            column.childControlHeight = false;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            RectTransform row = InventoryBuilder.Place(new GameObject("RowTemplate", typeof(RectTransform)), list, Vector2.zero, new Vector2(width, 118f));
            var back = row.gameObject.AddComponent<Image>();
            InventoryBuilder.Sliced(back, Ui("inv_slot"));
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState { highlightedSprite = Ui("inv_slot_selected"), selectedSprite = Ui("inv_slot_selected") };
            var group = row.gameObject.AddComponent<CanvasGroup>();
            var title = InventoryBuilder.Label(row, "Title", font, "KHU 2", new Vector2(32f, 18f), new Vector2(520f, 44f), 34f, Color.white);
            var subtitle = InventoryBuilder.Label(row, "Subtitle", font, "", new Vector2(32f, 64f), new Vector2(width - 324f, 34f), 24f, Accent);
            var status = InventoryBuilder.Label(row, "Status", font, "", new Vector2(width - 294f, 36f), new Vector2(262f, 44f), 26f, Color.white, TextAlignmentOptions.Right);
            var view = row.gameObject.AddComponent<TravelRowView>();
            Wire(view, ("button", button), ("group", group), ("title", title), ("subtitle", subtitle), ("status", status));

            var travelList = list.gameObject.AddComponent<TravelList>();
            Wire(travelList, ("rowTemplate", view));
            var so = new SerializedObject(travelList);
            so.FindProperty("readyText").stringValue = readyText;
            so.ApplyModifiedPropertiesWithoutUndo();
            return travelList;
        }

        // ---------------------------------------------------------------- tab trong hành trang

        private static void PatchInventory()
        {
            GameObject go = PrefabUtility.LoadPrefabContents(InventoryPath);
            AddInventoryTab(go.GetComponent<InventoryScreen>());
            PrefabUtility.SaveAsPrefabAsset(go, InventoryPath);
            PrefabUtility.UnloadPrefabContents(go);
        }

        /// <summary>Thêm (hoặc dựng lại) tab Tàu ngầm, dàn lại hàng tab cho đủ 5 nút. InventoryBuilder cũng gọi khi dựng màn hành trang.</summary>
        internal static void AddInventoryTab(InventoryScreen screen)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            Transform panel = screen.transform.Find("Root/Panel");
            foreach (string old in new[] { "TabSubmarine", "SubmarinePage" })
                if (panel.Find(old) != null) Object.DestroyImmediate(panel.Find(old).gameObject);

            Button tab = InventoryBuilder.TabButton(panel, "TabSubmarine", font, "Tàu ngầm", Vector2.zero,
                AssetDatabase.LoadAssetAtPath<Sprite>($"{UiArt}/inv_slot.png"));
            tab.transform.SetSiblingIndex(panel.Find("TabObjectives").GetSiblingIndex() + 1);
            string[] order = { "TabItems", "TabCharacter", "TabSkills", "TabObjectives", "TabSubmarine" };
            for (int i = 0; i < order.Length; i++)
                ((RectTransform)panel.Find(order[i])).anchoredPosition = new Vector2(374f + 215f * i, -34f);

            RectTransform page = InventoryBuilder.Stretch(new GameObject("SubmarinePage", typeof(RectTransform)), panel);
            page.SetSiblingIndex(panel.Find("CharacterPage").GetSiblingIndex() + 1);
            TravelList list = BuildList(page, font, new Vector2(48f, 250f), 860f, "Gọi tàu");
            InventoryBuilder.Label(page, "Heading", font, "GỌI TÀU TỚI RƯỚC", new Vector2(48f, 136f), new Vector2(860f, 46f), 34f, Color.white);
            TMP_Text status = InventoryBuilder.Label(page, "Status", font, "", new Vector2(48f, 188f), new Vector2(860f, 36f), 24f, Muted);

            RectTransform box = InventoryBuilder.Place(new GameObject("Info", typeof(RectTransform)), page, new Vector2(940f, 136f), new Vector2(492f, 650f));
            var back = box.gameObject.AddComponent<Image>();
            InventoryBuilder.Sliced(back, AssetDatabase.LoadAssetAtPath<Sprite>($"{UiArt}/inv_panel.png"));
            back.color = new Color(0.75f, 0.85f, 1f, 0.6f);
            back.raycastTarget = false;
            var picture = InventoryBuilder.Place(new GameObject("Picture", typeof(RectTransform)), box, new Vector2(26f, 40f), new Vector2(440f, 248f))
                .gameObject.AddComponent<Image>();
            picture.sprite = Import("submarine");
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            TMP_Text note = InventoryBuilder.Label(box, "Note", font,
                "Tàu tới ngay chỗ bạn đang bơi, đón bạn lên rồi chạy thẳng tới khu đã chọn.\n\n" +
                "•  Phải bơi tới một khu ít nhất một lần thì tàu mới biết đường.\n" +
                "•  Tàu không vào được bên trong lâu đài và trong trạm.",
                new Vector2(36f, 316f), new Vector2(420f, 310f), 24f, new Color(0.86f, 0.9f, 0.95f), TextAlignmentOptions.TopLeft);
            note.fontStyle = FontStyles.Normal;
            note.textWrappingMode = TextWrappingModes.Normal;

            Wire(page.gameObject.AddComponent<SubmarinePanel>(), ("screen", screen), ("list", list), ("status", status));
            page.gameObject.SetActive(false);
            Wire(screen, ("submarineTab", tab), ("submarinePage", page.gameObject));
        }

        private static void Wire(Object target, params (string field, Object value)[] fields)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in fields) so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
