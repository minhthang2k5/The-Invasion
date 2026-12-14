using System.Collections.Generic;
using System.IO;
using Invasion.Data;
using Invasion.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>
    /// ART: import frame giáp cơ bản, tạo AnimationClip + AnimatorController,
    /// và (menu riêng) gắn vào Player.prefab. Chạy lại an toàn.
    /// </summary>
    public static class PlayerSuitBuilder
    {
        private const string Dir = "Assets/_Project/Art/Characters/PlayerBasicSuit";
        private const string ControllerPath = Dir + "/PlayerBasic.controller";
        private const string PrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string WeaponArtDir = "Assets/_Project/Art/Weapons";
        private const string WeaponDataDir = "Assets/_Project/Data/Weapons";
        private const string PosesPath = Dir + "/PlayerBasic_HandPoses.asset";
        private const string GunPath = WeaponDataDir + "/GunBasic.asset";
        private const string KnifePath = WeaponDataDir + "/KnifeBasic.asset";

        // Khớp với hand_poses.json do Docs/ArtPreview/gen_suit.py xuất ra.
        [System.Serializable] private class FrameJson { public string anim; public int frame; public float x, y, angle, flash; }
        [System.Serializable] private class PointJson { public float x, y; public Vector2 V => new Vector2(x, y); }
        [System.Serializable] private class HandsJson { public FrameJson[] frames; public PointJson muzzle, gunPivot, knifePivot, flashPivot; }

        // Tên, số frame, fps, lặp. Đổi ở đây thì sửa thời lượng tương ứng trong PlayerAnimator.
        private static readonly (string, int, float, bool)[] Anims =
        {
            ("idle", 6, 7f, true), ("swim", 8, 10f, true), ("dash", 6, 20f, false), ("shoot", 4, 16f, false),
            ("knife", 6, 20f, false), ("hurt", 4, 14f, false), ("death", 8, 8f, false), ("interact", 6, 12f, false),
            ("stun", 3, 8f, true),
        };

        [MenuItem("Invasion/Giáp cơ bản/1. Tạo animation")]
        public static void BuildAnimations()
        {
            var clips = new List<(string state, AnimationClip clip)>();
            foreach (var (anim, count, fps, loop) in Anims)
            {
                AnimationClip clip = BuildClip(anim, count, fps, loop);
                if (clip == null) return;
                clips.Add((char.ToUpperInvariant(anim[0]) + anim.Substring(1), clip));
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

            // Không dùng transition: PlayerAnimator gọi Play theo tên state.
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in sm.states) sm.RemoveState(child.state);
            foreach (var (state, clip) in clips)
            {
                AnimatorState added = sm.AddState(state);
                added.motion = clip;
                if (state == "Idle") sm.defaultState = added;
            }
            EditorUtility.SetDirty(controller);
            BuildWeapons();
            AssetDatabase.SaveAssets();
            Debug.Log("[PlayerSuitBuilder] Đã tạo animation trong " + Dir);
        }

        [MenuItem("Invasion/Giáp cơ bản/2. Gắn vào Player.prefab")]
        public static void AttachToPlayer()
        {
            BuildAnimations();
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var sr = root.GetComponentInChildren<SpriteRenderer>();
                sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(FramePath("idle", 0));
                sr.color = Color.white;
                sr.transform.localScale = Vector3.one;

                var animator = sr.GetComponent<Animator>();
                if (animator == null) animator = sr.gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;

                if (root.GetComponent<PlayerAnimator>() == null) root.AddComponent<PlayerAnimator>();

                var visual = root.GetComponent<PlayerWeaponVisual>();
                if (visual == null) visual = root.AddComponent<PlayerWeaponVisual>();
                var serialized = new SerializedObject(visual);
                void Set(string field, Object value) => serialized.FindProperty(field).objectReferenceValue = value;
                Set("poses", AssetDatabase.LoadAssetAtPath<HandPoseSet>(PosesPath));
                Set("gun", AssetDatabase.LoadAssetAtPath<WeaponConfig>(GunPath));
                Set("knife", AssetDatabase.LoadAssetAtPath<WeaponConfig>(KnifePath));
                Set("body", sr);
                Set("weapon", Layer(sr, "Weapon", 1));
                Set("arm", Layer(sr, "ArmFront", 2));
                Set("flash", Layer(sr, "MuzzleFlash", 3));
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[PlayerSuitBuilder] Đã gắn giáp cơ bản vào " + PrefabPath);
        }

        private static SpriteRenderer Layer(SpriteRenderer body, string name, int order)
        {
            Transform child = body.transform.Find(name);
            if (child == null)
            {
                child = new GameObject(name).transform;
                child.SetParent(body.transform, false);
            }
            var renderer = child.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = child.gameObject.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = body.sharedMaterial;
            renderer.sortingLayerID = body.sortingLayerID;
            renderer.sortingOrder = body.sortingOrder + order;
            renderer.enabled = false;
            return renderer;
        }

        private static void BuildWeapons()
        {
            var json = JsonUtility.FromJson<HandsJson>(File.ReadAllText(Dir + "/hand_poses.json"));
            Sprite gunSprite = ImportWeapon("weapon_gun_basic", json.gunPivot.V);
            Sprite knifeSprite = ImportWeapon("weapon_knife_basic", json.knifePivot.V);
            Sprite flashSprite = ImportWeapon("muzzle_flash", json.flashPivot.V);

            Directory.CreateDirectory(WeaponDataDir);
            AssetDatabase.Refresh();
            CreateWeapon(GunPath, "gun_basic", "Súng xung cơ bản", WeaponKind.Gun, gunSprite, json.muzzle.V);
            CreateWeapon(KnifePath, "knife_basic", "Dao cơ bản", WeaponKind.Knife, knifeSprite, Vector2.zero);

            var set = AssetDatabase.LoadAssetAtPath<HandPoseSet>(PosesPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<HandPoseSet>();
                AssetDatabase.CreateAsset(set, PosesPath);
            }
            set.muzzleFlash = flashSprite;
            set.poses.Clear();
            foreach (FrameJson f in json.frames)
                set.poses.Add(new HandPoseSet.Pose
                {
                    body = AssetDatabase.LoadAssetAtPath<Sprite>(FramePath(f.anim, f.frame)),
                    arm = ImportFrame(FramePath(f.anim + "_arm", f.frame)),
                    kind = f.anim == "knife" ? WeaponKind.Knife : WeaponKind.Gun,
                    grip = new Vector2(f.x, f.y),
                    angle = f.angle,
                    flash = f.flash
                });
            EditorUtility.SetDirty(set);
        }

        // Asset đã có thì giữ nguyên để không mất chỉnh sửa của nhóm.
        private static void CreateWeapon(string path, string id, string name, WeaponKind kind, Sprite sprite, Vector2 muzzle)
        {
            if (AssetDatabase.LoadAssetAtPath<WeaponConfig>(path) != null) return;
            var config = ScriptableObject.CreateInstance<WeaponConfig>();
            config.id = id;
            config.displayName = name;
            config.kind = kind;
            config.sprite = sprite;
            config.muzzleOffset = muzzle;
            AssetDatabase.CreateAsset(config, path);
        }

        private static Sprite ImportWeapon(string name, Vector2 pivot)
        {
            string path = $"{WeaponArtDir}/{name}.png";
            ImportFrame(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static string FramePath(string anim, int i) => $"{Dir}/player_basic_{anim}_{i:00}.png";

        private static Sprite ImportFrame(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("[PlayerSuitBuilder] Thiếu file " + path);
                return null;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 180f; // 576x480 px = 3.2 x 2.67 unit
            importer.filterMode = FilterMode.Bilinear; // nét trơn, không phải pixel art
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false; // mipmap làm nhân vật bị mờ
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static AnimationClip BuildClip(string anim, int count, float fps, bool loop)
        {
            var keys = new List<ObjectReferenceKeyframe>();
            for (int i = 0; i < count; i++)
            {
                Sprite sprite = ImportFrame(FramePath(anim, i));
                if (sprite == null) return null;
                keys.Add(new ObjectReferenceKeyframe { time = i / fps, value = sprite });
            }

            string path = $"{Dir}/PlayerBasic_{anim}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.frameRate = fps;
            AnimationUtility.SetObjectReferenceCurve(clip,
                EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }
    }
}
