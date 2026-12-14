using System.IO;
using Invasion.Data;
using Invasion.Player;
using Invasion.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Invasion.EditorTools
{
    /// <summary>
    /// B4 (MEC-07, MEC-08): XP + điểm kỹ năng.
    /// - Data/ProgressionConfig.asset (bảng cấp + 3 kỹ năng), chỉ tạo khi chưa có → giữ số đã chỉnh.
    /// - PlayerProgression trên Player.prefab; XP cho bảng rơi đồ (chỉ điền khi đang là 0).
    /// - Prefab Prefabs/UI/ProgressHUD (thanh XP góc trên trái + thông báo nhặt đồ góc dưới phải).
    /// - Trang "Kỹ năng" trong màn hành trang (InventoryBuilder dựng lại prefab).
    /// </summary>
    public static class ProgressionBuilder
    {
        public const string ConfigPath = "Assets/_Project/Data/ProgressionConfig.asset";
        public const string HudPrefabPath = "Assets/_Project/Prefabs/UI/ProgressHUD.prefab";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string FontPath = "Assets/_Project/Fonts/VietnameseUI SDF.asset";
        private const string NoticeArt = "Assets/_Project/Art/UI/Notice";
        private const string SandboxPath = "Assets/_Project/Scenes/_Sandbox_B.unity";

        [MenuItem("Invasion/B/5. Dựng XP + điểm kỹ năng (đặt vào _Sandbox_B)")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            LootBuilder.Build();          // bảng rơi đồ (nơi chứa XP) phải có trước
            Build();
            InventoryBuilder.Build();     // dựng lại màn hành trang có trang Kỹ năng
            if (!File.Exists(SandboxPath))
            {
                Debug.LogWarning("[ProgressionBuilder] Chưa có _Sandbox_B – chạy Invasion/B/2 trước.");
                return;
            }
            var scene = EditorSceneManager.OpenScene(SandboxPath);
            InventoryBuilder.PopulateSandbox(); // đặt lại rương, cá đỏ và HUD (gọi PopulateSandbox bên dưới)
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[ProgressionBuilder] Xong. _Sandbox_B: hạ cá đỏ / mở rương để nhận XP, lên cấp rồi vào Trạm A, Tab → Kỹ năng.");
        }

        /// <summary>Chỉ dựng lại prefab ProgressHUD (thanh XP, mục tiêu, thông báo nhặt đồ). Base1/_Sandbox_B tự cập nhật theo prefab.</summary>
        [MenuItem("Invasion/B/5b. Dựng lại HUD cấp độ + mục tiêu")]
        public static void BuildHudFromMenu()
        {
            BuildHudPrefab();
            AssetDatabase.SaveAssets();
            Debug.Log("[ProgressionBuilder] Đã dựng lại ProgressHUD. Play Base1 hoặc _Sandbox_B để xem khung mục tiêu.");
        }

        public static void Build()
        {
            var config = BuildConfig();
            AddToPlayer(config);
            SetLootXp(LootBuilder.FishRedTable, 10);
            SetLootXp(LootBuilder.ChestCommonTable, 15);
            SetLootXp(LootBuilder.ChestBranchTable, 30);
            BuildHudPrefab();
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- dữ liệu

        private static ProgressionConfig BuildConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<ProgressionConfig>(ConfigPath);
            if (config != null) return config; // giữ số liệu đã chỉnh
            config = ScriptableObject.CreateInstance<ProgressionConfig>();
            config.skills.Add(new ProgressionConfig.Skill
            {
                kind = SkillKind.SwimSpeed,
                displayName = "Tốc bơi",
                description = "Bơi nhanh hơn: dễ thoát quái và kịp tới điểm oxy.",
                maxLevel = 5,
                perLevel = 0.06f,
                effectFormat = "+{0}% tốc bơi",
            });
            config.skills.Add(new ProgressionConfig.Skill
            {
                kind = SkillKind.Stamina,
                displayName = "Thể lực",
                description = "Dash hồi nhanh hơn.",
                maxLevel = 5,
                perLevel = 0.08f,
                effectFormat = "-{0}% thời gian hồi dash",
            });
            config.skills.Add(new ProgressionConfig.Skill
            {
                kind = SkillKind.OxygenResist,
                displayName = "Chịu oxy",
                description = "Khi bình oxy cạn, mất máu chậm hơn – thêm thời gian tìm điểm oxy hoặc về trạm.",
                maxLevel = 5,
                perLevel = 0.1f,
                effectFormat = "-{0}% sát thương khi hết oxy",
            });
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            AssetDatabase.CreateAsset(config, ConfigPath);
            return config;
        }

        private static void AddToPlayer(ProgressionConfig config)
        {
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var progression = root.GetComponent<PlayerProgression>();
                if (progression == null) progression = root.AddComponent<PlayerProgression>();
                var so = new SerializedObject(progression);
                if (so.FindProperty("config").objectReferenceValue == null) so.FindProperty("config").objectReferenceValue = config;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SetLootXp(string path, int xp)
        {
            var table = AssetDatabase.LoadAssetAtPath<LootTable>(path);
            if (table == null || table.xp > 0) return; // giữ số đã chỉnh
            table.xp = xp;
            EditorUtility.SetDirty(table);
        }

        // ---------------------------------------------------------------- HUD (uGUI, khung tham chiếu 1920x1080)

        private static void BuildHudPrefab()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var bg = AssetDatabase.LoadAssetAtPath<Sprite>($"{NoticeArt}/notice_bg.png");
            var border = AssetDatabase.LoadAssetAtPath<Sprite>($"{NoticeArt}/notice_border.png");
            if (bg == null) Debug.LogWarning("[ProgressionBuilder] Thiếu ảnh Art/UI/Notice – chạy Invasion/B/3 trước.");
            var gold = new Color(1f, 0.85f, 0.35f);
            var muted = new Color(0.62f, 0.7f, 0.8f);

            var root = new GameObject("ProgressHUD");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40; // dưới màn hành trang (50) và thông báo (60)
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            root.AddComponent<UITextScaler>(); // cỡ chữ Thường / Lớn (Cài đặt)

            // ---- thanh XP góc trên trái
            var xp = Anchored(New("XpBar", root.transform), new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(430f, 76f));
            Sliced(xp.gameObject, bg).color = new Color(1f, 1f, 1f, 0.92f);
            var xpBorder = Sliced(Stretch(New("Border", xp)).gameObject, border);
            xpBorder.color = new Color(gold.r, gold.g, gold.b, 0.55f);
            var level = InventoryBuilder.Label(xp, "Level", font, "CẤP 1", new Vector2(18f, 18f), new Vector2(120f, 40f), 28f, Color.white);
            var fill = InventoryBuilder.Bar(xp, "Bar", new Vector2(140f, 20f), new Vector2(270f, 16f), gold);
            var flash = Stretch(New("Flash", fill.parent)).gameObject.AddComponent<Image>();
            flash.color = new Color(1f, 1f, 1f, 0f);
            flash.raycastTarget = false;
            var xpText = InventoryBuilder.Label(xp, "Xp", font, "0/20 XP", new Vector2(140f, 40f), new Vector2(270f, 26f), 18f, muted);

            var badge = Anchored(New("PointsBadge", xp), new Vector2(0f, 1f), new Vector2(0f, -84f), new Vector2(300f, 38f));
            Sliced(badge.gameObject, bg);
            Sliced(Stretch(New("Border", badge)).gameObject, border).color = gold;
            var pointsText = InventoryBuilder.Label(badge, "Text", font, "+1 điểm kỹ năng", Vector2.zero, new Vector2(300f, 38f), 20f, gold,
                TextAlignmentOptions.Center);
            badge.gameObject.SetActive(false);

            BuildObjectivePanel(root.transform, font, bg, border, badge.gameObject);

            var bar = root.AddComponent<XpBarHUD>();
            var bs = new SerializedObject(bar);
            bs.FindProperty("fill").objectReferenceValue = fill;
            bs.FindProperty("fillImage").objectReferenceValue = fill.GetComponent<Image>();
            bs.FindProperty("flash").objectReferenceValue = flash;
            bs.FindProperty("levelText").objectReferenceValue = level;
            bs.FindProperty("xpText").objectReferenceValue = xpText;
            bs.FindProperty("pointsBadge").objectReferenceValue = badge.gameObject;
            bs.FindProperty("pointsText").objectReferenceValue = pointsText;
            bs.ApplyModifiedPropertiesWithoutUndo();

            // ---- thông báo nhặt đồ góc dưới phải, dòng mới nhất ở dưới
            var feed = Anchored(New("PickupFeed", root.transform), new Vector2(1f, 0f), new Vector2(-30f, 190f), new Vector2(460f, 330f));
            feed.pivot = new Vector2(1f, 0f);
            var column = feed.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 8f;
            column.childAlignment = TextAnchor.LowerRight;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = column.childForceExpandHeight = false;

            var row = New("RowTemplate", feed);
            var group = row.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Sliced(row.gameObject, bg);
            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.padding = new RectOffset(10, 20, 6, 6);
            rowLayout.spacing = 10f;
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.childControlWidth = rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = rowLayout.childForceExpandHeight = false;
            var icon = New("Icon", row).gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var iconSize = icon.gameObject.AddComponent<LayoutElement>();
            iconSize.minWidth = iconSize.preferredWidth = iconSize.minHeight = iconSize.preferredHeight = 40f;
            var label = New("Label", row).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.text = "+1 Bạc";
            label.fontSize = 26f;
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;

            var rowView = row.gameObject.AddComponent<PickupFeedRow>();
            var rs = new SerializedObject(rowView);
            rs.FindProperty("group").objectReferenceValue = group;
            rs.FindProperty("icon").objectReferenceValue = icon;
            rs.FindProperty("label").objectReferenceValue = label;
            rs.ApplyModifiedPropertiesWithoutUndo();

            var pickupFeed = root.AddComponent<PickupFeed>();
            var ps = new SerializedObject(pickupFeed);
            ps.FindProperty("container").objectReferenceValue = feed;
            ps.FindProperty("rowTemplate").objectReferenceValue = rowView;
            ps.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(HudPrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, HudPrefabPath);
            Object.DestroyImmediate(root);
        }

        // Khung mục tiêu (ObjectiveHUD): dưới thanh cấp, cao tự co theo nội dung.
        private static void BuildObjectivePanel(Transform root, TMP_FontAsset font, Sprite bg, Sprite border, GameObject pointsBadge)
        {
            var accent = new Color(0.55f, 0.86f, 0.95f);
            var muted = new Color(0.68f, 0.76f, 0.85f);
            var safe = new Color(0.42f, 0.95f, 0.55f);
            var circle = AssetDatabase.LoadAssetAtPath<Sprite>($"{NoticeArt}/notice_circle.png");

            var panel = Anchored(New("Objective", root), new Vector2(0f, 1f), new Vector2(24f, -152f), new Vector2(560f, 110f));
            Sliced(panel.gameObject, bg).color = new Color(1f, 1f, 1f, 0.92f);
            var column = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(20, 24, 14, 16);
            column.spacing = 6f;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            var fit = panel.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var borderRect = Stretch(New("Border", panel));
            borderRect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var borderImage = Sliced(borderRect.gameObject, border);
            borderImage.color = accent;

            // Hàng tiêu đề: biểu tượng "!" + "MỤC TIÊU".
            var head = New("Header", panel);
            var row = head.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 10f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var iconRect = New("Icon", head);
            var icon = iconRect.gameObject.AddComponent<Image>();
            icon.sprite = circle;
            icon.color = accent;
            icon.raycastTarget = false;
            var iconSize = iconRect.gameObject.AddComponent<LayoutElement>();
            iconSize.minWidth = iconSize.preferredWidth = iconSize.minHeight = iconSize.preferredHeight = 30f;
            var glyph = Text(Stretch(New("Glyph", iconRect)), font, "!", 24f, new Color(0.08f, 0.12f, 0.18f));
            glyph.alignment = TextAlignmentOptions.Center;
            glyph.rectTransform.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            // Không giãn chữ: dấu tiếng Việt (Ụ, Ê) lệch khỏi chữ khi characterSpacing lớn.
            var header = Text(New("Title", head), font, "MỤC TIÊU", 23f, accent);

            var main = Text(New("Main", panel), font, "Tới lối ra phía bên phải", 34f, Color.white);
            main.textWrappingMode = TextWrappingModes.Normal;
            var side = Text(New("Side", panel), font, "1 nhiệm vụ phụ  ·  Tab để xem", 22f, muted);
            side.fontStyle = FontStyles.Normal;
            var safeText = Text(New("Safe", panel), font, "Vùng an toàn – oxy được nạp đầy", 22f, safe);
            side.gameObject.SetActive(false);
            safeText.gameObject.SetActive(false);

            var hud = root.gameObject.AddComponent<ObjectiveHUD>();
            var so = new SerializedObject(hud);
            so.FindProperty("panel").objectReferenceValue = panel;
            so.FindProperty("border").objectReferenceValue = borderImage;
            so.FindProperty("icon").objectReferenceValue = icon;
            so.FindProperty("header").objectReferenceValue = header;
            so.FindProperty("mainText").objectReferenceValue = main;
            so.FindProperty("sideRow").objectReferenceValue = side.gameObject;
            so.FindProperty("sideText").objectReferenceValue = side;
            so.FindProperty("safeRow").objectReferenceValue = safeText.gameObject;
            so.FindProperty("pointsBadge").objectReferenceValue = pointsBadge;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TextMeshProUGUI Text(RectTransform rect, TMP_FontAsset font, string text, float size, Color color)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.color = color;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>Đặt ProgressHUD vào scene đang mở nếu chưa có. InventoryBuilder.PopulateSandbox gọi.</summary>
        public static void PopulateSandbox()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath);
            if (prefab != null && Object.FindAnyObjectByType<XpBarHUD>() == null)
                PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene());
        }

        private static RectTransform New(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static RectTransform Anchored(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static RectTransform Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Image Sliced(GameObject go, Sprite sprite)
        {
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }
    }
}
