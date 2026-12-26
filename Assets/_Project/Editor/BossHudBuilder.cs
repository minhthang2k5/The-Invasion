using System;
using System.Collections.Generic;
using System.IO;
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
    /// UI-BOSS-01: thanh máu boss trên màn hình, mẫu A "Vương miện": vương miện vàng, bảng tên, cánh vàng hai đầu,
    /// khung vàng nhiều lớp, thanh đỏ thẫm vảy cá, huy hiệu pha. Toàn bộ ảnh vẽ bằng code (Art/UI/BossHUD).
    /// Menu: 1 = tạo ảnh + prefab, 2 = gắn vào Base1, 3 = scene xem thử (máu giả, không cần boss). Chạy lại an toàn.
    /// </summary>
    public static class BossHudBuilder
    {
        private const string ArtDir = "Assets/_Project/Art/UI/BossHUD";
        private const string PrefabPath = "Assets/_Project/Prefabs/UI/BossHUD_A_Crown.prefab";
        private const string FontPath = "Assets/_Project/Fonts/VietnameseUI SDF.asset";
        private const string PreviewScenePath = "Assets/_Project/Scenes/_BossHUDPreview.unity";
        private const string Base1Path = "Assets/_Project/Scenes/Base1.unity";
        private const string PrefabName = "BossHUD_A_Crown";

        // Bố cục (đơn vị canvas 1920x1080). Panel 920x152 neo giữa phía trên.
        private const float BarW = 832f, BarH = 44f, Inset = 5f;

        private static readonly Color Dark = new Color(0.23f, 0.145f, 0.02f);

        // ---------------------------------------------------------------- menu
        [MenuItem("Invasion/Boss/Giao diện máu/1. Tạo thanh máu boss (ảnh + prefab)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Thanh máu boss", "Hãy thoát Play mode trước khi chạy.", "OK");
                return;
            }
            Directory.CreateDirectory(ArtDir);
            AssetDatabase.Refresh();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            Sprite crown = Save(DrawCrown(), "crown", Vector4.zero);
            Sprite wing = Save(DrawWing(), "wing", Vector4.zero);
            Sprite flourish = Save(DrawFlourish(), "flourish", Vector4.zero);
            Sprite frameRing = Save(DrawFrameRing(128, 44, 15f, 5f), "frame_ring", new Vector4(18, 18, 18, 18));
            Sprite well = Save(DrawWell(128, 34, 10f), "well", new Vector4(12, 12, 12, 12));
            Sprite fill = Save(DrawPill(128, 34, new[] { (0f, new Color(0.43f, 0.04f, 0.1f)), (0.3f, new Color(0.70f, 0.07f, 0.16f)), (0.65f, new Color(0.91f, 0.16f, 0.25f)), (1f, new Color(1f, 0.44f, 0.49f)) }, true), "fill_red", new Vector4(17, 0, 17, 0));
            Sprite ghost = Save(DrawPill(128, 34, new[] { (0f, new Color(0.77f, 0.54f, 0.24f)), (0.55f, new Color(1f, 0.81f, 0.52f)), (1f, new Color(1f, 0.94f, 0.82f)) }, false), "ghost_gold", new Vector4(17, 0, 17, 0));
            Sprite scales = Save(DrawScales(), "scales", Vector4.zero, repeat: true);
            Sprite shimmerSprite = Save(DrawShimmer(160, 34), "shimmer", Vector4.zero);
            Sprite tip = Save(DrawTip(40, 64), "tip_glow", Vector4.zero);
            Sprite bubble = Save(DrawBubble(16), "bubble", Vector4.zero);
            Sprite glow = Save(DrawGlow(128, 64, 12f), "glow", new Vector4(40, 40, 40, 40));
            Sprite medal = Save(DrawMedal(148), "phase_medal", Vector4.zero);
            Sprite diamond = Save(DrawDiamond(48), "diamond", Vector4.zero);
            Sprite white = Save(DrawWhite(), "white", Vector4.zero);
            AssetDatabase.SaveAssets();

            BuildPrefab(font, crown, wing, flourish, frameRing, well, fill, ghost, scales, shimmerSprite, tip, bubble, glow, medal, diamond, white);
            Debug.Log($"[BossHUD] Xong: {PrefabPath}. Menu 2 gắn vào Base1, menu 3 mở scene xem thử.");
        }

        [MenuItem("Invasion/Boss/Giao diện máu/2. Gắn thanh máu boss vào Base1")]
        public static void Attach()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Thanh máu boss", "Hãy thoát Play mode trước khi gắn.", "OK");
                return;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                EditorUtility.DisplayDialog("Thanh máu boss", "Chưa có prefab. Chạy menu 1 trước.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(Base1Path);
            foreach (var root in scene.GetRootGameObjects())
                if (root.name.StartsWith("BossHUD_")) Object.DestroyImmediate(root);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = PrefabName;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[BossHUD] Đã gắn vào Base1. Thanh máu tự hiện khi boss giao chiến.");
        }

        [MenuItem("Invasion/Boss/Giao diện máu/3. Mở scene xem thử (máu giả)")]
        public static void BuildPreview()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                EditorUtility.DisplayDialog("Thanh máu boss", "Chưa có prefab. Chạy menu 1 trước.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.08f, 0.24f);
            cam.orthographic = true;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var so = new SerializedObject(instance.GetComponent<BossHealthHUD>());
            so.FindProperty("demoMode").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, PreviewScenePath);
            Debug.Log("[BossHUD] Đã mở _BossHUDPreview. Bấm Play để xem máu giả chạy.");
        }

        // ---------------------------------------------------------------- prefab
        private static void BuildPrefab(TMP_FontAsset font, Sprite crown, Sprite wing, Sprite flourish, Sprite frameRing, Sprite well, Sprite fill,
            Sprite ghost, Sprite scales, Sprite shimmerSprite, Sprite tip, Sprite bubble, Sprite glow, Sprite medal, Sprite diamond, Sprite white)
        {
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

            var panel = Place(New("Panel", root.transform), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(920f, 152f));
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            // ---- ánh đỏ phía sau khung (chỉ sáng khi máu thấp)
            var glowImage = Img(Place(New("LowGlow", panel), Top, Top, Mid, new Vector2(0f, -118f), new Vector2(BarW + 60f, BarH + 60f)).gameObject, glow, Image.Type.Sliced);
            glowImage.color = new Color(1f, 0.16f, 0.27f, 0f);

            // ---- thân thanh: nền + hai lớp cắt (ghost, máu) + khung phủ lên trên
            var bar = Place(New("Bar", panel), Top, Top, new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(BarW, BarH));
            var inner = Inset_(New("Inner", bar), Inset);
            Img(inner.gameObject, well, Image.Type.Sliced);

            var ghostMask = Stretch(New("GhostMask", inner));
            ghostMask.gameObject.AddComponent<RectMask2D>();
            Img(Stretch(New("Ghost", ghostMask)).gameObject, ghost, Image.Type.Sliced);

            var fillMask = Stretch(New("FillMask", inner));
            fillMask.gameObject.AddComponent<RectMask2D>();
            Img(Stretch(New("Fill", fillMask)).gameObject, fill, Image.Type.Sliced);
            var scaleLayer = Img(Stretch(New("Scales", fillMask)).gameObject, scales, Image.Type.Tiled);
            scaleLayer.color = new Color(1f, 1f, 1f, 0.55f);
            var shimmer = Place(New("Shimmer", fillMask), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Mid, Vector2.zero, new Vector2(140f, 34f));
            Img(shimmer.gameObject, shimmerSprite, Image.Type.Simple).color = new Color(1f, 1f, 1f, 0.55f);

            var bubbles = new RectTransform[14];
            for (int i = 0; i < bubbles.Length; i++)
            {
                var b = Place(New("Bubble" + i, fillMask), Vector2.zero, Vector2.zero, Mid, new Vector2(18f + i * 58.5f + (i % 3) * 7f, 0f), new Vector2(7f, 7f));
                Img(b.gameObject, bubble, Image.Type.Simple).color = new Color(1f, 1f, 1f, 0f);
                bubbles[i] = b;
            }

            var tipGlow = Place(New("TipGlow", inner), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Mid, Vector2.zero, new Vector2(36f, 58f));
            Img(tipGlow.gameObject, tip, Image.Type.Simple).color = new Color(1f, 0.85f, 0.9f, 0.9f);

            var flash = Img(Stretch(New("Flash", inner)).gameObject, well, Image.Type.Sliced);
            flash.color = new Color(1f, 1f, 1f, 0f);

            // ---- khung vàng phủ trên cùng
            var frame = Img(Stretch(New("Frame", bar)).gameObject, frameRing, Image.Type.Sliced);

            // ---- mốc 25 / 50 / 75%: vạch + viên đá vàng
            foreach (float f in new[] { 0.25f, 0.5f, 0.75f })
            {
                float ax = (Inset + (BarW - 2f * Inset) * f) / BarW;
                var notch = Place(New("Notch", bar), new Vector2(ax, 0.5f), new Vector2(ax, 0.5f), Mid, Vector2.zero, new Vector2(2f, BarH - 8f));
                Img(notch.gameObject, white, Image.Type.Simple).color = new Color(1f, 0.9f, 0.6f, 0.8f);
                var stud = Place(New("Stud", bar), new Vector2(ax, 1f), new Vector2(ax, 1f), Mid, new Vector2(0f, 1f), new Vector2(15f, 15f));
                Img(stud.gameObject, diamond, Image.Type.Simple);
            }

            // ---- phần trăm giữa thanh
            var pctShadow = Label(Place(New("PercentShadow", inner), Vector2.zero, Vector2.one, Mid, new Vector2(0f, -2f), Vector2.zero),
                font, "100%", 22f, new Color(0.23f, 0f, 0.03f, 0.95f), TextAlignmentOptions.Center);
            var pct = Label(Stretch(New("Percent", inner)), font, "100%", 22f, Color.white, TextAlignmentOptions.Center);

            // ---- vương miện, tên, hoa văn hai bên
            Img(Place(New("Crown", panel), Top, Top, new Vector2(0.5f, 1f), new Vector2(0f, 12f), new Vector2(130f, 60f)).gameObject, crown, Image.Type.Simple);
            var nameShadow = Label(Place(New("NameShadow", panel), Top, Top, Mid, new Vector2(0f, -72f), new Vector2(720f, 46f)),
                font, "NỮ VƯƠNG HẢI TRIỀU", 31f, new Color(0.23f, 0.145f, 0.02f, 0.95f), TextAlignmentOptions.Center);
            var nameLabel = Label(Place(New("Name", panel), Top, Top, Mid, new Vector2(0f, -70f), new Vector2(720f, 46f)),
                font, "NỮ VƯƠNG HẢI TRIỀU", 31f, Color.white, TextAlignmentOptions.Center);
            nameLabel.enableVertexGradient = true;
            nameLabel.colorGradient = new VertexGradient(new Color(1f, 0.96f, 0.77f), new Color(1f, 0.96f, 0.77f), new Color(0.82f, 0.56f, 0.1f), new Color(0.82f, 0.56f, 0.1f));
            foreach (var t in new[] { nameLabel, nameShadow }) t.characterSpacing = 6f;
            foreach (float side in new[] { -1f, 1f })
            {
                var fl = Place(New(side < 0 ? "FlourishL" : "FlourishR", panel), Top, Top, Mid, new Vector2(side * 330f, -69f), new Vector2(230f, 26f));
                Img(fl.gameObject, flourish, Image.Type.Simple);
                if (side > 0) fl.localScale = new Vector3(-1f, 1f, 1f);
                var w = Place(New(side < 0 ? "WingL" : "WingR", panel), Top, Top, Mid, new Vector2(side * 420f, -118f), new Vector2(96f, 88f));
                Img(w.gameObject, wing, Image.Type.Simple);
                if (side > 0) w.localScale = new Vector3(-1f, 1f, 1f);
            }

            // ---- huy hiệu pha
            var badge = Place(New("PhaseBadge", panel), Top, Top, Mid, new Vector2(433f, -117f), new Vector2(74f, 74f));
            Img(badge.gameObject, medal, Image.Type.Simple);
            var phaseText = Label(Place(New("PhaseText", badge), Mid, Mid, Mid, new Vector2(0f, 17f), new Vector2(70f, 16f)),
                font, "PHA", 12f, new Color(1f, 0.85f, 0.47f), TextAlignmentOptions.Center);
            phaseText.characterSpacing = 4f;
            var numeral = Label(Place(New("PhaseNumeral", badge), Mid, Mid, Mid, new Vector2(0f, -7f), new Vector2(70f, 40f)),
                font, "I", 32f, new Color(1f, 0.95f, 0.75f), TextAlignmentOptions.Center);

            // ---- nối vào script
            var so = new SerializedObject(hud);
            void Set(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
            Set("group", group);
            Set("panel", panel);
            Set("barInner", inner);
            Set("frame", frame);
            Set("glow", glowImage);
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
        }

        // ---------------------------------------------------------------- tiện ích UI
        private static readonly Vector2 Top = new Vector2(0.5f, 1f), Mid = new Vector2(0.5f, 0.5f);

        internal static RectTransform New(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        internal static RectTransform Place(RectTransform rect, Vector2 min, Vector2 max, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        internal static RectTransform Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static RectTransform Inset_(RectTransform rect, float inset)
        {
            Stretch(rect);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            return rect;
        }

        internal static Image Img(GameObject go, Sprite sprite, Image.Type type)
        {
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.type = type;
            image.raycastTarget = false;
            return image;
        }

        internal static TMP_Text Label(RectTransform rect, TMP_FontAsset font, string text, float size, Color color, TextAlignmentOptions alignment)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }

        // ---------------------------------------------------------------- vẽ ảnh bằng code
        // Bộ vẽ nhỏ: khử răng cưa bằng lấy mẫu 3x3, gốc toạ độ ở góc dưới trái (y hướng lên).
        private sealed class Raster
        {
            public readonly int W, H;
            private readonly Color[] px;

            public Raster(int w, int h) { W = w; H = h; px = new Color[w * h]; }

            public void Blend(int x, int y, Color src)
            {
                Color dst = px[y * W + x];
                float a = src.a + dst.a * (1f - src.a);
                if (a <= 0f) return;
                px[y * W + x] = new Color(
                    (src.r * src.a + dst.r * dst.a * (1f - src.a)) / a,
                    (src.g * src.a + dst.g * dst.a * (1f - src.a)) / a,
                    (src.b * src.a + dst.b * dst.a * (1f - src.a)) / a, a);
            }

            public void Fill(Func<Vector2, bool> inside, Func<Vector2, Color> paint, int x0, int y0, int x1, int y1)
            {
                x0 = Mathf.Max(0, x0); y0 = Mathf.Max(0, y0); x1 = Mathf.Min(W, x1); y1 = Mathf.Min(H, y1);
                for (int y = y0; y < y1; y++)
                    for (int x = x0; x < x1; x++)
                    {
                        int hits = 0;
                        for (int sy = 0; sy < 3; sy++)
                            for (int sx = 0; sx < 3; sx++)
                                if (inside(new Vector2(x + (sx + 0.5f) / 3f, y + (sy + 0.5f) / 3f))) hits++;
                        if (hits == 0) continue;
                        Color c = paint(new Vector2(x + 0.5f, y + 0.5f));
                        c.a *= hits / 9f;
                        Blend(x, y, c);
                    }
            }

            public void Poly(Vector2[] pts, Func<Vector2, Color> paint)
            {
                Bounds(pts, 1f, out int x0, out int y0, out int x1, out int y1);
                Fill(p => InPoly(p, pts), paint, x0, y0, x1, y1);
            }

            public void Stroke(Vector2[] pts, float width, Func<Vector2, Color> paint, bool closed)
            {
                Bounds(pts, width, out int x0, out int y0, out int x1, out int y1);
                float r = width * 0.5f;
                Fill(p => DistPoly(p, pts, closed) <= r, paint, x0, y0, x1, y1);
            }

            public void Circle(Vector2 c, float r, Func<Vector2, Color> paint)
                => Fill(p => (p - c).sqrMagnitude <= r * r, paint, Mathf.FloorToInt(c.x - r - 1), Mathf.FloorToInt(c.y - r - 1), Mathf.CeilToInt(c.x + r + 1), Mathf.CeilToInt(c.y + r + 1));

            public Texture2D ToTexture()
            {
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
                tex.SetPixels(px);
                return tex;
            }

            private void Bounds(Vector2[] pts, float pad, out int x0, out int y0, out int x1, out int y1)
            {
                float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
                foreach (var p in pts)
                {
                    minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                    minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
                }
                x0 = Mathf.FloorToInt(minX - pad - 1); y0 = Mathf.FloorToInt(minY - pad - 1);
                x1 = Mathf.CeilToInt(maxX + pad + 1); y1 = Mathf.CeilToInt(maxY + pad + 1);
            }
        }

        private static bool InPoly(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[i], b = poly[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        private static float DistPoly(Vector2 p, Vector2[] pts, bool closed)
        {
            float best = float.MaxValue;
            int count = closed ? pts.Length : pts.Length - 1;
            for (int i = 0; i < count; i++)
            {
                Vector2 a = pts[i], b = pts[(i + 1) % pts.Length];
                Vector2 ab = b - a;
                float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        private static void Cubic(List<Vector2> list, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, int n = 14)
        {
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n, u = 1f - t;
                list.Add(u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3);
            }
        }

        private static void Quad(List<Vector2> list, Vector2 p0, Vector2 p1, Vector2 p2, int n = 10)
        {
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n, u = 1f - t;
                list.Add(u * u * p0 + 2f * u * t * p1 + t * t * p2);
            }
        }

        // Sắc vàng theo chiều dọc: u = 1 đỉnh .. 0 đáy.
        private static Color GoldV(float u) =>
            u > 0.5f ? Color.Lerp(new Color(0.89f, 0.66f, 0.23f), new Color(1f, 0.95f, 0.69f), (u - 0.5f) * 2f)
                     : Color.Lerp(new Color(0.54f, 0.35f, 0.07f), new Color(0.89f, 0.66f, 0.23f), u * 2f);

        private static Color Pearl(Vector2 p, Vector2 c, float r)
        {
            float d = Mathf.Clamp01((p - (c + new Vector2(-r * 0.3f, r * 0.3f))).magnitude / (r * 1.4f));
            return Color.Lerp(Color.white, new Color(0.62f, 0.85f, 1f), d);
        }

        private static float SdfRoundRect(float px, float py, float w, float h, float r)
        {
            float cx = Mathf.Abs(px - w * 0.5f) - (w * 0.5f - r);
            float cy = Mathf.Abs(py - h * 0.5f) - (h * 0.5f - r);
            float ox = Mathf.Max(cx, 0f), oy = Mathf.Max(cy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(cx, cy), 0f) - r;
        }

        // ---- vương miện 260x120 (toạ độ gốc 130x60, hướng y xuống)
        private static Texture2D DrawCrown()
        {
            var r = new Raster(260, 120);
            Vector2 S(float x, float y) => new Vector2(x * 2f, (60f - y) * 2f);
            var body = new[] { S(20, 50), S(12, 14), S(38, 32), S(65, 4), S(92, 32), S(118, 14), S(110, 50) };
            r.Poly(body, p => GoldV(p.y / 120f));
            r.Stroke(body, 5f, p => Dark, true);

            Vector2 bandC = S(65, 51);
            r.Fill(p => SdfRoundRect(p.x - (bandC.x - 94f), p.y - (bandC.y - 10f), 188f, 20f, 8f) <= 0f, p => GoldV(p.y / 120f), 30, 0, 230, 40);
            r.Fill(p => { float d = SdfRoundRect(p.x - (bandC.x - 94f), p.y - (bandC.y - 10f), 188f, 20f, 8f); return d <= 0f && d > -3f; }, p => Dark, 30, 0, 230, 40);

            var ruby = new[] { S(65, 18), S(70, 34), S(65, 44), S(60, 34) };
            r.Poly(ruby, p => Color.Lerp(new Color(0.55f, 0.05f, 0.1f), new Color(1f, 0.3f, 0.35f), p.y / 120f));
            r.Stroke(ruby, 3f, p => Dark, true);

            foreach (var (c, rad) in new[] { (S(65, 4), 9f), (S(12, 14), 8f), (S(118, 14), 8f) })
            {
                r.Circle(c, rad + 2f, p => Dark);
                r.Circle(c, rad, p => Pearl(p, c, rad));
            }
            foreach (var c in new[] { S(38, 30), S(92, 30) }) r.Circle(c, 6f, p => Pearl(p, c, 6f));
            r.Circle(S(40, 51), 5f, p => new Color(0.48f, 0.84f, 1f));
            r.Circle(S(65, 51), 5f, p => new Color(1f, 0.56f, 0.63f));
            r.Circle(S(90, 51), 5f, p => new Color(0.48f, 0.84f, 1f));
            return r.ToTexture();
        }

        // ---- cánh vàng 192x176 (toạ độ gốc 96x88, hướng y xuống). Cánh trái; cánh phải lật bằng scale X.
        private static Texture2D DrawWing()
        {
            var r = new Raster(192, 176);
            Vector2 S(float x, float y) => new Vector2(x * 2f, (88f - y) * 2f);
            // Năm lá vàng xòe ra như cánh: gốc ở mép phải (chỗ nối vào thanh), mũi hướng sang trái.
            Vector2 root = S(92, 44);
            // (mũi x, mũi y, độ rộng lá) theo thứ tự vẽ: lá nhỏ phía sau trước, lá lớn phía trước sau.
            var blades = new (float tx, float ty, float width)[]
            {
                (16, 30, 9f), (16, 58, 9f),
                (6, 14, 14f), (4, 44, 14f), (6, 74, 14f),
            };
            foreach (var blade in blades)
            {
                Vector2 tip = S(blade.tx, blade.ty);
                Vector2 mid = (root + tip) * 0.5f;
                Vector2 dir = (tip - root).normalized;
                Vector2 normal = new Vector2(-dir.y, dir.x) * blade.width * 2f;
                var leaf = new List<Vector2> { root };
                Quad(leaf, root, mid + normal, tip);
                Quad(leaf, tip, mid - normal, root);
                var pts = leaf.ToArray();
                r.Poly(pts, p => Color.Lerp(new Color(0.55f, 0.35f, 0.07f), new Color(1f, 0.93f, 0.6f), Mathf.Clamp01((p - root).magnitude / (tip - root).magnitude)));
                r.Stroke(new[] { root + dir * 14f, tip - dir * 10f }, 2.4f, p => new Color(1f, 0.98f, 0.82f, 0.8f), false);   // gân lá
                r.Stroke(pts, 4.4f, p => Dark, true);
            }
            r.Circle(root, 17f, p => Dark);
            r.Circle(root, 14f, p => Color.Lerp(new Color(0.55f, 0.05f, 0.1f), new Color(1f, 0.36f, 0.42f), Mathf.Clamp01((p.y - root.y + 14f) / 28f)));
            r.Circle(root + new Vector2(-4f, 5f), 4f, p => new Color(1f, 0.85f, 0.88f, 0.9f));
            r.Circle(S(74, 20), 5f, p => new Color(0.48f, 0.84f, 1f));
            r.Circle(S(74, 68), 5f, p => new Color(0.48f, 0.84f, 1f));
            return r.ToTexture();
        }

        private static Vector2[] CirclePts(Vector2 c, float rad)
        {
            var pts = new Vector2[24];
            for (int i = 0; i < pts.Length; i++)
            {
                float a = i / (float)pts.Length * Mathf.PI * 2f;
                pts[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad;
            }
            return pts;
        }

        // ---- hoa văn hai bên bảng tên 460x52 (toạ độ gốc 230x26): nét vàng mờ dần ra ngoài, kết thúc bằng viên kim cương
        private static Texture2D DrawFlourish()
        {
            var r = new Raster(460, 52);
            Vector2 S(float x, float y) => new Vector2(x * 2f, (26f - y) * 2f);
            Func<Vector2, Color> fade = p => new Color(1f, 0.83f, 0.35f, Mathf.Clamp01(p.x / 460f * 2f));
            var curl = new List<Vector2> { S(0, 13), S(170, 13) };
            Quad(curl, S(170, 13), S(186, 13), S(192, 6));
            Quad(curl, S(192, 6), S(198, 0), S(206, 5));
            Quad(curl, S(206, 5), S(212, 10), S(204, 14));
            Quad(curl, S(204, 14), S(198, 17), S(192, 13));
            r.Stroke(curl.ToArray(), 4.8f, fade, false);
            r.Stroke(new[] { S(0, 18), S(150, 18) }, 2.4f, fade, false);
            var gem = new[] { S(216, 13), S(223, 6), S(230, 13), S(223, 20) };
            r.Poly(gem, p => GoldV(p.y / 52f));
            r.Stroke(gem, 2.6f, p => Dark, true);
            return r.ToTexture();
        }

        // ---- khung vàng nhiều lớp, ruột rỗng (phủ lên thanh máu)
        private static Texture2D DrawFrameRing(int w, int h, float radius, float thick)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dOut = SdfRoundRect(x + 0.5f, y + 0.5f, w, h, radius);
                    float dIn = SdfRoundRect(x + 0.5f - thick, y + 0.5f - thick, w - 2f * thick, h - 2f * thick, radius - thick);
                    float cover = Mathf.Clamp01(0.5f - dOut) * Mathf.Clamp01(dIn + 0.5f);
                    if (cover <= 0f) continue;
                    float u = (float)y / h;
                    Color c = u > 0.72f ? Color.Lerp(new Color(0.89f, 0.69f, 0.26f), new Color(1f, 0.95f, 0.66f), (u - 0.72f) / 0.28f)
                            : u > 0.38f ? Color.Lerp(new Color(0.66f, 0.45f, 0.1f), new Color(0.89f, 0.69f, 0.26f), (u - 0.38f) / 0.34f)
                            : Color.Lerp(new Color(0.42f, 0.26f, 0.04f), new Color(0.66f, 0.45f, 0.1f), u / 0.38f);
                    if (dOut > -1.2f) c = Dark;                                  // viền ngoài tối
                    else if (dIn < 1.4f) c = Color.Lerp(c, new Color(1f, 0.97f, 0.8f), 0.55f);   // vạch sáng sát mép trong
                    c.a = cover;
                    px[y * w + x] = c;
                }
            tex.SetPixels(px);
            return tex;
        }

        // ---- nền tối của thanh, có bóng đổ phía trên
        private static Texture2D DrawWell(int w, int h, float radius)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = SdfRoundRect(x + 0.5f, y + 0.5f, w, h, radius);
                    float u = (float)y / h;
                    Color c = Color.Lerp(new Color(0.09f, 0.1f, 0.24f), new Color(0.02f, 0.024f, 0.1f), u);
                    c.a = Mathf.Clamp01(0.5f - d);
                    px[y * w + x] = c;
                }
            tex.SetPixels(px);
            return tex;
        }

        // ---- thanh "viên thuốc" tô sẵn gradient (đáy -> đỉnh), tùy chọn dải bóng phía trên
        private static Texture2D DrawPill(int w, int h, (float at, Color c)[] stops, bool gloss)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = SdfRoundRect(x + 0.5f, y + 0.5f, w, h, h * 0.5f);
                    float u = (float)y / (h - 1);
                    Color c = stops[stops.Length - 1].c;
                    for (int i = 1; i < stops.Length; i++)
                        if (u <= stops[i].at) { c = Color.Lerp(stops[i - 1].c, stops[i].c, Mathf.InverseLerp(stops[i - 1].at, stops[i].at, u)); break; }
                    if (gloss && u > 0.58f) c = Color.Lerp(c, Color.white, (u - 0.58f) / 0.42f * 0.34f);
                    c.a = Mathf.Clamp01(0.5f - d);
                    px[y * w + x] = c;
                }
            tex.SetPixels(px);
            return tex;
        }

        // ---- vảy cá lát gạch được (40x28)
        private static Texture2D DrawScales()
        {
            const int w = 40, h = 28;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            var centers = new List<Vector2>();
            for (int cx = -20; cx <= 60; cx += 20) { centers.Add(new Vector2(cx, 28f)); centers.Add(new Vector2(cx, 0f)); centers.Add(new Vector2(cx + 10f, 14f)); centers.Add(new Vector2(cx + 10f, 42f)); }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float a = 0f;
                    foreach (var c in centers)
                    {
                        if (y + 0.5f > c.y) continue;                  // chỉ nửa dưới mỗi cung, như vảy xếp lớp
                        float ring = Mathf.Abs(Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) - 10.5f);
                        a = Mathf.Max(a, Mathf.Clamp01(1.6f - ring));
                    }
                    px[y * w + x] = new Color(0.16f, 0f, 0.03f, a * 0.55f);
                }
            tex.SetPixels(px);
            return tex;
        }

        // ---- dải sáng nghiêng chạy ngang
        private static Texture2D DrawShimmer(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float shifted = x - (y - h * 0.5f) * 0.36f;
                    float t = (shifted - w * 0.5f) / (w * 0.28f);
                    px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Exp(-t * t));
                }
            tex.SetPixels(px);
            return tex;
        }

        private static Texture2D DrawTip(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - w * 0.5f) / (w * 0.5f), dy = (y + 0.5f - h * 0.5f) / (h * 0.5f);
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * w + x] = new Color(1f, 1f, 1f, a * a);
                }
            tex.SetPixels(px);
            return tex;
        }

        private static Texture2D DrawBubble(int s)
        {
            var r = new Raster(s, s);
            var c = new Vector2(s * 0.5f, s * 0.5f);
            r.Circle(c, s * 0.46f, p => new Color(1f, 1f, 1f, Mathf.Lerp(0.35f, 1f, (p - c).magnitude / (s * 0.46f))));
            return r.ToTexture();
        }

        // ---- vầng đỏ mờ dần ra ngoài (nhấp nháy khi máu thấp)
        private static Texture2D DrawGlow(int w, int h, float radius)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = SdfRoundRect(x + 0.5f, y + 0.5f, w - 40f, h - 40f, radius) ;
                    d = SdfRoundRect(x + 0.5f - 20f, y + 0.5f - 20f, w - 40f, h - 40f, radius);
                    float a = Mathf.Clamp01(1f - Mathf.Max(d, 0f) / 20f);
                    px[y * w + x] = new Color(1f, 1f, 1f, a * a);
                }
            tex.SetPixels(px);
            return tex;
        }

        // ---- huy hiệu pha: vòng vàng, nền tím
        private static Texture2D DrawMedal(int s)
        {
            var r = new Raster(s, s);
            var c = new Vector2(s * 0.5f, s * 0.5f);
            r.Circle(c, 74f, p => Dark);
            r.Circle(c, 70f, p => GoldV(p.y / s));
            r.Circle(c, 62f, p => Dark);
            r.Circle(c, 58f, p => Color.Lerp(new Color(0.29f, 0.16f, 0.54f), new Color(0.09f, 0.05f, 0.24f), Mathf.Clamp01((p - (c + new Vector2(-18f, 22f))).magnitude / 80f)));
            return r.ToTexture();
        }

        private static Texture2D DrawDiamond(int s)
        {
            var r = new Raster(s, s);
            var pts = new[] { new Vector2(s * 0.5f, s - 2f), new Vector2(s - 2f, s * 0.5f), new Vector2(s * 0.5f, 2f), new Vector2(2f, s * 0.5f) };
            r.Poly(pts, p => GoldV(p.y / s));
            r.Stroke(pts, 4f, p => Dark, true);
            return r.ToTexture();
        }

        private static Texture2D DrawWhite()
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color[16];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels(px);
            return tex;
        }

        private static Sprite Save(Texture2D tex, string name, Vector4 border, bool repeat = false)
        {
            string path = $"{ArtDir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spriteBorder = border;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
