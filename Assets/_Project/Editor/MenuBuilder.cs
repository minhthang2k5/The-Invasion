using System.Collections.Generic;
using System.IO;
using System.Linq;
using Invasion.Audio;
using Invasion.Core;
using Invasion.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Invasion.EditorTools
{
    /// <summary>
    /// B5 (UI-MENU-01, UI-PAUSE-01, UI-SET-01): menu chính, menu tạm dừng, cài đặt, điều khiển, hộp xác nhận.
    /// - Prefabs/UI/MainMenu.prefab + scene MainMenu (nền biển Base1 phía sau).
    /// - Prefabs/UI/PauseMenu.prefab (đặt vào _Sandbox_B; A thêm vào Base1).
    /// - Kênh âm lượng: AudioChannelVolume (Hiệu ứng) trên Player và cá đỏ; UITextScaler trên các HUD chữ.
    /// - Build Profiles: MainMenu đầu tiên, rồi Base1 và các sandbox.
    /// </summary>
    public static class MenuBuilder
    {
        public const string MainMenuPrefabPath = "Assets/_Project/Prefabs/UI/MainMenu.prefab";
        public const string PausePrefabPath = "Assets/_Project/Prefabs/UI/PauseMenu.prefab";
        private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string SandboxPath = "Assets/_Project/Scenes/_Sandbox_B.unity";
        private const string BackgroundPrefabPath = "Assets/_Project/Prefabs/Environment/Background_Base1.prefab";
        private const string FontPath = "Assets/_Project/Fonts/VietnameseUI SDF.asset";
        private const string UiArt = "Assets/_Project/Art/UI";

        private static readonly string[] BuildScenes =
        {
            "Assets/_Project/Scenes/MainMenu.unity",
            "Assets/_Project/Scenes/Base1.unity",
            "Assets/_Project/Scenes/_Sandbox_A.unity",
            "Assets/_Project/Scenes/_Sandbox_B.unity",
        };

        private static readonly string[] SfxPrefabs =
        {
            "Assets/_Project/Prefabs/Player.prefab",
            "Assets/_Project/Prefabs/Enemies/FishRed.prefab",
        };

        private static readonly Color Accent = new Color(0.55f, 0.86f, 0.95f);
        private static readonly Color Muted = new Color(0.62f, 0.7f, 0.8f);
        private static readonly Color Gold = new Color(1f, 0.85f, 0.35f);
        private static readonly Color Warn = new Color(1f, 0.62f, 0.35f);

        private static TMP_FontAsset font;
        private static Sprite panelSprite, buttonSprite, buttonSelected, knobSprite, glowSprite;
        private static Sprite bubbleSprite, raySprite, vignetteSprite, shadeSprite, dividerSprite;
        private const string PlayerIdleArt = "Assets/_Project/Art/Characters/PlayerBasicSuit/player_basic_idle_{0:00}.png";
        private const string FishSwimArt = "Assets/_Project/Art/Enemies/FishRed/fish_red_swim_{0:00}.png";

        [MenuItem("Invasion/B/6. Dựng menu chính + tạm dừng + cài đặt")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
            BuildMainMenuScene();
            UpdateBuildScenes();
            if (File.Exists(SandboxPath))
            {
                var scene = EditorSceneManager.OpenScene(SandboxPath);
                PopulateSandbox();
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("[MenuBuilder] Xong. Mở MainMenu và bấm Play; trong _Sandbox_B bấm Esc để thấy menu tạm dừng.");
        }

        public static void Build()
        {
            LoadArt();
            BuildPausePrefab();
            BuildMainMenuPrefab();
            AddAudioChannels();
            AddTextScaler(NoticeHudBuilder.PrefabPath);
            AddTextScaler(ProgressionBuilder.HudPrefabPath);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Đặt PauseMenu vào scene đang mở nếu chưa có. InventoryBuilder.PopulateSandbox gọi.</summary>
        public static void PopulateSandbox()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PausePrefabPath);
            if (prefab != null && Object.FindAnyObjectByType<PauseMenu>() == null)
                PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene());
        }

        // ---------------------------------------------------------------- scene + build

        private static void BuildMainMenuScene()
        {
            var scene = File.Exists(MainMenuScenePath)
                ? EditorSceneManager.OpenScene(MainMenuScenePath)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Dựng lại từ đầu: scene này chỉ chứa menu.
            foreach (var go in scene.GetRootGameObjects()) Object.DestroyImmediate(go);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.08f, 0.15f);
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<MenuCameraDrift>(); // camera trôi chậm → nền parallax lệch nhau
            var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 0.75f; // tối hơn một chút để đèn mũ thợ lặn nổi lên

            var bg = AssetDatabase.LoadAssetAtPath<GameObject>(BackgroundPrefabPath);
            if (bg != null) PrefabUtility.InstantiatePrefab(bg, scene);
            BuildMenuScenery();
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MainMenuPrefabPath), scene);
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static void UpdateBuildScenes()
        {
            var current = EditorBuildSettings.scenes.ToList();
            var result = new List<EditorBuildSettingsScene>();
            foreach (var path in BuildScenes)
            {
                if (!File.Exists(path)) continue;
                var existing = current.Find(s => s.path == path);
                result.Add(existing ?? new EditorBuildSettingsScene(path, true));
            }
            foreach (var s in current)
                if (!result.Any(r => r.path == s.path)) result.Add(s); // giữ scene người khác đã thêm
            result[0].enabled = true; // MainMenu chạy đầu tiên
            EditorBuildSettings.scenes = result.ToArray();
        }

        // ---------------------------------------------------------------- prefab đã có: âm lượng, cỡ chữ

        private static void AddAudioChannels()
        {
            foreach (var path in SfxPrefabs)
            {
                if (!File.Exists(path)) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (root.GetComponent<AudioChannelVolume>() != null) continue;
                    root.AddComponent<AudioChannelVolume>(); // mặc định kênh Hiệu ứng
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private static void AddTextScaler(string path)
        {
            if (!File.Exists(path)) return;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.GetComponent<UITextScaler>() != null) return;
                root.AddComponent<UITextScaler>();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---------------------------------------------------------------- menu chính

        private static void BuildMainMenuPrefab()
        {
            var canvas = NewCanvas("MainMenu", 10);
            var menu = canvas.AddComponent<MainMenu>();

            // Lớp trang trí (không nhận chuột): tia sáng, viền tối, dải tối bên trái sau chữ.
            var decor = Stretch(New("Decor", canvas.transform));
            var rays = new List<Image>();
            foreach (var (x, angle, width) in new[] { (820f, -14f, 300f), (1180f, -6f, 420f), (1560f, 4f, 340f), (1840f, 11f, 260f) })
            {
                var ray = InventoryBuilder.Place(new GameObject("Ray", typeof(RectTransform)), decor, new Vector2(x, -60f), new Vector2(width, 1200f));
                ray.pivot = new Vector2(0.5f, 1f);
                ray.anchoredPosition = new Vector2(x, 60f);
                ray.localRotation = Quaternion.Euler(0f, 0f, angle);
                rays.Add(DecorImage(ray.gameObject, raySprite, new Color(0.7f, 0.92f, 1f, 0.12f)));
            }
            var shade = InventoryBuilder.Place(new GameObject("ShadeLeft", typeof(RectTransform)), decor, Vector2.zero, new Vector2(1250f, 0f));
            shade.anchorMin = new Vector2(0f, 0f);
            shade.anchorMax = new Vector2(0f, 1f);
            shade.offsetMin = Vector2.zero;
            shade.offsetMax = new Vector2(1250f, 0f);
            DecorImage(shade.gameObject, shadeSprite, new Color(1f, 1f, 1f, 0.8f));
            DecorImage(Stretch(New("Vignette", decor)).gameObject, vignetteSprite, new Color(1f, 1f, 1f, 0.85f));

            var main = Stretch(New("MainPanel", canvas.transform));
            var glow = DecorImage(InventoryBuilder.Place(new GameObject("TitleGlow", typeof(RectTransform)), main,
                new Vector2(40f, 90f), new Vector2(980f, 300f)).gameObject, glowSprite, new Color(Accent.r, Accent.g, Accent.b, 0.2f));
            var title = InventoryBuilder.Label(main, "Title", font, "THE INVASION", new Vector2(160f, 170f), new Vector2(1200f, 120f), 104f, Color.white);
            title.characterSpacing = 6f;
            var subtitle = InventoryBuilder.Label(main, "Subtitle", font, "Phiêu lưu hành động dưới đáy biển", new Vector2(166f, 290f),
                new Vector2(1200f, 44f), 32f, Accent);
            var divider = InventoryBuilder.Place(new GameObject("Divider", typeof(RectTransform)), main, new Vector2(166f, 346f), new Vector2(620f, 8f));
            DecorImage(divider.gameObject, dividerSprite, new Color(Accent.r, Accent.g, Accent.b, 0.9f));
            InventoryBuilder.Label(main, "Version", font, "Bản thử nghiệm", new Vector2(1500f, 1020f), new Vector2(380f, 34f), 20f,
                new Color(Muted.r, Muted.g, Muted.b, 0.7f), TextAlignmentOptions.Right).fontStyle = FontStyles.Normal;

            var column = Column(main, new Vector2(160f, 400f), new Vector2(440f, 520f));
            var continueButton = MenuButton(column, "Continue", "Tiếp tục");
            var newGame = MenuButton(column, "NewGame", "Chơi mới");
            var settingsButton = MenuButton(column, "Settings", "Cài đặt");
            var controlsButton = MenuButton(column, "Controls", "Điều khiển");
            var creditsButton = MenuButton(column, "Credits", "Danh đề");
            var quit = MenuButton(column, "Quit", "Thoát");
            var status = InventoryBuilder.Label(main, "Status", font, "", new Vector2(160f, 940f), new Vector2(1400f, 40f), 24f, Warn);
            status.fontStyle = FontStyles.Normal;
            var hint = InventoryBuilder.Label(main, "Hint", font, "Chuột, phím mũi tên hoặc tay cầm để chọn  ·  Enter để xác nhận  ·  Esc để quay lại",
                new Vector2(160f, 1000f), new Vector2(1300f, 34f), 20f, Muted);
            hint.fontStyle = FontStyles.Normal;

            var lights = canvas.AddComponent<MenuLightRays>();
            var ls = new SerializedObject(lights);
            var rayList = ls.FindProperty("rays");
            rayList.arraySize = rays.Count;
            for (int i = 0; i < rays.Count; i++) rayList.GetArrayElementAtIndex(i).objectReferenceValue = rays[i];
            ls.FindProperty("titleGlow").objectReferenceValue = glow;
            ls.ApplyModifiedPropertiesWithoutUndo();

            // Hiện dần lần lượt: tiêu đề → nút → chữ dưới.
            var intro = main.gameObject.AddComponent<MenuIntro>();
            var introItems = new List<RectTransform> { title.rectTransform, subtitle.rectTransform, divider };
            foreach (Transform b in column) introItems.Add((RectTransform)b);
            introItems.Add(status.rectTransform);
            introItems.Add(hint.rectTransform);
            var isx = new SerializedObject(intro);
            var itemList = isx.FindProperty("items");
            itemList.arraySize = introItems.Count;
            for (int i = 0; i < introItems.Count; i++) itemList.GetArrayElementAtIndex(i).objectReferenceValue = introItems[i];
            isx.ApplyModifiedPropertiesWithoutUndo();

            var settings = BuildSettings(canvas.transform);
            var controls = BuildInfo(canvas.transform, "Controls", "ĐIỀU KHIỂN", ControlsText(), 30f);
            var credits = BuildInfo(canvas.transform, "Credits", "DANH ĐỀ", CreditsText(), 28f);
            var confirm = BuildConfirm(canvas.transform);

            var so = new SerializedObject(menu);
            void Set(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
            Set("mainPanel", main.gameObject);
            Set("newGameButton", newGame);
            Set("continueButton", continueButton);
            Set("settingsButton", settingsButton);
            Set("controlsButton", controlsButton);
            Set("creditsButton", creditsButton);
            Set("quitButton", quit);
            Set("statusText", status);
            Set("settings", settings);
            Set("controls", controls);
            Set("credits", credits);
            Set("confirm", confirm);
            so.ApplyModifiedPropertiesWithoutUndo();
            canvas.AddComponent<UITextScaler>();
            SavePrefab(canvas, MainMenuPrefabPath);
        }

        // ---------------------------------------------------------------- menu tạm dừng

        private static void BuildPausePrefab()
        {
            var canvas = NewCanvas("PauseMenu", 55); // trên hành trang (50), dưới thông báo (60)
            var pause = canvas.AddComponent<PauseMenu>();

            var root = Stretch(New("Root", canvas.transform));
            var dim = Stretch(New("Dim", root)).gameObject.AddComponent<Image>();
            dim.color = new Color(0.01f, 0.04f, 0.08f, 0.75f);

            var main = Centered(New("MainPanel", root), new Vector2(600f, 690f));
            InventoryBuilder.Sliced(main.gameObject.AddComponent<Image>(), panelSprite);
            InventoryBuilder.Label(main, "Title", font, "TẠM DỪNG", new Vector2(0f, 40f), new Vector2(600f, 60f), 48f, Color.white,
                TextAlignmentOptions.Center);
            var column = Column(main, new Vector2(80f, 130f), new Vector2(440f, 440f));
            var resume = MenuButton(column, "Resume", "Tiếp tục");
            var inventory = MenuButton(column, "Inventory", "Hành trang & mục tiêu");
            var controlsButton = MenuButton(column, "Controls", "Điều khiển");
            var settingsButton = MenuButton(column, "Settings", "Cài đặt");
            var mainMenu = MenuButton(column, "MainMenu", "Về menu chính");
            InventoryBuilder.Label(main, "Hint", font, "Esc: tiếp tục chơi", new Vector2(0f, 616f), new Vector2(600f, 34f), 20f, Muted,
                TextAlignmentOptions.Center).fontStyle = FontStyles.Normal;

            var settings = BuildSettings(root);
            var controls = BuildInfo(root, "Controls", "ĐIỀU KHIỂN", ControlsText(), 30f);
            var confirm = BuildConfirm(root);

            var so = new SerializedObject(pause);
            void Set(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
            Set("root", root.gameObject);
            Set("mainPanel", main.gameObject);
            Set("resumeButton", resume);
            Set("inventoryButton", inventory);
            Set("controlsButton", controlsButton);
            Set("settingsButton", settingsButton);
            Set("mainMenuButton", mainMenu);
            Set("settings", settings);
            Set("controls", controls);
            Set("confirm", confirm);
            so.ApplyModifiedPropertiesWithoutUndo();
            canvas.AddComponent<UITextScaler>();
            root.gameObject.SetActive(false);
            SavePrefab(canvas, PausePrefabPath);
        }

        // ---------------------------------------------------------------- màn con dùng chung

        private static SettingsScreen BuildSettings(Transform parent)
        {
            var holder = Stretch(New("Settings", parent));
            var screen = holder.gameObject.AddComponent<SettingsScreen>();
            var root = Stretch(New("Root", holder));
            var dim = Stretch(New("Dim", root)).gameObject.AddComponent<Image>();
            dim.color = new Color(0.01f, 0.04f, 0.08f, 0.6f);
            var panel = Centered(New("Panel", root), new Vector2(1040f, 800f));
            InventoryBuilder.Sliced(panel.gameObject.AddComponent<Image>(), panelSprite);
            InventoryBuilder.Label(panel, "Title", font, "CÀI ĐẶT", new Vector2(56f, 40f), new Vector2(600f, 60f), 44f, Color.white);

            (Slider, TMP_Text) VolumeRow(string name, string label, float y)
            {
                InventoryBuilder.Label(panel, name + "Label", font, label, new Vector2(56f, y), new Vector2(320f, 60f), 28f, Color.white);
                var slider = BuildSlider(panel, name, new Vector2(380f, y + 17f), new Vector2(470f, 26f));
                var value = InventoryBuilder.Label(panel, name + "Value", font, "100%", new Vector2(870f, y), new Vector2(110f, 60f), 28f,
                    Gold, TextAlignmentOptions.Right);
                return (slider, value);
            }

            var master = VolumeRow("Master", "Âm lượng tổng", 130f);
            var music = VolumeRow("Music", "Nhạc", 215f);
            var sfx = VolumeRow("Sfx", "Hiệu ứng", 300f);
            var voice = VolumeRow("Voice", "Lồng tiếng", 385f);

            InventoryBuilder.Label(panel, "TextSizeLabel", font, "Cỡ chữ", new Vector2(56f, 480f), new Vector2(320f, 64f), 28f, Color.white);
            var textSize = OptionButton(panel, "TextSize", new Vector2(380f, 480f), out var textSizeLabel);
            InventoryBuilder.Label(panel, "ShakeLabel", font, "Rung màn hình", new Vector2(56f, 570f), new Vector2(320f, 64f), 28f, Color.white);
            var shake = OptionButton(panel, "Shake", new Vector2(380f, 570f), out var shakeLabel);

            var defaults = PlainButton(panel, "Defaults", "Mặc định", new Vector2(56f, 690f), new Vector2(280f, 68f));
            var back = PlainButton(panel, "Back", "Xong", new Vector2(704f, 690f), new Vector2(280f, 68f));

            var so = new SerializedObject(screen);
            void Set(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
            Set("root", root.gameObject);
            Set("masterSlider", master.Item1);
            Set("musicSlider", music.Item1);
            Set("sfxSlider", sfx.Item1);
            Set("voiceSlider", voice.Item1);
            Set("masterValue", master.Item2);
            Set("musicValue", music.Item2);
            Set("sfxValue", sfx.Item2);
            Set("voiceValue", voice.Item2);
            Set("textSizeButton", textSize);
            Set("textSizeLabel", textSizeLabel);
            Set("shakeButton", shake);
            Set("shakeLabel", shakeLabel);
            Set("defaultsButton", defaults);
            Set("backButton", back);
            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return screen;
        }

        private static InfoPanel BuildInfo(Transform parent, string name, string title, string body, float bodySize)
        {
            var holder = Stretch(New(name, parent));
            var info = holder.gameObject.AddComponent<InfoPanel>();
            var root = Stretch(New("Root", holder));
            var dim = Stretch(New("Dim", root)).gameObject.AddComponent<Image>();
            dim.color = new Color(0.01f, 0.04f, 0.08f, 0.6f);
            // Rộng 1240 để dòng mô tả dài nhất (phím E) nằm trên một dòng; nội dung lề trái/phải đều 80.
            const float width = 1240f, height = 760f, margin = 80f;
            var panel = Centered(New("Panel", root), new Vector2(width, height));
            InventoryBuilder.Sliced(panel.gameObject.AddComponent<Image>(), panelSprite);
            InventoryBuilder.Label(panel, "Title", font, title, new Vector2(margin, 44f), new Vector2(width - 2f * margin, 60f), 44f, Color.white);
            var text = InventoryBuilder.Label(panel, "Body", font, body, new Vector2(margin, 136f),
                new Vector2(width - 2f * margin, height - 136f - 150f), bodySize,
                new Color(0.88f, 0.92f, 0.96f), TextAlignmentOptions.TopLeft);
            text.fontStyle = FontStyles.Normal;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.lineSpacing = 12f;
            var back = PlainButton(panel, "Back", "Quay lại", new Vector2((width - 280f) * 0.5f, height - 112f), new Vector2(280f, 68f));

            var so = new SerializedObject(info);
            so.FindProperty("root").objectReferenceValue = root.gameObject;
            so.FindProperty("backButton").objectReferenceValue = back;
            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return info;
        }

        private static ConfirmDialog BuildConfirm(Transform parent)
        {
            var holder = Stretch(New("Confirm", parent));
            var dialog = holder.gameObject.AddComponent<ConfirmDialog>();
            var root = Stretch(New("Root", holder));
            var dim = Stretch(New("Dim", root)).gameObject.AddComponent<Image>();
            dim.color = new Color(0.01f, 0.03f, 0.06f, 0.8f);
            var panel = Centered(New("Panel", root), new Vector2(880f, 400f));
            InventoryBuilder.Sliced(panel.gameObject.AddComponent<Image>(), panelSprite);
            var title = InventoryBuilder.Label(panel, "Title", font, "Chắc chắn?", new Vector2(0f, 40f), new Vector2(880f, 56f), 40f,
                Color.white, TextAlignmentOptions.Center);
            var message = InventoryBuilder.Label(panel, "Message", font, "", new Vector2(70f, 120f), new Vector2(740f, 120f), 26f,
                new Color(0.88f, 0.92f, 0.96f), TextAlignmentOptions.Top);
            message.fontStyle = FontStyles.Normal;
            message.textWrappingMode = TextWrappingModes.Normal;
            var cancel = PlainButton(panel, "Cancel", "Hủy", new Vector2(130f, 286f), new Vector2(280f, 68f));
            var ok = PlainButton(panel, "Confirm", "Đồng ý", new Vector2(470f, 286f), new Vector2(280f, 68f));

            var so = new SerializedObject(dialog);
            void Set(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
            Set("root", root.gameObject);
            Set("titleText", title);
            Set("messageText", message);
            Set("confirmButton", ok);
            Set("confirmLabel", ok.GetComponentInChildren<TMP_Text>());
            Set("cancelButton", cancel);
            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return dialog;
        }

        private static string ControlsText()
        {
            string key = "#" + ColorUtility.ToHtmlStringRGB(Accent);
            // <indent> (không phải <pos>): dòng mô tả dài xuống dòng vẫn thẳng cột bên phải, không chèn vào cột phím.
            string Row(string k, string what) => $"<color={key}><b>{k}</b></color><indent=30%>{what}</indent>\n";
            return Row("W A S D", "Bơi")
                   + Row("Chuột", "Ngắm")
                   + Row("Chuột trái", "Bắn")
                   + Row("Chuột phải", "Đâm dao")
                   + Row("R", "Nạp đạn")
                   + Row("Q", "Kỹ năng súng")
                   + Row("Space", "Lướt nhanh (dash) – bất tử khi đang lướt")
                   + Row("E", "Tương tác: mở rương, nhặt đồ, điểm oxy, cửa")
                   + Row("Tab", "Hành trang, kỹ năng, mục tiêu")
                   + Row("Esc", "Tạm dừng");
        }

        private static string CreditsText() =>
            "<b>THE INVASION</b>\n" +
            "Game phiêu lưu hành động 2D dưới đáy biển.\n\n" +
            "Nhóm phát triển: 2 thành viên.\n" +
            "Công cụ: Unity 6, URP 2D, Input System, TextMeshPro.\n\n" +
            "<color=#9EB3CC>Danh đề đầy đủ và ghi công tài sản (theo Docs/SoAsset.md) sẽ có ở bản hoàn thiện.</color>";

        // ---------------------------------------------------------------- phần tử

        private static void LoadArt()
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiArt}/Inventory/inv_panel.png");
            buttonSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiArt}/Inventory/inv_slot.png");
            buttonSelected = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiArt}/Inventory/inv_slot_selected.png");
            knobSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiArt}/Notice/notice_circle.png");
            glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiArt}/Inventory/inv_glow.png");
            if (panelSprite == null || knobSprite == null)
                Debug.LogWarning("[MenuBuilder] Thiếu ảnh Art/UI – chạy Invasion/B/3 trước.");
            bubbleSprite = ImportMenuSprite("menu_bubble", 256);
            raySprite = ImportMenuSprite("menu_ray", 100);
            vignetteSprite = ImportMenuSprite("menu_vignette", 100);
            shadeSprite = ImportMenuSprite("menu_shade", 100);
            dividerSprite = ImportMenuSprite("menu_divider", 100);
        }

        /// <summary>Ảnh do Docs/ArtPreview/gen_menu.py sinh ra (Art/UI/Menu).</summary>
        private static Sprite ImportMenuSprite(string name, float pixelsPerUnit)
        {
            string path = $"{UiArt}/Menu/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                Debug.LogWarning($"[MenuBuilder] Không thấy {path} – chạy python Docs/ArtPreview/gen_menu.py trước.");
                return null;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Image DecorImage(GameObject go, Sprite sprite, Color color)
        {
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // ---------------------------------------------------------------- cảnh sau menu (world space)

        /// <summary>Thợ lặn bồng bềnh bên phải có đèn mũ, bong bóng từ bình khí, bóng cá bơi xa.</summary>
        private static void BuildMenuScenery()
        {
            var root = new GameObject("MenuScenery").transform;

            var idle = LoadFrames(PlayerIdleArt);
            if (idle.Length > 0)
            {
                var diver = new GameObject("Diver").transform;
                diver.SetParent(root, false);
                diver.position = new Vector3(4.4f, -0.6f, 0f);
                diver.localScale = new Vector3(1.25f, 1.25f, 1f);
                var body = new GameObject("Body").AddComponent<SpriteRenderer>();
                body.transform.SetParent(diver, false);
                body.sprite = idle[0];
                body.flipX = true; // nhìn về phía tiêu đề
                body.sortingOrder = 10;
                var floating = diver.gameObject.AddComponent<MenuFloat>();
                var fs = new SerializedObject(floating);
                fs.FindProperty("target").objectReferenceValue = body;
                var frames = fs.FindProperty("frames");
                frames.arraySize = idle.Length;
                for (int i = 0; i < idle.Length; i++) frames.GetArrayElementAtIndex(i).objectReferenceValue = idle[i];
                fs.ApplyModifiedPropertiesWithoutUndo();

                var lamp = new GameObject("HelmetLamp").AddComponent<Light2D>();
                lamp.transform.SetParent(diver, false);
                lamp.transform.localPosition = new Vector3(-0.3f, 0.5f, 0f);
                lamp.lightType = Light2D.LightType.Point;
                lamp.color = new Color(0.6f, 0.9f, 1f);
                lamp.intensity = 1.1f;
                lamp.pointLightOuterRadius = 4.5f;
                lamp.pointLightInnerRadius = 0.4f;

                var tank = new GameObject("BubbleEmitter").transform;
                tank.SetParent(diver, false);
                tank.localPosition = new Vector3(0.55f, 0.55f, 0f); // bình khí sau lưng (thợ lặn quay trái)

                var bubbles = new GameObject("Bubbles").AddComponent<MenuBubbles>();
                bubbles.transform.SetParent(root, false);
                var bs = new SerializedObject(bubbles);
                bs.FindProperty("sprite").objectReferenceValue = bubbleSprite;
                bs.FindProperty("emitter").objectReferenceValue = tank;
                bs.ApplyModifiedPropertiesWithoutUndo();
            }

            var fishFrames = LoadFrames(FishSwimArt);
            if (fishFrames.Length > 0)
            {
                var school = new GameObject("FishSchool").AddComponent<MenuFishSchool>();
                school.transform.SetParent(root, false);
                var ss = new SerializedObject(school);
                var frames = ss.FindProperty("frames");
                frames.arraySize = fishFrames.Length;
                for (int i = 0; i < fishFrames.Length; i++) frames.GetArrayElementAtIndex(i).objectReferenceValue = fishFrames[i];
                ss.FindProperty("sortingOrder").intValue = -85; // giữa lớp nền giữa và lớp nền gần → trông ở xa
                ss.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static Sprite[] LoadFrames(string pattern)
        {
            var list = new List<Sprite>();
            for (int i = 0; i < 32; i++)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(string.Format(pattern, i));
                if (sprite == null) break;
                list.Add(sprite);
            }
            return list.ToArray();
        }

        private static GameObject NewCanvas(string name, int order)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        private static RectTransform Column(Transform parent, Vector2 topLeft, Vector2 size)
        {
            var rect = InventoryBuilder.Place(new GameObject("Buttons", typeof(RectTransform)), parent, topLeft, size);
            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return rect;
        }

        /// <summary>Nút trong cột menu: khung ô, sáng lên khi rê chuột / chọn bằng phím.</summary>
        private static Button MenuButton(Transform column, string name, string text)
        {
            var rect = New(name, column);
            rect.sizeDelta = new Vector2(440f, 72f);
            var button = StyledButton(rect.gameObject);
            // Vạch sáng bên trái, hiện khi nút đang được chọn (MenuButtonFx).
            var bar = InventoryBuilder.Place(new GameObject("AccentBar", typeof(RectTransform)), rect, new Vector2(10f, 14f), new Vector2(5f, 44f));
            bar.pivot = new Vector2(0f, 0.5f);
            bar.anchoredPosition = new Vector2(10f, -36f);
            var barImage = DecorImage(bar.gameObject, null, Accent);
            var label = InventoryBuilder.Label(rect, "Label", font, text, new Vector2(28f, 0f), new Vector2(400f, 72f), 30f, Color.white);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            var fx = rect.gameObject.AddComponent<MenuButtonFx>();
            var so = new SerializedObject(fx);
            so.FindProperty("accentBar").objectReferenceValue = barImage;
            so.FindProperty("label").objectReferenceValue = label.rectTransform;
            so.FindProperty("labelText").objectReferenceValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        private static Button PlainButton(Transform parent, string name, string text, Vector2 topLeft, Vector2 size)
        {
            var rect = InventoryBuilder.Place(new GameObject(name, typeof(RectTransform)), parent, topLeft, size);
            var button = StyledButton(rect.gameObject);
            InventoryBuilder.Label(rect, "Label", font, text, Vector2.zero, size, 28f, Color.white, TextAlignmentOptions.Center);
            return button;
        }

        /// <summary>Nút đổi giá trị (bấm để chuyển Thường/Lớn, Bật/Tắt).</summary>
        private static Button OptionButton(Transform parent, string name, Vector2 topLeft, out TMP_Text label)
        {
            var size = new Vector2(280f, 64f);
            var rect = InventoryBuilder.Place(new GameObject(name, typeof(RectTransform)), parent, topLeft, size);
            var button = StyledButton(rect.gameObject);
            label = InventoryBuilder.Label(rect, "Label", font, "Thường", Vector2.zero, size, 28f, Gold, TextAlignmentOptions.Center);
            return button;
        }

        private static Button StyledButton(GameObject go)
        {
            var image = go.AddComponent<Image>();
            InventoryBuilder.Sliced(image, buttonSprite);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = buttonSelected,
                selectedSprite = buttonSelected,
                pressedSprite = buttonSelected,
                disabledSprite = buttonSprite,
            };
            return button;
        }

        private static Slider BuildSlider(Transform parent, string name, Vector2 topLeft, Vector2 size)
        {
            var rect = InventoryBuilder.Place(new GameObject(name, typeof(RectTransform)), parent, topLeft, size);
            var slider = rect.gameObject.AddComponent<Slider>();

            var back = Stretch(New("Background", rect)).gameObject.AddComponent<Image>();
            back.color = new Color(0.05f, 0.09f, 0.15f, 0.95f);

            var fillArea = Stretch(New("Fill Area", rect));
            var fill = New("Fill", fillArea);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = Gold;

            var handleArea = Stretch(New("Handle Slide Area", rect));
            handleArea.offsetMin = new Vector2(14f, 0f);
            handleArea.offsetMax = new Vector2(-14f, 0f);
            var handle = New("Handle", handleArea);
            handle.anchorMin = new Vector2(0f, 0.5f);
            handle.anchorMax = new Vector2(0f, 0.5f);
            handle.sizeDelta = new Vector2(40f, 40f);
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.sprite = knobSprite;
            handleImage.color = Color.white;

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            var colors = slider.colors;
            colors.highlightedColor = Accent;
            colors.selectedColor = Accent;
            colors.pressedColor = Gold;
            slider.colors = colors;
            return slider;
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

        private static RectTransform Centered(RectTransform rect, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            return rect;
        }

        private static void SavePrefab(GameObject root, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }
    }
}
