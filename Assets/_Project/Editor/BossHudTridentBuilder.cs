using Invasion.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static Invasion.EditorTools.BossHudBuilder;

namespace Invasion.EditorTools
{
    /// <summary>
    /// UI-BOSS-01: thanh máu boss mẫu B "Đinh ba", dựng từ ảnh HP_BOSS_MERMAID _QUEEN.png đã tách lớp
    /// (Art/UI/BossHUD_Trident: khung, ruột máu, máu vừa mất, nền tối, mặt nạ, quầng sáng).
    /// Menu: 4 = tạo prefab, 5 = gắn vào Base1 (thay thanh cũ), 6 = scene xem thử. Chạy lại an toàn.
    /// </summary>
    public static class BossHudTridentBuilder
    {
        private const string ArtDir = "Assets/_Project/Art/UI/BossHUD_Trident";
        private const string SharedArtDir = "Assets/_Project/Art/UI/BossHUD"; // ánh nước, bọt khí, đầu sáng dùng chung mẫu A
        private const string PrefabName = "BossHUD_B_Trident";
        private const string PrefabPath = "Assets/_Project/Prefabs/UI/" + PrefabName + ".prefab";
        private const string FontPath = "Assets/_Project/Fonts/VietnameseUI SDF.asset";
        private const string PreviewScenePath = "Assets/_Project/Scenes/_BossHUDPreview.unity";
        private const string Base1Path = "Assets/_Project/Scenes/Base1.unity";

        // Khung ảnh đã cắt là 2520x784 px, lòng thanh nằm ở (586, 324) cỡ 1529x137 (gốc trên trái).
        private const float ArtW = 2520f, ArtH = 784f;
        private const float PanelW = 900f, Unit = PanelW / ArtW, PanelH = ArtH * Unit;
        private const float InnerX = 586f * Unit, InnerY = 324f * Unit, InnerW = 1529f * Unit, InnerH = 137f * Unit;

        private static readonly Vector2 TopLeft = new Vector2(0f, 1f), Mid = new Vector2(0.5f, 0.5f), LeftMid = new Vector2(0f, 0.5f);
        private static readonly Color Ink = new Color(0.02f, 0.05f, 0.14f, 0.95f);

