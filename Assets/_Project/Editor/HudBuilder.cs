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
            if (gun == null) return;
            if (gun.magazineSize > 0 && gun.skillCooldown > 0f) return; // đã điền thì giữ số của nhóm
            if (gun.magazineSize <= 0)
            {
                gun.magazineSize = 30;
                gun.reloadTime = 1.5f;
                gun.lowAmmo = 6;
            }
            if (gun.skillCooldown <= 0f) gun.skillCooldown = 10f;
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
            panel.anchoredPosition = new Vector2(8f, 176f); // chừa chỗ cho khung vũ khí và lửa kỹ năng bên dưới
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

        // Khung vũ khí, góc dưới trái, dưới thanh máu: ô kỹ năng lục giác + khung súng/dao.
        private static void BuildWeaponPanel(Transform root, TMP_FontAsset font)
        {
            var panel = new GameObject("WeaponPanel", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(root, false);
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.zero;
            panel.anchoredPosition = new Vector2(20f, 10f);
            panel.sizeDelta = new Vector2(416f, 150f);
            var hud = panel.gameObject.AddComponent<WeaponHUD>();
            Transform t = panel;
            var hex = new Vector2(68f, 74f);
            var frameCenter = new Vector2(243f, 66f);
            var frameSize = new Vector2(330f, 104f);

            Image fill = Picture(t, "Frame", "hud_gun_fill", frameCenter, 1f);
            fill.rectTransform.sizeDelta = frameSize;
            Image border = Picture(t, "Border", "hud_gun_border", frameCenter, 1f);
            border.rectTransform.sizeDelta = frameSize;

            Image icon = Picture(t, "Icon", "hud_bullet", new Vector2(200f, 52f), 1f);
            icon.sprite = null; // lấy sprite của WeaponConfig lúc chạy
            icon.preserveAspect = true;
            icon.rectTransform.sizeDelta = new Vector2(120f, 48f);

            TMP_Text number = Label(t, "Ammo", font, new Vector2(258f, 52f), 100f, 50f, TextAlignmentOptions.Left);
            number.alignment = TextAlignmentOptions.Right;
            TMP_Text total = Label(t, "Magazine", font, new Vector2(362f, 59f), 46f, 20f, TextAlignmentOptions.Left);

            var row = new GameObject("Bullets", typeof(RectTransform)).GetComponent<RectTransform>();
            Place(row.gameObject, t, new Vector2(142f, 94f), new Vector2(254f, 22f), new Vector2(0f, 0.5f));
            Image template = Picture(row, "Bullet", "hud_bullet", new Vector2(0f, 0f), 1f);
            template.rectTransform.sizeDelta = new Vector2(6f, 20f);
            template.gameObject.SetActive(false);

            Image barBack = Picture(t, "KnifeBarBack", "hud_bullet", new Vector2(269f, 94f), 1f);
            barBack.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            barBack.type = Image.Type.Sliced;
            barBack.color = new Color(0.17f, 0.2f, 0.32f);
            barBack.rectTransform.sizeDelta = new Vector2(254f, 12f);
            var barFill = new GameObject("KnifeBarFill", typeof(RectTransform)).GetComponent<RectTransform>();
            barFill.SetParent(barBack.transform, false);
            barFill.anchorMin = Vector2.zero;
            barFill.anchorMax = Vector2.one;
            barFill.offsetMin = barFill.offsetMax = Vector2.zero;
            var barImage = barFill.gameObject.AddComponent<Image>();
            barImage.raycastTarget = false;

            TMP_Text caption = Label(t, "Caption", font, new Vector2(142f, 136f), 266f, 18f, TextAlignmentOptions.Left);
            caption.alignment = TextAlignmentOptions.Right;

            // Ô kỹ năng (vẽ sau khung súng để đè lên mép trái). Lửa nằm dưới cùng của ô.
            var slot = new GameObject("SkillSlot", typeof(RectTransform)).GetComponent<RectTransform>();
            Place(slot.gameObject, t, Vector2.zero, new Vector2(416f, 150f), new Vector2(0f, 1f));
            Image flame = Picture(slot, "Flame", "hud_skill_flame_00", hex + new Vector2(0f, -18f), 1f);
            flame.rectTransform.sizeDelta = new Vector2(220f, 244f);
            Picture(slot, "HexBack", "hud_skill_bg", hex, 140f);
            Image skillFill = Picture(slot, "HexFill", "hud_skill_fill", hex, 140f);
            skillFill.type = Image.Type.Filled;
            skillFill.fillMethod = Image.FillMethod.Vertical;
            skillFill.fillOrigin = (int)Image.OriginVertical.Bottom;
            Image skillBorder = Picture(slot, "HexBorder", "hud_skill_border", hex, 140f);
            Image star = Picture(slot, "Star", "hud_skill_star", hex + new Vector2(0f, -10f), 84f); // biểu tượng kỹ năng của súng
            star.preserveAspect = true;
            TMP_Text seconds = Label(slot, "Seconds", font, hex + new Vector2(0f, -8f), 110f, 34f, TextAlignmentOptions.Center);
            Picture(slot, "Key", "hud_skill_key", hex + new Vector2(0f, 46f), 32f);
            TMP_Text key = Label(slot, "KeyText", font, hex + new Vector2(0f, 46f), 32f, 18f, TextAlignmentOptions.Center);
            key.text = "Q";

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
            Set("skillSlot", slot.gameObject);
            Set("skillFill", skillFill);
            Set("skillBorder", skillBorder);
            Set("skillStar", star);
            Set("skillFlame", flame);
            Set("skillSeconds", seconds);
            SerializedProperty frames = serialized.FindProperty("flameFrames");
            frames.arraySize = 16;
            for (int i = 0; i < 16; i++)
                frames.GetArrayElementAtIndex(i).objectReferenceValue = Import($"hud_skill_flame_{i:00}");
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
