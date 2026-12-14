using Invasion.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.EditorTools
{
    /// <summary>
    /// UI-HUD-01: prefab PromptToastHUD (gợi ý tương tác nổi trên vật thể + thông báo có màu theo loại).
    /// Ảnh sinh bởi Docs/ArtPreview/gen_items.py (Art/UI/Notice). InventoryBuilder gọi khi chạy menu Invasion/B/3.
    /// </summary>
    public static class NoticeHudBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/UI/PromptToastHUD.prefab";
        private const string ArtDir = "Assets/_Project/Art/UI/Notice";
        private const string FontPath = "Assets/_Project/Fonts/VietnameseUI SDF.asset";
        private static readonly Color KeyTextColor = new Color(0.08f, 0.12f, 0.18f);

        public static GameObject Build()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var bg = ImportSliced("notice_bg", 20);
            var border = ImportSliced("notice_border", 20);
            var key = ImportSliced("notice_key", 0);
            var circle = ImportSliced("notice_circle", 0);

            var root = new GameObject("PromptToastHUD");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60; // trên StatusHUD và màn hành trang
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            var hud = root.AddComponent<PromptToastHUD>();
            root.AddComponent<UITextScaler>(); // cỡ chữ Thường / Lớn (Cài đặt)

            // ---- gợi ý tương tác: [E] + chữ, nền tối viền xanh, tự co theo nội dung
            var prompt = New("Prompt", root.transform);
            prompt.anchorMin = prompt.anchorMax = new Vector2(0.5f, 0.5f);
            prompt.pivot = new Vector2(0.5f, 0f);
            var promptGroup = prompt.gameObject.AddComponent<CanvasGroup>();
            promptGroup.blocksRaycasts = false;
            SlicedImage(prompt.gameObject, bg);
            Row(prompt.gameObject, new RectOffset(16, 26, 10, 10), 14, TextAnchor.MiddleCenter);
            var fitter = prompt.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var promptBorder = Overlay(prompt, "Border", border);

            var keyRect = New("Key", prompt);
            var keyImage = keyRect.gameObject.AddComponent<Image>();
            keyImage.sprite = key;
            keyImage.raycastTarget = false;
            Size(keyRect.gameObject, 46f, 46f);
            var keyLabel = Text(Stretch(New("Label", keyRect)), font, "E", 28f, KeyTextColor, TextAlignmentOptions.Center);
            keyLabel.rectTransform.offsetMin = new Vector2(0f, 4f); // phím có cạnh dưới dày: dời chữ lên

            var promptText = Text(New("Text", prompt), font, "Mở rương", 28f, Color.white, TextAlignmentOptions.Left);

            // ---- thông báo: xếp dọc giữa phía trên màn hình
            var toasts = New("Toasts", root.transform);
            toasts.anchorMin = toasts.anchorMax = toasts.pivot = new Vector2(0.5f, 1f);
            toasts.anchoredPosition = new Vector2(0f, -215f); // chừa chỗ cho huy hiệu hết oxy
            toasts.sizeDelta = new Vector2(1400f, 420f);
            var column = toasts.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 10f;
            column.childAlignment = TextAnchor.UpperCenter;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = column.childForceExpandHeight = false;

            var toast = New("ToastTemplate", toasts);
            var group = toast.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            SlicedImage(toast.gameObject, bg);
            Row(toast.gameObject, new RectOffset(14, 30, 12, 12), 14, TextAnchor.MiddleLeft);
            var toastBorder = Overlay(toast, "Border", border);
            var iconRect = New("Icon", toast);
            var iconBack = iconRect.gameObject.AddComponent<Image>();
            iconBack.sprite = circle;
            iconBack.raycastTarget = false;
            Size(iconRect.gameObject, 40f, 40f);
            var glyph = Text(Stretch(New("Glyph", iconRect)), font, "!", 28f, KeyTextColor, TextAlignmentOptions.Center);
            var message = Text(New("Message", toast), font, "Túi đã đầy", 30f, Color.white, TextAlignmentOptions.Left);

            var view = toast.gameObject.AddComponent<ToastView>();
            var vs = new SerializedObject(view);
            vs.FindProperty("group").objectReferenceValue = group;
            vs.FindProperty("border").objectReferenceValue = toastBorder;
            vs.FindProperty("iconBack").objectReferenceValue = iconBack;
            vs.FindProperty("iconText").objectReferenceValue = glyph;
            vs.FindProperty("message").objectReferenceValue = message;
            vs.ApplyModifiedPropertiesWithoutUndo();

            var so = new SerializedObject(hud);
            void Set(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
            Set("canvasRect", root.GetComponent<RectTransform>());
            Set("prompt", prompt);
            Set("promptGroup", promptGroup);
            Set("promptKey", keyRect.gameObject);
            Set("promptText", promptText);
            Set("promptBorder", promptBorder);
            Set("toastContainer", toasts);
            Set("toastTemplate", view);
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static RectTransform New(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static RectTransform Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Image SlicedImage(GameObject go, Sprite sprite)
        {
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Viền phủ lên nền, không tham gia xếp hàng (tô màu theo loại thông báo).</summary>
        private static Image Overlay(RectTransform parent, string name, Sprite sprite)
        {
            var rect = Stretch(New(name, parent));
            rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            return SlicedImage(rect.gameObject, sprite);
        }

        private static HorizontalLayoutGroup Row(GameObject go, RectOffset padding, float spacing, TextAnchor align)
        {
            var row = go.AddComponent<HorizontalLayoutGroup>();
            row.padding = padding;
            row.spacing = spacing;
            row.childAlignment = align;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            return row;
        }

        private static void Size(GameObject go, float width, float height)
        {
            var element = go.AddComponent<LayoutElement>();
            element.minWidth = element.preferredWidth = width;
            element.minHeight = element.preferredHeight = height;
        }

        private static TMP_Text Text(RectTransform rect, TMP_FontAsset font, string text, float size, Color color, TextAlignmentOptions alignment)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }

        private static Sprite ImportSliced(string name, int border)
        {
            string path = $"{ArtDir}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                Debug.LogError($"[NoticeHudBuilder] Không thấy {path} – chạy Docs/ArtPreview/gen_items.py trước.");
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
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
