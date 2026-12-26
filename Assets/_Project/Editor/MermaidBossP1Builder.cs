using System.Collections.Generic;
using System.Linq;
using Invasion.Boss;
using Invasion.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>
    /// BOSS-01: nhập spritesheet Nữ vương Hải Triều (pha 1), tạo BossConfig + prefab, đặt vào đại sảnh Khu 4 trong Base1.
    /// Chạy lại an toàn. Không xoá gì của người khác: bản xem thử cũ (MermaidBoss_Preview) chỉ bị tắt (SetActive false).
    /// </summary>
    public static class MermaidBossP1Builder
    {
        private const string Dir = "Assets/_Project/Art/Enemies/MermaidBossP1";
        private const string ConfigDir = "Assets/_Project/Data/Bosses";
        private const string ConfigPath = ConfigDir + "/MermaidQueenP1.asset";
        private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/MermaidBossP1.prefab";
        private const string ScenePath = "Assets/_Project/Scenes/Base1.unity";

        private const int FrameSize = 512;                 // mỗi frame trong spritesheet 512x512 px
        private const float FramePpu = 100f;               // boss cao ~5 unit
        private const float WavePpu = 500f;                // lưỡi liềm rộng ~2,5 unit
        private const float TridentPpu = 280f;             // đinh ba cao ~6 unit
        private const float HallX = 490f, FloorY = -146f;  // khớp đại sảnh Zone4BossHall (x 460..500)
        private const float ArenaLeft = 464f, ArenaRight = 496f;

        [MenuItem("Invasion/Boss/Nữ vương P1/1. Nhập sprite và tạo prefab")]
        public static void BuildPrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Nữ vương P1", "Hãy thoát Play mode trước khi chạy.", "OK");
                return;
            }
            AssetDatabase.Refresh();

            Sprite[] idle = SliceSheet("idle_sheet.png", "idle", 8, 8, 61);
            Sprite[] thrust = ImportThrust();
            Sprite[] slash = SliceSheet("slash_sheet.png", "slash", 8, 6, 46);
            Sprite[] cast = SliceSheet("cast_sheet.png", "cast", 8, 6, 46);
            // Clip lao có khung 512x288 (video 16:9, nhỏ hơn 0,56 lần mật độ điểm ảnh): hạ ppu để boss to bằng các clip khác.
            Sprite[] dash = SliceSheet("dash_sheet.png", "dash", 8, 8, 61, 512, 288, FramePpu * 288f / 512f);
            Sprite[] swim = SliceSheet("swim_sheet.png", "swim", 8, 6, 46);
            Sprite wave = ImportSingle("slash_wave.png", WavePpu, new Vector2(0.5f, 0.5f));
            Sprite[] waveFrames = ImportWave();
            Sprite trident = ImportSingle("water_trident.png", TridentPpu, new Vector2(0.5f, 1f)); // pivot ở đầu ba nhánh

            BossConfig config = LoadOrCreateConfig();
            AssignSounds(config);

            var root = new GameObject("MermaidBossP1");
            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            var col = root.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Vertical;
            col.offset = new Vector2(0f, 2.4f);
            col.size = new Vector2(1.8f, 4.2f);

            // Âm thanh: AudioSource 2D + kênh âm lượng "Hiệu ứng" (Cài đặt) như quái khác.
            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            root.AddComponent<Invasion.Audio.AudioChannelVolume>();

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(root.transform, false);
            bodyGo.transform.localPosition = new Vector3(0f, 2.1f, 0f);
            var sr = bodyGo.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;
            sr.sprite = idle[0];

            var boss = root.AddComponent<MermaidBossP1>();
            var so = new SerializedObject(boss);
            so.FindProperty("config").objectReferenceValue = config;
            so.FindProperty("body").objectReferenceValue = sr;
            SetClip(so.FindProperty("idle"), idle, 15f);
            SetClip(so.FindProperty("thrust"), thrust, ThrustFps);
            SetClip(so.FindProperty("slash"), slash, 15f);
            SetClip(so.FindProperty("cast"), cast, 15f);
            SetClip(so.FindProperty("dash"), dash, 15f);
            SetClip(so.FindProperty("swim"), swim, 15f);
            so.FindProperty("waveSprite").objectReferenceValue = wave;
            SetClip(so.FindProperty("wave"), waveFrames, WaterFps);
            SetClip(so.FindProperty("tridentFall"), ImportTridentFall(), WaterFps);
            so.FindProperty("tridentSprite").objectReferenceValue = trident;
            so.FindProperty("arenaLeft").floatValue = ArenaLeft;
            so.FindProperty("arenaRight").floatValue = ArenaRight;
            so.FindProperty("floorY").floatValue = FloorY;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"[MermaidBossP1] Xong prefab: {PrefabPath}. Bước tiếp: menu Invasion/Boss/Nữ vương P1/2. Đặt vào đại sảnh Base1.");
        }

        // Lưỡi liềm nước 25 frame (Docs/ArtPreview/boss_wave/pack_wave.py): khung 384 px, cùng cỡ thế giới với slash_wave.png (1254 px).
        private const float WaterFps = 24f;
        private static Sprite[] ImportWave() => SliceSheet("wave_sheet.png", "wave", 5, 5, 25, 384, 384, WavePpu * 384f / 1254f);

        // Đinh ba nước rơi 24 frame (pack_trident.py): khung 432x768, cùng cỡ và cùng pivot (đầu ba nhánh) với water_trident.png (cao 1672 px).
        private static Sprite[] ImportTridentFall() =>
            SliceSheet("trident_sheet.png", "trident", 8, 3, 24, 432, 768, TridentPpu * 768f / 1672f, new Vector2(0.5f, 1f));

        [MenuItem("Invasion/Boss/Nữ vương P1/3. Cập nhật hiệu ứng lưỡi liềm và đinh ba (giữ nguyên prefab)")]
        public static void UpdateWaterEffects()
        {
            AssetDatabase.Refresh();
            Sprite[] waveFrames = ImportWave(), tridentFrames = ImportTridentFall();
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var so = new SerializedObject(root.GetComponent<MermaidBossP1>());
            SetClip(so.FindProperty("wave"), waveFrames, WaterFps);
            SetClip(so.FindProperty("tridentFall"), tridentFrames, WaterFps);
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"[MermaidBossP1] Đã gắn {waveFrames.Length} frame lưỡi liềm và {tridentFrames.Length} frame đinh ba vào prefab boss.");
        }

        // Đòn đâm 37 frame (Docs/ArtPreview/boss_stab/key_like_old.py): lấy đà 0-17, đâm 18-21, giữ 22-28, thu về 29-36.
        private const float ThrustFps = 20f;
        private static Sprite[] ImportThrust() => SliceSheet("thrust_sheet.png", "thrust", 8, 5, 37);

        [MenuItem("Invasion/Boss/Nữ vương P1/4. Cập nhật đòn đâm (giữ nguyên prefab)")]
        public static void UpdateThrust()
        {
            AssetDatabase.Refresh();
            Sprite[] frames = ImportThrust();
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var so = new SerializedObject(root.GetComponent<MermaidBossP1>());
            SetClip(so.FindProperty("thrust"), frames, ThrustFps);
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"[MermaidBossP1] Đã gắn đòn đâm mới: {frames.Length} frame.");
        }

        [MenuItem("Invasion/Boss/Nữ vương P1/2. Đặt vào đại sảnh Base1")]
        public static void PlaceInBase1()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Nữ vương P1", "Hãy thoát Play mode trước khi chạy.", "OK");
                return;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                EditorUtility.DisplayDialog("Nữ vương P1", "Chưa có prefab. Chạy bước 1 trước.", "OK");
                return;
            }

            var scene = EditorSceneManager.OpenScene(ScenePath);
            var hall = GameObject.Find("Khu4_Boss");
            if (hall == null)
            {
                EditorUtility.DisplayDialog("Nữ vương P1", "Không thấy đối tượng Khu4_Boss trong Base1.", "OK");
                return;
            }

            var old = hall.transform.Find("MermaidBossP1");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, hall.transform);
            instance.transform.position = new Vector3(HallX, FloorY + 0.4f, 0f);

            // Bản xem thử cũ (chỉ hình) chỉ tắt đi để hai boss không chồng nhau.
            var preview = hall.transform.Find("MermaidBoss_Preview");
            if (preview != null) preview.gameObject.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[MermaidBossP1] Đã đặt boss vào đại sảnh Khu 4 (Base1, x≈490). Bấm Play, đi tới cuối Khu 4 rồi vào đại sảnh.");
        }

        // ---------------------------------------------------------------- nhập ảnh
        private static Sprite[] SliceSheet(string file, string prefix, int cols, int rows, int count,
            int frameW = FrameSize, int frameH = FrameSize, float ppu = FramePpu, Vector2? pivot = null)
        {
            string path = $"{Dir}/{file}";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            var existing = provider.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
            var rects = new List<SpriteRect>();
            for (int i = 0; i < count; i++)
            {
                int col = i % cols, row = i / cols;
                string name = $"{prefix}_{i:00}";
                rects.Add(new SpriteRect
                {
                    name = name,
                    spriteID = existing.TryGetValue(name, out UnityEngine.GUID id) ? id : UnityEngine.GUID.Generate(),
                    rect = new Rect(col * frameW, (rows - 1 - row) * frameH, frameW, frameH), // gốc ở góc dưới trái
                    alignment = pivot.HasValue ? SpriteAlignment.Custom : SpriteAlignment.Center,
                    pivot = pivot ?? new Vector2(0.5f, 0.5f),
                });
            }
            provider.SetSpriteRects(rects.ToArray());
            var nameFileIds = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            nameFileIds.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToArray());
            provider.Apply();
            importer.SaveAndReimport();

            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name).ToArray();
        }

        private static Sprite ImportSingle(string file, float ppu, Vector2 pivot)
        {
            string path = $"{Dir}/{file}";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void SetClip(SerializedProperty clip, Sprite[] frames, float fps)
        {
            clip.FindPropertyRelative("fps").floatValue = fps;
            SerializedProperty arr = clip.FindPropertyRelative("frames");
            arr.arraySize = frames.Length;
            for (int i = 0; i < frames.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        }

        private const string SfxDir = "Assets/_Project/Audio/SFX/Boss";

        private static void AssignSounds(BossConfig config)
        {
            AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{SfxDir}/boss_{name}.mp3");
            config.thrustSound = Clip("thrust");
            config.slashSound = Clip("slash");
            config.castSound = Clip("cast");
            config.rainImpactSound = Clip("rain");
            config.dashSound = Clip("dash");
            config.hurtSound = Clip("hurt");
            config.defeatSound = Clip("defeat");
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        private static BossConfig LoadOrCreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<BossConfig>(ConfigPath);
            if (config != null) return config;
            if (!AssetDatabase.IsValidFolder(ConfigDir)) AssetDatabase.CreateFolder("Assets/_Project/Data", "Bosses");
            config = ScriptableObject.CreateInstance<BossConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            return config;
        }
    }
}
