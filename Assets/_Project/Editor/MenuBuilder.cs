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
    /// - Prefabs/UI/MainMenu.prefab + scene MainMenu (nền biển sâu vẽ bằng UI, ảnh ở Art/UI/MenuOcean).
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
        private static Sprite panelSprite, buttonSprite, buttonSelected, knobSprite;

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

            // Nền biển sâu (không nhận chuột), nằm ngoài MainPanel nên vẫn chạy khi mở màn con.
            var decor = Stretch(New("Ocean", canvas.transform));
            Stretch(Raw(decor, "Water", "bg").rectTransform);
            var causticsNear = Caustics(decor, "CausticsNear", "caustic_a");
            var causticsFar = Caustics(decor, "CausticsFar", "caustic_b");
            causticsNear.color = causticsFar.color = new Color(1f, 1f, 1f, 0.5f);
            var raysA = Wide(Raw(decor, "RaysA", "rays_a"));
            var raysB = Wide(Raw(decor, "RaysB", "rays_b"));
            var schools = new[]
            {
                Picture(decor, "SchoolA", "school_a", new Vector2(690f, 120f)).rectTransform,
                Picture(decor, "SchoolB", "school_b", new Vector2(-680f, -340f)).rectTransform,
                Picture(decor, "SchoolC", "school_c", new Vector2(-60f, 350f)).rectTransform,
            };
            var haze = Raw(decor, "Haze", "haze");
            haze.color = new Color(1f, 1f, 1f, 0.55f);
            Stretch(haze.rectTransform);
            var shark = Centered(New("Shark", decor), new Vector2(1140f, 472f));
            shark.anchoredPosition = new Vector2(0f, -184f);
            var sharkGraphic = shark.gameObject.AddComponent<MenuShark>();
            sharkGraphic.raycastTarget = false;
            Set(sharkGraphic, "texture", OceanTexture("shark"));
            var bubbles = Stretch(New("Bubbles", decor));
            Stretch(Raw(decor, "Vignette", "vignette").rectTransform);

            var main = Stretch(New("MainPanel", canvas.transform));
            var title = Centered(New("Title", main), new Vector2(1440f, 480f));
            title.anchoredPosition = new Vector2(0f, 220f);
            var halo = Picture(title, "Halo", "title_halo", Vector2.zero);
            Picture(title, "Name", "title", Vector2.zero);

            var continueButton = Choice(main, "Continue", "continue", 0, 174f);
            var newGame = Choice(main, "NewGame", "newgame", 1, 198f);
            var settingsButton = Choice(main, "Settings", "settings", 2, 157f);
            var controlsButton = Choice(main, "Controls", "controls", 3, 230f);
            var creditsButton = Choice(main, "Credits", "credits", 4, 180f);
            var quit = Choice(main, "Quit", "quit", 5, 137f);

            var icons = Picture(main, "Icons", "footer_icons", Vector2.zero).rectTransform;
            icons.anchorMin = icons.anchorMax = icons.pivot = Vector2.zero;
            icons.anchoredPosition = new Vector2(276f, 105f);
            var version = Footer(main, "Version", "Bản thử nghiệm 0.1", new Vector2(300f, 66f), new Vector2(360f, 34f), 22f,
                new Color(0.73f, 0.88f, 0.93f, 0.7f), TextAlignmentOptions.Left, Vector2.zero);
            var status = Footer(main, "Status", "", new Vector2(0f, 68f), new Vector2(1100f, 36f), 22f, Warn,
                TextAlignmentOptions.Center, new Vector2(0.5f, 0f));
            var hint = Footer(main, "Hint", "Chuột, phím mũi tên hoặc tay cầm để chọn  ·  Enter để xác nhận  ·  Esc để quay lại",
                new Vector2(0f, 18f), new Vector2(1300f, 30f), 18f, new Color(Muted.r, Muted.g, Muted.b, 0.6f),
                TextAlignmentOptions.Center, new Vector2(0.5f, 0f));

            var ocean = decor.gameObject.AddComponent<MenuOcean>();
            Set(ocean, "causticsNear", causticsNear);
            Set(ocean, "causticsFar", causticsFar);
            Set(ocean, "raysA", raysA);
            Set(ocean, "raysB", raysB);
            Set(ocean, "shark", sharkGraphic);
            Set(ocean, "bubbleRoot", bubbles);
            Set(ocean, "bubble", OceanSprite("bubble"));
            Set(ocean, "titleHalo", halo);
            var os = new SerializedObject(ocean);
            var schoolList = os.FindProperty("schools");
            var directions = os.FindProperty("schoolDirections");
            schoolList.arraySize = directions.arraySize = schools.Length;
            for (int i = 0; i < schools.Length; i++)
            {
                schoolList.GetArrayElementAtIndex(i).objectReferenceValue = schools[i];
                directions.GetArrayElementAtIndex(i).floatValue = i == 0 ? -1f : 1f;
            }
            os.ApplyModifiedPropertiesWithoutUndo();

            // Hiện dần lần lượt: tên game → các mục → chữ dưới.
            var intro = main.gameObject.AddComponent<MenuIntro>();
            var introItems = new List<RectTransform> { title };
            foreach (var choice in new[] { continueButton, newGame, settingsButton, controlsButton, creditsButton, quit })
                introItems.Add((RectTransform)choice.transform);
            introItems.Add(version.rectTransform);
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
            void Field(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
            Field("mainPanel", main.gameObject);
            Field("newGameButton", newGame);
            Field("continueButton", continueButton);
            Field("settingsButton", settingsButton);
            Field("controlsButton", controlsButton);
            Field("creditsButton", creditsButton);
            Field("quitButton", quit);
            Field("statusText", status);
            Field("settings", settings);
            Field("controls", controls);
            Field("credits", credits);
            Field("confirm", confirm);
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
            var music = VolumeRow("Music", "Nhạc nền", 215f);
            var sfx = VolumeRow("Sfx", "Tiếng game", 300f);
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
                   + Row("M", "Bản đồ khu hiện tại")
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
            if (panelSprite == null || knobSprite == null)
                Debug.LogWarning("[MenuBuilder] Thiếu ảnh Art/UI – chạy Invasion/B/3 trước.");
            ImportOceanArt();
        }

        private static Image DecorImage(GameObject go, Sprite sprite, Color color)
        {
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // ---------------------------------------------------------------- menu chính "biển sâu"

        private static string OceanPath(string name) => $"{UiArt}/MenuOcean/{name}.png";

        private static void ImportOceanArt()
        {
            AssetDatabase.Refresh();
            foreach (string file in Directory.GetFiles($"{UiArt}/MenuOcean", "*.png"))
            {
                string path = file.Replace('\\', '/');
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = Path.GetFileName(path).StartsWith("caustic") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
            }
        }

        private static Sprite OceanSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(OceanPath(name));
        private static Texture2D OceanTexture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(OceanPath(name));

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RawImage Raw(Transform parent, string name, string art)
        {
            var image = New(name, parent).gameObject.AddComponent<RawImage>();
            image.texture = OceanTexture(art);
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Phủ kín màn, chừa dư hai bên để lắc ngang không hở mép.</summary>
        private static RawImage Wide(RawImage image)
        {
            var rect = Stretch(image.rectTransform);
            rect.offsetMin = new Vector2(-60f, 0f);
            rect.offsetMax = new Vector2(60f, 0f);
            return image;
        }

        private static RawImage Caustics(Transform parent, string name, string art)
        {
            var image = Raw(parent, name, art);
            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, 256f);
            return image;
        }

        /// <summary>Ảnh đúng cỡ gốc, đặt theo tâm cha.</summary>
        private static Image Picture(Transform parent, string name, string art, Vector2 position)
        {
            var sprite = OceanSprite(art);
            var rect = Centered(New(name, parent), sprite.rect.size);
            rect.anchoredPosition = position;
            return DecorImage(rect.gameObject, sprite, Color.white);
        }

        private static Button Choice(Transform parent, string name, string art, int index, float textWidth)
        {
            var rect = Centered(New(name, parent), new Vector2(380f, 62f));
            rect.anchoredPosition = new Vector2(0f, -55f - 66f * index);
            var hit = rect.gameObject.AddComponent<Image>(); // vùng nhận chuột, trong suốt
            hit.color = Color.clear;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;

            var glow = Picture(rect, "Glow", "glow_" + art, Vector2.zero);
            var label = Picture(rect, "Label", "label_" + art, Vector2.zero);
            var left = Picture(rect, "FishLeft", "marker", new Vector2(-textWidth, -2f));
            var right = Picture(rect, "FishRight", "marker", new Vector2(textWidth, -2f));
            right.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            var fx = rect.gameObject.AddComponent<MenuChoiceFx>();
            Set(fx, "label", label);
            Set(fx, "glow", glow);
            Set(fx, "leftMarker", left);
            Set(fx, "rightMarker", right);
            var so = new SerializedObject(fx);
            so.FindProperty("halfWidth").floatValue = textWidth * 0.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        private static TMP_Text Footer(Transform parent, string name, string text, Vector2 position, Vector2 size, float fontSize,
            Color color, TextAlignmentOptions alignment, Vector2 anchor)
        {
            var label = InventoryBuilder.Label(parent, name, font, text, Vector2.zero, size, fontSize, color, alignment);
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            label.fontStyle = FontStyles.Normal;
            return label;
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