        [MenuItem("Invasion/Boss/Giao diện máu/4. Tạo thanh máu Đinh ba (prefab)")]
        public static void Build()
        {
            if (Busy()) return;
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            var root = new GameObject(PrefabName);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50; // dưới thông báo (60), trên StatusHUD
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            var hud = root.AddComponent<BossHealthHUD>();
            root.AddComponent<UITextScaler>(); // cỡ chữ Thường / Lớn (Cài đặt)

            var top = new Vector2(0.5f, 1f);
            // lệch phải 72: vầng gai bên trái không đè lên ô MỤC TIÊU (rộng tới x = 584)
            var panel = Place(New("Panel", root.transform), top, top, top, new Vector2(72f, -8f), new Vector2(PanelW, PanelH));
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            // ---- quầng đỏ phía sau (chỉ sáng khi máu thấp)
            var glow = Img(Stretch(New("LowGlow", panel)).gameObject, Art("trident_glow"), Image.Type.Simple);
            glow.color = new Color(1f, 0.16f, 0.27f, 0f);

            // ---- lòng thanh: nền tối, máu vừa mất, máu
            var inner = Place(New("Inner", panel), TopLeft, TopLeft, TopLeft, new Vector2(InnerX, -InnerY), new Vector2(InnerW, InnerH));
            Img(inner.gameObject, Art("trident_well"), Image.Type.Simple);

            var ghostMask = Stretch(New("GhostMask", inner));
            ghostMask.gameObject.AddComponent<RectMask2D>();
            Img(Stretch(New("Ghost", ghostMask)).gameObject, Art("trident_ghost"), Image.Type.Simple);

            var fillMask = Stretch(New("FillMask", inner));
            fillMask.gameObject.AddComponent<RectMask2D>();
            Img(Stretch(New("Fill", fillMask)).gameObject, Art("trident_fill"), Image.Type.Simple);
            var shimmer = Place(New("Shimmer", fillMask), LeftMid, LeftMid, Mid, Vector2.zero, new Vector2(140f, InnerH));
            Img(shimmer.gameObject, Shared("shimmer"), Image.Type.Simple).color = new Color(1f, 1f, 1f, 0.35f);

            var bubbles = new RectTransform[10];
            for (int i = 0; i < bubbles.Length; i++)
            {
                float x = InnerW * (i + 0.5f) / bubbles.Length + (i % 3 - 1) * 7f;
                bubbles[i] = Place(New("Bubble" + i, fillMask), Vector2.zero, Vector2.zero, Mid, new Vector2(x, 0f), new Vector2(7f, 7f));
                Img(bubbles[i].gameObject, Shared("bubble"), Image.Type.Simple).color = new Color(1f, 1f, 1f, 0f);
            }

            var tipGlow = Place(New("TipGlow", inner), LeftMid, LeftMid, Mid, Vector2.zero, new Vector2(30f, InnerH));
            Img(tipGlow.gameObject, Shared("tip_glow"), Image.Type.Simple).color = new Color(0.8f, 0.97f, 1f, 0.9f);

            var flash = Img(Stretch(New("Flash", inner)).gameObject, Art("trident_mask"), Image.Type.Simple);
            flash.color = new Color(1f, 1f, 1f, 0f);

            // ---- khung đinh ba phủ trên cùng
            var frame = Img(Stretch(New("Frame", panel)).gameObject, Art("trident_frame"), Image.Type.Simple);

            // ---- phần trăm giữa thanh
            var barCenter = new Vector2(InnerX + InnerW * 0.5f, -(InnerY + InnerH * 0.5f));
            var pctSize = new Vector2(160f, InnerH);
            var pctShadow = Label(Place(New("PercentShadow", panel), TopLeft, TopLeft, Mid, barCenter + new Vector2(0f, -2f), pctSize), font, "100%", 24f, Ink, TextAlignmentOptions.Center);
            var pct = Label(Place(New("Percent", panel), TopLeft, TopLeft, Mid, barCenter, pctSize), font, "100%", 24f, Color.white, TextAlignmentOptions.Center);

            // ---- tên boss: khoảng trống phía trên thanh, bên phải vây cá
            var namePos = new Vector2(550f, -56f);
            var nameSize = new Vector2(420f, 44f);
            var nameShadow = Label(Place(New("NameShadow", panel), TopLeft, TopLeft, Mid, namePos + new Vector2(0f, -2f), nameSize), font, "NỮ VƯƠNG HẢI TRIỀU", 28f, Ink, TextAlignmentOptions.Center);
            var nameLabel = Label(Place(New("Name", panel), TopLeft, TopLeft, Mid, namePos, nameSize), font, "NỮ VƯƠNG HẢI TRIỀU", 28f, Color.white, TextAlignmentOptions.Center);
            nameLabel.enableVertexGradient = true;
            Color hi = new Color(0.92f, 1f, 1f), lo = new Color(0.36f, 0.82f, 0.95f);
            nameLabel.colorGradient = new VertexGradient(hi, hi, lo, lo);
            foreach (var t in new[] { nameLabel, nameShadow }) t.characterSpacing = 4f;

            // ---- số pha nằm trong viên ngọc
            var orb = new Vector2(405f * Unit, -(389f * Unit));
            var numeral = Label(Place(New("PhaseNumeral", panel), TopLeft, TopLeft, Mid, orb, new Vector2(44f, 40f)), font, "I", 28f, Ink, TextAlignmentOptions.Center);
            numeral.fontStyle = FontStyles.Bold;

            // ---- nối vào script
            var so = new SerializedObject(hud);
            void Set(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
            Set("group", group);
            Set("panel", panel);
            Set("barInner", inner);
            Set("frame", frame);
            Set("glow", glow);
            Set("flash", flash);
            Set("fillMask", fillMask.GetComponent<RectMask2D>());
            Set("ghostMask", ghostMask.GetComponent<RectMask2D>());
            Set("tipGlow", tipGlow);
            Set("shimmer", shimmer);
            Set("nameLabel", nameLabel);
            Set("nameShadow", nameShadow);
            Set("percentLabel", pct);
            Set("percentShadow", pctShadow);
            Set("phaseNumeral", numeral);
            var arr = so.FindProperty("bubbles");
            arr.arraySize = bubbles.Length;
            for (int i = 0; i < bubbles.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = bubbles[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[BossHUD] Xong: {PrefabPath}. Menu 5 gắn vào Base1, menu 6 mở scene xem thử.");
        }

        [MenuItem("Invasion/Boss/Giao diện máu/5. Gắn thanh máu Đinh ba vào Base1")]
        public static void Attach()
        {
            if (Busy()) return;
            Replace(Base1Path, false);
        }

        [MenuItem("Invasion/Boss/Giao diện máu/6. Xem thử thanh máu Đinh ba (máu giả)")]
        public static void BuildPreview()
        {
            if (Busy()) return;
            Replace(PreviewScenePath, true);
        }

        // Thay mọi thanh máu boss trong scene bằng prefab Đinh ba.
        private static void Replace(string scenePath, bool demo)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                EditorUtility.DisplayDialog("Thanh máu boss", "Chưa có prefab. Chạy menu 4 trước.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(scenePath);
            foreach (var root in scene.GetRootGameObjects())
                if (root.name.StartsWith("BossHUD_")) Object.DestroyImmediate(root);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            if (demo)
            {
                var so = new SerializedObject(instance.GetComponent<BossHealthHUD>());
                so.FindProperty("demoMode").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[BossHUD] Đã gắn {PrefabName} vào {scenePath}.");
        }

        private static bool Busy()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) return false;
            EditorUtility.DisplayDialog("Thanh máu boss", "Hãy thoát Play mode trước khi chạy.", "OK");
            return true;
        }

        private static Sprite Shared(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{SharedArtDir}/{name}.png");

        private static Sprite Art(string name)
        {
            string path = $"{ArtDir}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = true; // ảnh lớn gấp đôi cỡ hiển thị, có mipmap thì thu nhỏ không răng cưa
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
