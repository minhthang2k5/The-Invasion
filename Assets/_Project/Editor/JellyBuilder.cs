using System.Collections.Generic;
using Invasion.Data;
using Invasion.Enemies;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>ART + MEC-05: import frame sứa tím, tạo animation, config, prefab và đặt vào _Sandbox_A.</summary>
    public static class JellyBuilder
    {
        private const string Dir = "Assets/_Project/Art/Enemies/JellyPurple";
        private const string ConfigPath = "Assets/_Project/Data/Enemies/JellyPurple.asset";
        private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/JellyPurple.prefab";
        private const string ScenePath = "Assets/_Project/Scenes/_Sandbox_A.unity";

        private const float BodyPpu = 95f;          // sứa cao khoảng 1.8 unit
        private const float FxPpu = BodyPpu * 3f;   // hiệu ứng điện vẽ mịn gấp 3
        private static readonly Vector2 BodyPivot = new Vector2(0.5508f, 0.5776f);

        // Tên, số frame, fps, lặp. Đoạn tụ điện (8 frame) khớp windupTime 0.8 s.
        private static readonly (string, int, float, bool)[] Anims =
        {
            ("idle", 16, 9f, true), ("charge", 8, 10f, false), ("fire", 6, 14f, false),
            ("hurt", 4, 14f, false), ("death", 8, 8f, false),
        };

        [MenuItem("Invasion/Quái/Dựng sứa tím và đặt vào _Sandbox_A")]
        public static void Build()
        {
            AnimatorController controller = BuildAnimations();
            EnemyConfig config = BuildConfig();
            if (config.stunDuration <= 0f)
            {
                config.stunDuration = 1f;
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
            }
            if (config.attackSound == null)
            {
                config.attackSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/jelly_purple_zap.wav");
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
            }
            GameObject prefab = BuildPrefab(controller, config);

            var scene = EditorSceneManager.OpenScene(ScenePath);
            if (Object.FindAnyObjectByType<JellyRanged>() == null)
            {
                foreach (var position in new[] { new Vector2(39f, 0.8f), new Vector2(49f, -0.8f) })
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    instance.transform.position = position;
                }
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("[JellyBuilder] Xong. Mở _Sandbox_A, bơi qua cột đá để gặp sứa tím.");
        }

        private static Sprite Import(string name, float ppu, Vector2 pivot, FilterMode filter)
        {
            string path = $"{Dir}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = filter;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static AnimatorController BuildAnimations()
        {
            string path = Dir + "/JellyPurple.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in sm.states) sm.RemoveState(child.state);

            foreach (var (anim, count, fps, loop) in Anims)
            {
                var keys = new List<ObjectReferenceKeyframe>();
                for (int i = 0; i < count; i++)
                    keys.Add(new ObjectReferenceKeyframe
                    {
                        time = i / fps,
                        value = Import($"jelly_{anim}_{i:00}", BodyPpu, BodyPivot, FilterMode.Point)
                    });

                string clipPath = $"{Dir}/JellyPurple_{anim}.anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                if (clip == null)
                {
                    clip = new AnimationClip();
                    AssetDatabase.CreateAsset(clip, clipPath);
                }
                clip.frameRate = fps;
                AnimationUtility.SetObjectReferenceCurve(clip,
                    EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = loop;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                EditorUtility.SetDirty(clip);

                AnimatorState state = sm.AddState(char.ToUpperInvariant(anim[0]) + anim.Substring(1));
                state.motion = clip;
                if (anim == "idle") sm.defaultState = state;
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static EnemyConfig BuildConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<EnemyConfig>(ConfigPath);
            if (config != null) return config; // giữ số nhóm đã chỉnh
            config = ScriptableObject.CreateInstance<EnemyConfig>();
            config.id = "jelly_purple";
            config.displayName = "Sứa tím";
            config.maxHealth = 50f;
            config.patrolSpeed = 0.9f;
            config.patrolRadius = 0.8f;
            config.chaseSpeed = 2.4f;
            config.acceleration = 6f;
            config.detectRange = 9f;
            config.loseRange = 12f;
            config.keepMin = 4f;
            config.keepMax = 6.5f;
            config.windupTime = 0.8f;
            config.recoverTime = 0.45f;
            config.fireCooldown = 2.2f;
            config.damage = 12f;
            config.boltCount = 3;
            config.boltSpread = 24f;
            config.boltSpeed = 6.5f;
            config.boltRange = 10f;
            config.boltRadius = 0.18f;
            config.contactDamage = 8f;
            config.hurtTime = 0.2f;
            AssetDatabase.CreateAsset(config, ConfigPath);
            return config;
        }

        private static GameObject BuildPrefab(AnimatorController controller, EnemyConfig config)
        {
            var square = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Placeholder/Square.png");
            var center = new Vector2(0.5f, 0.5f);
            var root = new GameObject("JellyPurple");
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = root.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Vertical;
            col.size = new Vector2(0.8f, 1.4f);
            col.offset = new Vector2(-0.05f, -0.15f);

            var body = new GameObject("Visual").AddComponent<SpriteRenderer>();
            body.transform.SetParent(root.transform, false);
            body.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Dir}/jelly_idle_00.png");
            body.sortingOrder = 8;
            var animator = body.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            var chargeFx = new GameObject("ChargeFx").AddComponent<SpriteRenderer>();
            chargeFx.transform.SetParent(root.transform, false);
            chargeFx.sortingOrder = 9;
            chargeFx.enabled = false;

            var bar = new GameObject("HealthBar").transform;
            bar.SetParent(root.transform, false);
            bar.localPosition = new Vector3(0f, 1.1f);
            var back = new GameObject("Back").AddComponent<SpriteRenderer>();
            back.transform.SetParent(bar, false);
            back.transform.localScale = new Vector3(1.06f, 0.14f, 1f);
            back.sprite = square;
            back.color = new Color(0f, 0f, 0f, 0.7f);
            back.sortingOrder = 12;
            var fill = new GameObject("Fill").AddComponent<SpriteRenderer>();
            fill.transform.SetParent(bar, false);
            fill.transform.localScale = new Vector3(1f, 0.08f, 1f);
            fill.sprite = square;
            fill.color = new Color(1f, 0.31f, 0.36f);
            fill.sortingOrder = 13;

            var jelly = root.AddComponent<JellyRanged>(); // tự thêm AudioSource
            root.GetComponent<AudioSource>().playOnAwake = false;
            var serialized = new SerializedObject(jelly);
            void Set(string field, Object value) => serialized.FindProperty(field).objectReferenceValue = value;
            Set("config", config);
            Set("body", body);
            Set("animator", animator);
            Set("healthBar", bar);
            Set("healthFill", fill.transform);
            Set("chargeEffect", chargeFx);
            void Fill(string field, string name, int count, float ppu, Vector2 pivot)
            {
                SerializedProperty array = serialized.FindProperty(field);
                array.arraySize = count;
                for (int i = 0; i < count; i++)
                    array.GetArrayElementAtIndex(i).objectReferenceValue = Import($"jelly_{name}_{i:00}", ppu, pivot, FilterMode.Bilinear);
            }
            Fill("chargeFrames", "orbs", 16, FxPpu, BodyPivot);
            Fill("boltFrames", "bolt", 6, FxPpu * 0.75f, new Vector2(96f / 128f, 0.5f));
            Fill("hitFrames", "hit", 6, FxPpu * 0.75f, center);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
