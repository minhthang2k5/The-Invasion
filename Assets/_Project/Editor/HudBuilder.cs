using Invasion.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.EditorTools
{
    /// <summary>UI-HUD-01: import ảnh HUD, tạo font tiếng Việt, prefab StatusHUD và đặt vào _Sandbox_A.</summary>
    public static class HudBuilder
    {
        private const string ArtDir = "Assets/_Project/Art/UI";
        private const string FontPath = "Assets/_Project/Fonts/VietnameseUI SDF.asset";
        private const string PrefabPath = "Assets/_Project/Prefabs/UI/StatusHUD.prefab";
        private const string ScenePath = "Assets/_Project/Scenes/_Sandbox_A.unity";

        [MenuItem("Invasion/UI/Dựng HUD thanh máu")]
        public static void Build()
        {
            GameObject prefab = BuildPrefab(BuildFont());
            var scene = EditorSceneManager.OpenScene(ScenePath);
            if (Object.FindAnyObjectByType<StatusHUD>() == null)
            {
                PrefabUtility.InstantiatePrefab(prefab, scene);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("[HudBuilder] Xong. Mở _Sandbox_A và bấm Play.");
        }

        private static TMP_FontAsset BuildFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font != null) return font;

            var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            font = TMP_FontAsset.CreateFontAsset(source); // dynamic: tự thêm chữ có dấu khi cần
            AssetDatabase.CreateAsset(font, FontPath);
            font.atlasTexture.name = "VietnameseUI Atlas";
            font.material.name = "VietnameseUI Material";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            font.TryAddCharacters("MÁUTHẤPHẾTOXYDASH!O2%0123456789 ");
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        // Tọa độ: gốc ở góc trên trái, y hướng xuống, theo khung tham chiếu 1920x1080.
        private static GameObject BuildPrefab(TMP_FontAsset font)
        {
            var root = new GameObject("StatusHUD");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            var hud = root.AddComponent<StatusHUD>();

            // Cả cụm neo ở góc dưới trái màn hình; các phần con xếp theo góc trên trái của cụm.
            var panel = new GameObject("Panel", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(root.transform, false);
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.zero;
            panel.anchoredPosition = new Vector2(8f, 8f);
            panel.sizeDelta = new Vector2(560f, 240f);
            Transform t = panel;

            var center = new Vector2(120f, 120f);
            Image glow = Picture(t, "Glow", "hud_glow", center, 231f);
            Picture(t, "Disc", "hud_disc", center, 185f);
            Image healthBack = Ring(t, "HealthBack", "hud_ring_health", center, 167f);
            healthBack.color = new Color(0.17f, 0.2f, 0.32f);
            Image healthRing = Ring(t, "HealthFill", "hud_ring_health", center, 167f);
            Picture(t, "Ticks", "hud_ticks", center, 167f);
            Image oxygenBack = Ring(t, "OxygenBack", "hud_ring_oxygen", center, 121f);
            oxygenBack.color = new Color(0.17f, 0.2f, 0.32f);
            Image oxygenRing = Ring(t, "OxygenFill", "hud_ring_oxygen", center, 121f);
            Image helmet = Picture(t, "Helmet", "hud_helmet", center + new Vector2(2f, -4f), 90f);
            helmet.preserveAspect = true;
            TMP_Text number = Label(t, "HealthNumber", font, center + new Vector2(0f, 72f), 120f, 32f, TextAlignmentOptions.Center);

            Image warning = Picture(t, "Warning", "hud_warning", new Vector2(244f, 75f), 28f);
            TMP_Text title = Label(t, "HealthTitle", font, new Vector2(230f, 75f), 220f, 23f, TextAlignmentOptions.Left);
            TMP_Text oxygenText = Label(t, "OxygenText", font, new Vector2(230f, 115f), 320f, 28f, TextAlignmentOptions.Left);
            var dashCenter = new Vector2(248f, 160f);
            Picture(t, "DashBack", "hud_dash_bg", dashCenter, 40f);
            Image dashRing = Ring(t, "DashFill", "hud_dash_ring", dashCenter, 40f, fullCircle: true);
            Image arrows = Picture(t, "DashArrows", "hud_dash_arrows", dashCenter, 40f);
            TMP_Text dash = Label(t, "DashLabel", font, new Vector2(278f, 160f), 120f, 19f, TextAlignmentOptions.Left);
            dash.text = "DASH";
            dash.color = new Color(0.55f, 0.62f, 0.73f);
            // Khi cảnh báo, biểu tượng đứng trước chữ.
            title.margin = Vector4.zero;
            warning.rectTransform.anchoredPosition = new Vector2(388f, -75f);

            var serialized = new SerializedObject(hud);
            void Set(string field, Object value) => serialized.FindProperty(field).objectReferenceValue = value;
            Set("healthRing", healthRing);
            Set("oxygenRing", oxygenRing);
            Set("glow", glow);
            Set("dashRing", dashRing);
            Set("dashArrows", arrows);
            Set("warningIcon", warning);
            Set("healthNumber", number);
            Set("healthTitle", title);
            Set("oxygenText", oxygenText);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static RectTransform Place(GameObject go, Transform parent, Vector2 position, Vector2 size, Vector2 pivot)
        {
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = pivot;
            rect.anchoredPosition = new Vector2(position.x, -position.y);
            rect.sizeDelta = size;
            return rect;
        }

        private static Image Picture(Transform parent, string name, string sprite, Vector2 center, float size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            Place(go, parent, center, new Vector2(size, size), new Vector2(0.5f, 0.5f));
            var image = go.AddComponent<Image>();
            image.sprite = Import(sprite);
            image.raycastTarget = false;
            return image;
        }

        private static Image Ring(Transform parent, string name, string sprite, Vector2 center, float size, bool fullCircle = false)
        {
            Image image = Picture(parent, name, sprite, center, size);
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Radial360;
            image.fillClockwise = true;
            image.fillOrigin = fullCircle ? (int)Image.Origin360.Top : (int)Image.Origin360.Bottom;
            image.fillAmount = fullCircle ? 1f : 0.75f;
            // Cung 270° bắt đầu ở dưới-trái, hở phía đáy để đặt con số.
            if (!fullCircle) image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -45f);
            return image;
        }

        private static TMP_Text Label(Transform parent, string name, TMP_FontAsset font, Vector2 position,
            float width, float size, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            float pivotX = alignment == TextAlignmentOptions.Center ? 0.5f : 0f;
            Place(go, parent, position, new Vector2(width, size * 1.5f), new Vector2(pivotX, 0.5f));
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = FontStyles.Bold;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        private static Sprite Import(string name)
        {
            string path = $"{ArtDir}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single || importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
