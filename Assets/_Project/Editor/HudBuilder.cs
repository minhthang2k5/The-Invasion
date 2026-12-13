using Invasion.Data;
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
            SetUpGun();
            GameObject prefab = BuildPrefab(BuildFont());
            var scene = EditorSceneManager.OpenScene(ScenePath);
            if (Object.FindAnyObjectByType<StatusHUD>() == null)
            {
                PrefabUtility.InstantiatePrefab(prefab, scene);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("[HudBuilder] Xong. Mở _Sandbox_A và bấm Play.");
        }

        private static void SetUpGun()
        {
            var gun = AssetDatabase.LoadAssetAtPath<WeaponConfig>("Assets/_Project/Data/Weapons/GunBasic.asset");
            if (gun == null || gun.magazineSize > 0) return; // đã điền thì giữ số của nhóm
            gun.magazineSize = 30;
            gun.reloadTime = 1.5f;
            gun.lowAmmo = 6;
            EditorUtility.SetDirty(gun);
            AssetDatabase.SaveAssets();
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
            panel.anchoredPosition = new Vector2(8f, 130f); // chừa chỗ cho khung vũ khí bên dưới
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

            BuildWeaponPanel(root.transform, font);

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

        // Khung vũ khí (súng: số đạn; dao: thời gian hồi), góc dưới trái, dưới thanh máu.
        private static void BuildWeaponPanel(Transform root, TMP_FontAsset font)
        {
            var panel = new GameObject("WeaponPanel", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(root, false);
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.zero;
            panel.anchoredPosition = new Vector2(24f, 12f);
            panel.sizeDelta = new Vector2(376f, 140f);
            var hud = panel.gameObject.AddComponent<WeaponHUD>();
            Transform t = panel;
            var frameCenter = new Vector2(188f, 53f);
            var frameSize = new Vector2(376f, 106f);

            Image fill = Picture(t, "Frame", "hud_weapon_fill", frameCenter, 1f);
            fill.rectTransform.sizeDelta = frameSize;
            Image border = Picture(t, "Border", "hud_weapon_border", frameCenter, 1f);
            border.rectTransform.sizeDelta = frameSize;

            Image icon = Picture(t, "Icon", "hud_bullet", new Vector2(92f, 40f), 1f);
            icon.sprite = null; // lấy sprite của WeaponConfig lúc chạy
            icon.preserveAspect = true;
            icon.rectTransform.sizeDelta = new Vector2(140f, 56f);

            TMP_Text number = Label(t, "Ammo", font, new Vector2(190f, 40f), 115f, 52f, TextAlignmentOptions.Left);
            number.alignment = TextAlignmentOptions.Right;
            TMP_Text total = Label(t, "Magazine", font, new Vector2(312f, 48f), 60f, 22f, TextAlignmentOptions.Left);

            var row = new GameObject("Bullets", typeof(RectTransform)).GetComponent<RectTransform>();
            Place(row.gameObject, t, new Vector2(20f, 82f), new Vector2(340f, 24f), new Vector2(0f, 0.5f));
            Image template = Picture(row, "Bullet", "hud_bullet", new Vector2(0f, 0f), 1f);
            template.rectTransform.sizeDelta = new Vector2(8f, 22f);
            template.gameObject.SetActive(false);

            Image barBack = Picture(t, "KnifeBarBack", "hud_bullet", new Vector2(190f, 82f), 1f);
            barBack.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            barBack.type = Image.Type.Sliced;
            barBack.color = new Color(0.17f, 0.2f, 0.32f);
            barBack.rectTransform.sizeDelta = new Vector2(340f, 12f);
            var barFill = new GameObject("KnifeBarFill", typeof(RectTransform)).GetComponent<RectTransform>();
            barFill.SetParent(barBack.transform, false);
            barFill.anchorMin = Vector2.zero;
            barFill.anchorMax = Vector2.one;
            barFill.offsetMin = barFill.offsetMax = Vector2.zero;
            var barImage = barFill.gameObject.AddComponent<Image>();
            barImage.raycastTarget = false;

            TMP_Text caption = Label(t, "Caption", font, new Vector2(20f, 123f), 352f, 19f, TextAlignmentOptions.Left);
            caption.alignment = TextAlignmentOptions.Right;

            var serialized = new SerializedObject(hud);
            void Set(string field, Object value) => serialized.FindProperty(field).objectReferenceValue = value;
            Set("border", border);
            Set("icon", icon);
            Set("number", number);
            Set("total", total);
            Set("caption", caption);
            Set("bulletRow", row);
            Set("bulletTemplate", template);
            Set("knifeBar", barBack.gameObject);
            Set("knifeFill", barFill);
            serialized.ApplyModifiedPropertiesWithoutUndo();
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
