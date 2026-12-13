using System.IO;
using Invasion.Data;
using Invasion.Player;
using Invasion.UI;
using Invasion.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Invasion.EditorTools
{
    /// <summary>
    /// B2 (MEC-02, UI-BASE-01): vật phẩm, túi đồ 100 ô, rương, vật phẩm nhặt được và màn hành trang (Tab).
    /// Ảnh sinh bởi Docs/ArtPreview/gen_items.py. Chạy lại an toàn: asset vật phẩm đã có thì giữ nguyên số liệu nhóm đã chỉnh.
    /// </summary>
    public static class InventoryBuilder
    {
        private const string ItemsArt = "Assets/_Project/Art/Items";
        private const string InteractArt = "Assets/_Project/Art/Interactables";
        private const string UiArt = "Assets/_Project/Art/UI/Inventory";
        private const string ItemsData = "Assets/_Project/Data/Items";
        private const string DatabasePath = ItemsData + "/ItemDatabase.asset";
        private const string InventoryConfigPath = "Assets/_Project/Data/InventoryConfig.asset";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string PickupPrefabPath = "Assets/_Project/Prefabs/Interactables/ItemPickup.prefab";
        private const string ChestPrefabPath = "Assets/_Project/Prefabs/Interactables/Chest.prefab";
        private const string ScreenPrefabPath = "Assets/_Project/Prefabs/UI/InventoryScreen.prefab";
        private const string FontPath = "Assets/_Project/Fonts/VietnameseUI SDF.asset";
        private const string SandboxPath = "Assets/_Project/Scenes/_Sandbox_B.unity";
        private const string SandboxRootName = "B2_ChestsAndItems";
        private const int PixelsPerUnit = 128;

        // id, tên, loại, chồng tối đa, mô tả. Chỉ dùng khi tạo asset lần đầu.
        private static readonly (string id, string name, ItemKind kind, int stack, string desc)[] Items =
        {
            ("metal_silver", "Kim loại bạc", ItemKind.Metal, 99,
                "Thỏi kim loại phổ biến trong các căn cứ đổ nát. Dùng để gia cố giáp ở trạm an toàn."),
            ("metal_gold", "Kim loại vàng", ItemKind.Metal, 99,
                "Hợp kim dẫn điện tốt, hiếm hơn kim loại bạc. Cần cho các nâng cấp giáp cấp cao."),
            ("metal_diamond", "Kim cương nén", ItemKind.Metal, 99,
                "Tinh thể nén cực cứng, chỉ gặp ở những khu sâu nhất. Dùng cho nâng cấp giáp mạnh nhất."),
            ("gem_blue", "Đá đột biến xanh dương", ItemKind.Gem, 99,
                "Viên đá phát sáng kết tinh quanh chất thải đột biến. Dùng để nâng cấp súng."),
            ("gem_green", "Đá đột biến xanh lá", ItemKind.Gem, 99,
                "Đá đột biến mang sắc lục, ấm khi cầm trên tay. Dùng để nâng cấp súng."),
            ("gem_red", "Đá đột biến đỏ", ItemKind.Gem, 99,
                "Đá đột biến hiếm, bên trong như có ngọn lửa nhỏ. Dùng để nâng cấp súng."),
            ("gem_yellow", "Đá đột biến vàng", ItemKind.Gem, 99,
                "Đá đột biến rất hiếm, sáng rực trong bóng tối. Dùng để nâng cấp súng."),
            ("boss_shark_tooth", "Răng cá mập đột biến", ItemKind.BossItem, 1,
                "Chiếc răng to bằng bàn tay, lấy từ con cá mập canh giữ Căn cứ 1."),
            ("journal_b1_01", "Nhật ký nghiên cứu #1", ItemKind.Journal, 1,
                "Trang nhật ký của bác sĩ: \"Mẫu vật phản ứng mạnh với ánh sáng. Nếu chúng thoát khỏi bể nuôi, căn cứ sẽ không trụ nổi một tuần.\""),
        };

        // Màu quầng sáng sau icon trong túi đồ (chỉ đặt khi asset còn màu mặc định).
        private static readonly System.Collections.Generic.Dictionary<string, Color> Accents =
            new System.Collections.Generic.Dictionary<string, Color>
            {
                { "metal_silver", new Color(0.78f, 0.85f, 0.95f) },
                { "metal_gold", new Color(1f, 0.78f, 0.25f) },
                { "metal_diamond", new Color(0.55f, 0.9f, 1f) },
                { "gem_blue", new Color(0.3f, 0.55f, 1f) },
                { "gem_green", new Color(0.3f, 0.95f, 0.5f) },
                { "gem_red", new Color(1f, 0.3f, 0.35f) },
                { "gem_yellow", new Color(1f, 0.85f, 0.25f) },
                { "boss_shark_tooth", new Color(1f, 0.4f, 0.3f) },
                { "journal_b1_01", new Color(0.35f, 1f, 0.6f) },
            };

        [MenuItem("Invasion/B/3. Dựng túi đồ + rương (đặt vào _Sandbox_B)")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
            if (!File.Exists(SandboxPath))
            {
                Debug.LogWarning("[InventoryBuilder] Chưa có _Sandbox_B – chạy Invasion/B/2 trước (menu đó cũng tự đặt rương).");
                return;
            }
            var scene = EditorSceneManager.OpenScene(SandboxPath);
            PopulateSandbox();
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[InventoryBuilder] Xong. Mở _Sandbox_B, bấm Play: E mở rương/nhặt đồ, Tab mở hành trang, F1 có nút test túi.");
        }

        public static void Build()
        {
            var db = BuildItems();
            var config = LoadOrCreate<InventoryConfig>(InventoryConfigPath);
            AddInventoryToPlayer(config, db);
            var pickup = BuildPickupPrefab(db);
            BuildChestPrefab(pickup);
            BuildScreenPrefab();
            NoticeHudBuilder.Build();
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- dữ liệu

        private static ItemDatabase BuildItems()
        {
            var db = LoadOrCreate<ItemDatabase>(DatabasePath);
            foreach (var def in Items)
            {
                string path = $"{ItemsData}/{def.id}.asset";
                var item = AssetDatabase.LoadAssetAtPath<ItemConfig>(path);
                if (item == null)
                {
                    item = ScriptableObject.CreateInstance<ItemConfig>();
                    item.id = def.id;
                    item.displayName = def.name;
                    item.kind = def.kind;
                    item.maxStack = def.stack;
                    item.description = def.desc;
                    AssetDatabase.CreateAsset(item, path);
                }
                if (item.icon == null) item.icon = ImportSprite($"{ItemsArt}/{def.id}.png", new Vector2(0.5f, 0.5f));
                if (item.accentColor == Color.white && Accents.TryGetValue(def.id, out var accent)) item.accentColor = accent;
                EditorUtility.SetDirty(item);
                if (!db.items.Contains(item)) db.items.Add(item);
            }
            EditorUtility.SetDirty(db);
            return db;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>Thêm Inventory vào Player prefab (chỉ thêm component, không đổi gì khác của A).</summary>
        private static void AddInventoryToPlayer(InventoryConfig config, ItemDatabase db)
        {
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var inventory = root.GetComponent<Inventory>();
                if (inventory == null) inventory = root.AddComponent<Inventory>();
                var so = new SerializedObject(inventory);
                if (so.FindProperty("config").objectReferenceValue == null) so.FindProperty("config").objectReferenceValue = config;
                if (so.FindProperty("database").objectReferenceValue == null) so.FindProperty("database").objectReferenceValue = db;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---------------------------------------------------------------- prefab trong màn

        private static ItemPickup BuildPickupPrefab(ItemDatabase db)
        {
            var root = new GameObject("ItemPickup");
            var trigger = root.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.75f;
            var pickup = root.AddComponent<ItemPickup>();

            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(root.transform, false);
            iconGo.transform.localScale = Vector3.one * 0.55f;
            var icon = iconGo.AddComponent<SpriteRenderer>();
            icon.sortingOrder = 6;
            var sample = db.items.Count > 0 ? db.items[0] : null;
            if (sample != null) icon.sprite = sample.icon;

            var light = new GameObject("Glow").AddComponent<Light2D>();
            light.transform.SetParent(root.transform, false);
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(0.55f, 0.95f, 1f);
            light.intensity = 0.7f;
            light.pointLightInnerRadius = 0.1f;
            light.pointLightOuterRadius = 1.3f;

            var so = new SerializedObject(pickup);
            so.FindProperty("icon").objectReferenceValue = icon;
            so.FindProperty("item").objectReferenceValue = sample;
            so.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(root, PickupPrefabPath).GetComponent<ItemPickup>();
        }

        private static void BuildChestPrefab(ItemPickup pickupPrefab)
        {
            var closed = ImportSprite($"{InteractArt}/chest_closed.png", new Vector2(0.5f, 0f));
            var open = ImportSprite($"{InteractArt}/chest_open.png", new Vector2(0.5f, 0f));

            var root = new GameObject("Chest");
            var visual = root.AddComponent<SpriteRenderer>();
            visual.sprite = closed;
            visual.sortingOrder = 5;
            var trigger = root.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(2.4f, 2f);
            trigger.offset = new Vector2(0f, 0.9f);
            var chest = root.AddComponent<Chest>();

            var light = new GameObject("OpenGlow").AddComponent<Light2D>();
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(0.55f, 0.95f, 1f);
            light.intensity = 1.1f;
            light.pointLightOuterRadius = 2.2f;
            light.enabled = false;

            var so = new SerializedObject(chest);
            so.FindProperty("pickupPrefab").objectReferenceValue = pickupPrefab;
            so.FindProperty("visual").objectReferenceValue = visual;
            so.FindProperty("closedSprite").objectReferenceValue = closed;
            so.FindProperty("openSprite").objectReferenceValue = open;
            so.FindProperty("openEffect").objectReferenceValue = light;
            so.ApplyModifiedPropertiesWithoutUndo();
            SavePrefab(root, ChestPrefabPath);
        }

        private static GameObject SavePrefab(GameObject root, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------------------------------------------------------------- màn hành trang (uGUI)
        // Tọa độ trong Panel: gốc ở góc trên trái, y hướng xuống, khung tham chiếu 1920x1080.

        private static void BuildScreenPrefab()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null) Debug.LogWarning("[InventoryBuilder] Chưa có font tiếng Việt – chạy Invasion/UI/Dựng HUD thanh máu trước.");
            var panelSprite = ImportUiSprite("inv_panel", 30);
            var slotSprite = ImportUiSprite("inv_slot", 16);
            var slotSelected = ImportUiSprite("inv_slot_selected", 16);
            var glowSprite = ImportUiSprite("inv_glow", 0);
            var badgeSprite = ImportUiSprite("inv_badge", 10);
            var accent = new Color(0.55f, 0.86f, 0.95f);
            var muted = new Color(0.55f, 0.64f, 0.74f);

            var canvasGo = new GameObject("InventoryScreen");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50; // trên StatusHUD
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var screen = canvasGo.AddComponent<InventoryScreen>();

            var root = Stretch(new GameObject("Root", typeof(RectTransform)), canvasGo.transform);
            var dim = Stretch(new GameObject("Dim", typeof(RectTransform)), root).gameObject.AddComponent<Image>();
            dim.color = new Color(0.01f, 0.04f, 0.08f, 0.78f); // chặn click xuống game

            var panel = new GameObject("Panel", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(root, false);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(1480f, 880f);
            Sliced(panel.gameObject.AddComponent<Image>(), panelSprite);

            Label(panel, "Title", font, "HÀNH TRANG", new Vector2(48f, 34f), new Vector2(600f, 56f), 40f, Color.white);
            var capacity = Label(panel, "Capacity", font, "0/100 ô", new Vector2(50f, 88f), new Vector2(400f, 30f), 22f, muted);

            var itemsTab = TabButton(panel, "TabItems", font, "Vật phẩm", new Vector2(1000f, 34f), slotSelected);
            var objectivesTab = TabButton(panel, "TabObjectives", font, "Mục tiêu", new Vector2(1226f, 34f), slotSprite);

            // Trang vật phẩm: lưới 10x10 bên trái, chi tiết bên phải.
            var itemsPage = Stretch(new GameObject("ItemsPage", typeof(RectTransform)), panel);
            var grid = Place(new GameObject("Grid", typeof(RectTransform)), itemsPage, new Vector2(48f, 130f), new Vector2(694f, 694f));
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(64f, 64f);
            layout.spacing = new Vector2(6f, 6f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 10;
            var template = BuildSlotTemplate(grid, font, slotSprite, glowSprite, badgeSprite);

            var detail = Place(new GameObject("Detail", typeof(RectTransform)), itemsPage, new Vector2(780f, 130f), new Vector2(652f, 694f));
            var detailBack = detail.gameObject.AddComponent<Image>();
            Sliced(detailBack, panelSprite);
            detailBack.color = new Color(0.75f, 0.85f, 1f, 0.6f);
            var detailGlow = Place(new GameObject("Glow", typeof(RectTransform)), detail, new Vector2(166f, -12f), new Vector2(320f, 320f))
                .gameObject.AddComponent<Image>();
            detailGlow.sprite = glowSprite;
            detailGlow.raycastTarget = false;
            var detailIcon = Place(new GameObject("Icon", typeof(RectTransform)), detail, new Vector2(226f, 48f), new Vector2(200f, 200f))
                .gameObject.AddComponent<Image>();
            detailIcon.preserveAspect = true;
            detailIcon.raycastTarget = false;
            var detailName = Label(detail, "Name", font, "", new Vector2(32f, 270f), new Vector2(588f, 48f), 34f, Color.white, TextAlignmentOptions.Center);
            var detailKind = Label(detail, "Kind", font, "", new Vector2(32f, 320f), new Vector2(588f, 32f), 22f, accent, TextAlignmentOptions.Center);
            var detailCount = Label(detail, "Count", font, "", new Vector2(32f, 356f), new Vector2(588f, 30f), 20f, muted, TextAlignmentOptions.Center);
            var detailDesc = Label(detail, "Description", font, "", new Vector2(48f, 410f), new Vector2(556f, 250f), 24f,
                new Color(0.86f, 0.9f, 0.95f), TextAlignmentOptions.TopLeft);
            detailDesc.fontStyle = FontStyles.Normal;
            detailDesc.textWrappingMode = TextWrappingModes.Normal;

            // Trang mục tiêu.
            var objectivesPage = Stretch(new GameObject("ObjectivesPage", typeof(RectTransform)), panel);
            var objectivesText = Label(objectivesPage, "Text", font, "", new Vector2(56f, 140f), new Vector2(1368f, 660f), 28f,
                Color.white, TextAlignmentOptions.TopLeft);
            objectivesText.fontStyle = FontStyles.Normal;
            objectivesText.textWrappingMode = TextWrappingModes.Normal;
            objectivesPage.gameObject.SetActive(false);

            Label(panel, "Hint", font, "Tab / Esc: đóng   ·   Chuột hoặc phím mũi tên: chọn ô", new Vector2(48f, 830f),
                new Vector2(1384f, 30f), 20f, muted, TextAlignmentOptions.Center);

            var so = new SerializedObject(screen);
            void Set(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
            Set("root", root.gameObject);
            Set("itemsTab", itemsTab);
            Set("objectivesTab", objectivesTab);
            Set("itemsPage", itemsPage.gameObject);
            Set("objectivesPage", objectivesPage.gameObject);
            Set("grid", grid);
            Set("slotTemplate", template);
            Set("slotNormal", slotSprite);
            Set("slotSelected", slotSelected);
            Set("capacityText", capacity);
            Set("detailIcon", detailIcon);
            Set("detailGlow", detailGlow);
            Set("detailName", detailName);
            Set("detailKind", detailKind);
            Set("detailCount", detailCount);
            Set("detailDescription", detailDesc);
            Set("objectivesText", objectivesText);
            so.ApplyModifiedPropertiesWithoutUndo();
            SavePrefab(canvasGo, ScreenPrefabPath);
        }

        private static InventorySlotView BuildSlotTemplate(Transform grid, TMP_FontAsset font, Sprite slotSprite, Sprite glowSprite, Sprite badgeSprite)
        {
            var go = new GameObject("SlotTemplate", typeof(RectTransform));
            go.transform.SetParent(grid, false);
            var frame = go.AddComponent<Image>();
            Sliced(frame, slotSprite); // raycastTarget bật: nhận rê/bấm chuột

            var glow = Inset(go.transform, "Glow", 2f).gameObject.AddComponent<Image>();
            glow.sprite = glowSprite;
            glow.raycastTarget = false;

            var iconImage = Inset(go.transform, "Icon", 7f).gameObject.AddComponent<Image>();
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;

            // Nhãn số lượng: nền tối ở góc dưới phải cho dễ đọc trên mọi icon.
            var badge = new GameObject("CountBadge", typeof(RectTransform)).GetComponent<RectTransform>();
            badge.SetParent(go.transform, false);
            badge.anchorMin = badge.anchorMax = badge.pivot = new Vector2(1f, 0f);
            badge.anchoredPosition = new Vector2(-3f, 3f);
            badge.sizeDelta = new Vector2(30f, 20f);
            var badgeImage = badge.gameObject.AddComponent<Image>();
            Sliced(badgeImage, badgeSprite);
            badgeImage.raycastTarget = false;
            var countRect = Inset(badge, "Count", 0f);
            var countText = countRect.gameObject.AddComponent<TextMeshProUGUI>();
            countText.font = font;
            countText.fontSize = 16f;
            countText.fontStyle = FontStyles.Bold;
            countText.alignment = TextAlignmentOptions.Center;
            countText.textWrappingMode = TextWrappingModes.NoWrap;
            countText.raycastTarget = false;

            var view = go.AddComponent<InventorySlotView>();
            var so = new SerializedObject(view);
            so.FindProperty("frame").objectReferenceValue = frame;
            so.FindProperty("icon").objectReferenceValue = iconImage;
            so.FindProperty("glow").objectReferenceValue = glow;
            so.FindProperty("countBadge").objectReferenceValue = badge.gameObject;
            so.FindProperty("countText").objectReferenceValue = countText;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static RectTransform Inset(Transform parent, string name, float inset)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            return rect;
        }

        private static Button TabButton(Transform parent, string name, TMP_FontAsset font, string text, Vector2 position, Sprite sprite)
        {
            var rect = Place(new GameObject(name, typeof(RectTransform)), parent, position, new Vector2(210f, 60f));
            var image = rect.gameObject.AddComponent<Image>();
            Sliced(image, sprite);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var label = Label(rect, "Label", font, text, Vector2.zero, new Vector2(210f, 60f), 24f, Color.white, TextAlignmentOptions.Center);
            label.raycastTarget = false;
            return button;
        }

        private static RectTransform Stretch(GameObject go, Transform parent)
        {
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static RectTransform Place(GameObject go, Transform parent, Vector2 topLeft, Vector2 size)
        {
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(topLeft.x, -topLeft.y);
            rect.sizeDelta = size;
            return rect;
        }

        private static TMP_Text Label(Transform parent, string name, TMP_FontAsset font, string text, Vector2 topLeft, Vector2 size,
            float fontSize, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
        {
            var rect = Place(new GameObject(name, typeof(RectTransform)), parent, topLeft, size);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.fontStyle = FontStyles.Bold;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }

        private static void Sliced(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
        }

        // ---------------------------------------------------------------- import ảnh

        private static Sprite ImportSprite(string path, Vector2 pivot)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                Debug.LogError($"[InventoryBuilder] Không thấy {path} – chạy Docs/ArtPreview/gen_items.py trước.");
                return null;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Ảnh UI 9-slice: border = số px giữ nguyên ở mỗi mép khi kéo giãn.</summary>
        private static Sprite ImportUiSprite(string name, int border)
        {
            string path = $"{UiArt}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                Debug.LogError($"[InventoryBuilder] Không thấy {path} – chạy Docs/ArtPreview/gen_items.py trước.");
                return null;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spriteBorder = new Vector4(border, border, border, border);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; // cần cho Image.Type.Sliced
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ---------------------------------------------------------------- đặt vào _Sandbox_B

        /// <summary>
        /// Đặt 2 rương, vài vật phẩm rời và màn hành trang vào scene đang mở (_Sandbox_B).
        /// Gọi lại thì xóa nhóm cũ rồi đặt lại. Tọa độ khớp SandboxLayout của TilesetBuilder (mặt đất hàng 10 = y -10).
        /// </summary>
        public static void PopulateSandbox()
        {
            var chestPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChestPrefabPath);
            var pickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PickupPrefabPath);
            var screenPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ScreenPrefabPath);
            if (chestPrefab == null || pickupPrefab == null || screenPrefab == null) return; // chưa chạy menu B/3

            var old = GameObject.Find(SandboxRootName);
            if (old != null) Object.DestroyImmediate(old);
            var group = new GameObject(SandboxRootName).transform;

            // Món cố định; phần còn lại do bảng rơi đồ (B3) thêm vào nếu đã chạy menu B/4.
            PlaceChest(chestPrefab, group, "Chest_A", "sandbox_b_chest_a", new Vector3(13.5f, -10f, 0f), ("journal_b1_01", 1));
            PlaceChest(chestPrefab, group, "Chest_B", "sandbox_b_chest_b", new Vector3(60.5f, -10f, 0f), ("boss_shark_tooth", 1));

            PlacePickup(pickupPrefab, group, "metal_silver", 2, "sandbox_b_pickup_1", new Vector3(11.5f, -9.3f, 0f));
            PlacePickup(pickupPrefab, group, "gem_green", 1, "sandbox_b_pickup_2", new Vector3(31.5f, -4.4f, 0f));   // trên khối đá nổi
            PlacePickup(pickupPrefab, group, "gem_yellow", 1, "sandbox_b_pickup_3", new Vector3(45.5f, -7.4f, 0f));

            if (Object.FindAnyObjectByType<InventoryScreen>() == null)
                PrefabUtility.InstantiatePrefab(screenPrefab, SceneManager.GetActiveScene());
            LootBuilder.PopulateSandbox(group);
            var noticePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NoticeHudBuilder.PrefabPath);
            if (noticePrefab != null && Object.FindAnyObjectByType<PromptToastHUD>() == null)
                PrefabUtility.InstantiatePrefab(noticePrefab, SceneManager.GetActiveScene());
        }

        private static void PlaceChest(GameObject prefab, Transform parent, string name, string id, Vector3 position,
            params (string itemId, int count)[] contents)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.position = position;
            var so = new SerializedObject(go.GetComponent<Chest>());
            so.FindProperty("id").stringValue = id;
            var list = so.FindProperty("contents");
            list.arraySize = contents.Length;
            for (int i = 0; i < contents.Length; i++)
            {
                var entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("item").objectReferenceValue = LoadItem(contents[i].itemId);
                entry.FindPropertyRelative("count").intValue = contents[i].count;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void PlacePickup(GameObject prefab, Transform parent, string itemId, int count, string persistentId, Vector3 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = $"Pickup_{itemId}";
            go.transform.position = position;
            var pickup = go.GetComponent<ItemPickup>();
            var so = new SerializedObject(pickup);
            var item = LoadItem(itemId);
            so.FindProperty("item").objectReferenceValue = item;
            so.FindProperty("count").intValue = count;
            so.FindProperty("persistentId").stringValue = persistentId;
            so.ApplyModifiedPropertiesWithoutUndo();
            var icon = go.GetComponentInChildren<SpriteRenderer>();
            if (icon != null && item != null) icon.sprite = item.icon;
        }

        private static ItemConfig LoadItem(string id) => AssetDatabase.LoadAssetAtPath<ItemConfig>($"{ItemsData}/{id}.asset");
    }
}
