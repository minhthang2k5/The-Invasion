using System.Collections.Generic;
using Invasion.Data;
using Invasion.Enemies;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>ART + MEC-05: import frame cá đỏ, tạo animation, config, prefab và đặt vào _Sandbox_A.</summary>
    public static class EnemyBuilder
    {
        private const string Dir = "Assets/_Project/Art/Enemies/FishRed";
        private const string ConfigPath = "Assets/_Project/Data/Enemies/FishRed.asset";
        private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/FishRed.prefab";
        private const string ScenePath = "Assets/_Project/Scenes/_Sandbox_A.unity";

        // Tên, số frame, fps, lặp. Thời lượng đòn đánh nằm trong EnemyConfig.
        private static readonly (string, int, float, bool)[] Anims =
        {
            ("swim", 8, 10f, true), ("alert", 4, 10f, false), ("windup", 6, 10f, false),
            ("bite", 6, 16f, false), ("hurt", 4, 14f, false), ("death", 8, 8f, false),
        };

        [MenuItem("Invasion/Quái/Dựng cá đỏ và đặt vào _Sandbox_A")]
        public static void Build()
        {
            AnimatorController controller = BuildAnimations();
            EnemyConfig config = BuildConfig();
            if (config.biteSound == null)
            {
                config.biteSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/fish_red_bite.wav");
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
            }
            GameObject prefab = BuildPrefab(controller, config);

            var scene = EditorSceneManager.OpenScene(ScenePath);
            if (Object.FindAnyObjectByType<FishChaser>() == null)
            {
                foreach (var position in new[] { new Vector2(18f, 0.5f), new Vector2(27f, -1.5f) })
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    instance.transform.position = position;
                }
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("[EnemyBuilder] Xong. Mở _Sandbox_A, qua khe dash để gặp cá đỏ.");
        }

        private static string FramePath(string anim, int i) => $"{Dir}/fish_red_{anim}_{i:00}.png";

        private static Sprite ImportFrame(string path, FilterMode filter = FilterMode.Point)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 140f; // cá dài khoảng 1.8 unit
            importer.filterMode = filter; // hình gốc là pixel art, hiệu ứng thì nét trơn
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static AnimatorController BuildAnimations()
        {
            string path = Dir + "/FishRed.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in sm.states) sm.RemoveState(child.state);

            foreach (var (anim, count, fps, loop) in Anims)
            {
                var keys = new List<ObjectReferenceKeyframe>();
                for (int i = 0; i < count; i++)
                    keys.Add(new ObjectReferenceKeyframe { time = i / fps, value = ImportFrame(FramePath(anim, i)) });

                string clipPath = $"{Dir}/FishRed_{anim}.anim";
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
                if (anim == "swim") sm.defaultState = state;
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static EnemyConfig BuildConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<EnemyConfig>(ConfigPath);
            if (config != null) return WithContactDefaults(config); // giữ số nhóm đã chỉnh
            config = ScriptableObject.CreateInstance<EnemyConfig>();
            config.id = "fish_red";
            config.displayName = "Cá đỏ";
            config.maxHealth = 40f;
            config.patrolSpeed = 1.6f;
            config.patrolRadius = 2.5f;
            config.chaseSpeed = 4.2f;
            config.acceleration = 12f;
            config.detectRange = 7f;
            config.loseRange = 11f;
            config.attackRange = 2.8f;
            config.alertTime = 0.4f;
            config.windupTime = 0.6f;
            config.lungeTime = 0.35f;
            config.recoverTime = 0.8f;
            config.lungeSpeed = 11f;
            config.damage = 15f;
            config.biteRadius = 0.45f;
            config.biteReach = 0.75f;
            config.hurtTime = 0.18f;
            AssetDatabase.CreateAsset(config, ConfigPath);
            return WithContactDefaults(config);
        }

        private static EnemyConfig WithContactDefaults(EnemyConfig config)
        {
            if (config.knockbackTime > 0f) return config;
            config.contactDamage = 10f;
            config.knockbackSpeed = 7f;
            config.knockbackTime = 0.45f;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            return config;
        }

        private static GameObject BuildPrefab(AnimatorController controller, EnemyConfig config)
        {
            var square = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Placeholder/Square.png");
            var root = new GameObject("FishRed");
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = root.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(1.5f, 0.7f);

            var body = new GameObject("Visual").AddComponent<SpriteRenderer>();
            body.transform.SetParent(root.transform, false);
            body.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(FramePath("swim", 0));
            body.sortingOrder = 8;
            var animator = body.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            var bar = new GameObject("HealthBar").transform;
            bar.SetParent(root.transform, false);
            bar.localPosition = new Vector3(0f, 0.85f);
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

            var fish = root.AddComponent<FishChaser>(); // tự thêm AudioSource
            var source = root.GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            var serialized = new SerializedObject(fish);
            void Set(string field, Object value) => serialized.FindProperty(field).objectReferenceValue = value;
            Set("config", config);
            Set("body", body);
            Set("animator", animator);
            Set("healthBar", bar);
            Set("healthFill", fill.transform);
            SerializedProperty effect = serialized.FindProperty("biteEffect");
            effect.arraySize = 5;
            for (int i = 0; i < 5; i++)
                effect.GetArrayElementAtIndex(i).objectReferenceValue = ImportFrame($"{Dir}/bite_fx_{i:00}.png", FilterMode.Bilinear);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
