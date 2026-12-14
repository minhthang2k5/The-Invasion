using System.IO;
using Invasion.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.EditorTools
{
    /// <summary>Dựng Prefabs/UI/OxygenWarning từ ảnh ở Art/UI/OxygenWarning (sinh bằng Docs/ArtPreview/oxy_warning).</summary>
    public static class OxygenWarningBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/UI/OxygenWarning.prefab";
        private const string ArtDir = "Assets/_Project/Art/UI/OxygenWarning";
        private static readonly Vector2 Box = new Vector2(660f, 180f); // ô huy hiệu + chữ

        [MenuItem("Invasion/Màn chơi/Dựng cảnh báo hết oxy")]
        public static void Build()
        {
            Import();
            var root = new GameObject("OxygenWarning");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -5; // dưới StatusHUD để thanh máu, oxy, súng không bị che
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            var group = root.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;

            Transform parent = root.transform;
            var fog = Full(parent, "Fog", "fog");
            Full(parent, "Dark", "dark");
            var redEdge = Full(parent, "RedEdge", "red");
            var frame = Full(parent, "Frame", "frame");
            frame.type = Image.Type.Sliced;
            frame.rectTransform.offsetMin = new Vector2(15f, 15f);
            frame.rectTransform.offsetMax = new Vector2(-15f, -15f);

            var corners = new Graphic[4];
            for (int i = 0; i < 4; i++)
            {
                var anchor = new Vector2(i % 2, i < 2 ? 1f : 0f);
                var image = Place(parent, "Corner" + i, "corner", anchor, new Vector2(i % 2 == 0 ? 102f : -102f, i < 2 ? -102f : 102f));
                image.rectTransform.localScale = new Vector3(i % 2 == 0 ? 1f : -1f, i < 2 ? 1f : -1f, 1f);
                corners[i] = image;
            }
            var chevrons = new Graphic[6];
            for (int i = 0; i < 6; i++)
            {
                bool left = i < 3;
                float x = 71f + 27f * (i % 3);
                var image = Place(parent, "Chevron" + i, "chevron", new Vector2(left ? 0f : 1f, 0.5f), new Vector2(left ? x : -x, 0f));
                image.rectTransform.localScale = new Vector3(left ? 1f : -1f, 1f, 1f);
                chevrons[i] = image;
            }
            var beatRect = New(parent, "Heartbeat");
            beatRect.anchorMin = beatRect.anchorMax = new Vector2(0.5f, 0f);
            beatRect.sizeDelta = new Vector2(390f, 96f);
            beatRect.anchoredPosition = new Vector2(0f, 69f);
            var beat = beatRect.gameObject.AddComponent<RawImage>();
            beat.texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtDir}/heartbeat.png");
            beat.raycastTarget = false;

            var badge = New(parent, "Badge");
            badge.anchorMin = badge.anchorMax = new Vector2(0.5f, 1f);
            badge.sizeDelta = Box;
            badge.anchoredPosition = new Vector2(51f, -117f);
            var iconGlow = Part(badge, "IconGlow", "icon_glow");
            var tank = Part(badge, "Tank", "tank");
            var tankBar = Part(tank.transform, "Bar", "tank_bar");
            Part(badge, "Gauge", "gauge");
            var needle = Part(badge, "Needle", "needle");
            needle.rectTransform.anchoredPosition = new Vector2(-216f, -27f); // tâm đồng hồ
            var textGlow = Part(badge, "TextGlow", "text_glow");
            var glitchLeft = Part(badge, "GlitchLeft", "text_mask");
            glitchLeft.color = new Color(0.31f, 0.9f, 1f, 0f);
            glitchLeft.rectTransform.anchoredPosition = new Vector2(-9f, 0f);
            var glitchRight = Part(badge, "GlitchRight", "text_mask");
            glitchRight.color = new Color(1f, 0.16f, 0.24f, 0f);
            glitchRight.rectTransform.anchoredPosition = new Vector2(9f, 0f);
            Part(badge, "Text", "text");

            var warning = root.AddComponent<OxygenWarning>();
            var so = new SerializedObject(warning);
            void Set(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
            void List(string field, Object[] values)
            {
                var array = so.FindProperty(field);
                array.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            Set("group", group);
            Set("fog", fog);
            Set("redEdge", redEdge);
            Set("frame", frame);
            List("corners", corners);
            List("chevrons", chevrons);
            Set("heartbeat", beat);
            Set("tank", tank.rectTransform);
            Set("tankBar", tankBar);
            Set("needle", needle.rectTransform);
            Set("iconGlow", iconGlow);
            Set("textGlow", textGlow);
            Set("glitchLeft", glitchLeft);
            Set("glitchRight", glitchRight);
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void Import()
        {
            AssetDatabase.Refresh();
            foreach (string file in Directory.GetFiles(ArtDir, "*.png"))
            {
                string path = file.Replace('\\', '/');
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.spriteBorder = path.EndsWith("/frame.png") ? new Vector4(44f, 44f, 44f, 44f) : Vector4.zero;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = path.EndsWith("/heartbeat.png") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
            }
        }

        private static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/{name}.png");

        private static RectTransform New(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image Picture(RectTransform rect, string art)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Load(art);
            image.raycastTarget = false;
            return image;
        }

        private static Image Full(Transform parent, string name, string art)
        {
            var rect = New(parent, name);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return Picture(rect, art);
        }

        private static Image Place(Transform parent, string name, string art, Vector2 anchor, Vector2 position)
        {
            var rect = New(parent, name);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = Load(art).rect.size;
            rect.anchoredPosition = position;
            return Picture(rect, art);
        }

        private static Image Part(Transform parent, string name, string art) =>
            Place(parent, name, art, new Vector2(0.5f, 0.5f), Vector2.zero);
    }
}
