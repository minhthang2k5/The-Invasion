using System.Collections.Generic;
using Invasion.Data;
using Invasion.Enemies;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>ART + MEC-05: import frame cua cam, tạo animation, config, prefab và đặt vào _Sandbox_A.</summary>
    public static class CrabBuilder
    {
        private const string Dir = "Assets/_Project/Art/Enemies/CrabOrange";
        private const string ConfigPath = "Assets/_Project/Data/Enemies/CrabOrange.asset";
        private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/CrabOrange.prefab";
        private const string ScenePath = "Assets/_Project/Scenes/_Sandbox_A.unity";

        private const float Ppu = 140f;             // cùng cỡ cá đỏ: rộng khoảng 1.8 unit
        private static readonly Vector2 Pivot = new Vector2((80f + 128f) / 400f, 1f - (90f + 112f) / 280f);
        private const float GroundToPivot = 48f / Ppu;

        // Tên, số frame, fps, lặp. Đòn kẹp 46 frame ở 22 fps: hai càng khép ở khung 23 (~1.03 s).
        private static readonly (string, int, float, bool)[] Anims =
        {
            ("idle", 8, 8f, true), ("walk", 12, 18f, true), ("attack", 46, 22f, false), ("guard", 2, 20f, false),
            ("block", 4, 18f, false), ("unguard", 3, 16f, false), ("hurt", 4, 16f, false), ("death", 10, 10f, false),
        };

        [MenuItem("Invasion/Quái/Dựng cua cam và đặt vào _Sandbox_A")]
        public static void Build()
        {
            AnimatorController controller = BuildAnimations();
            EnemyConfig config = BuildConfig();
            AssignSounds(config);
            GameObject prefab = BuildPrefab(controller, config);

            var scene = EditorSceneManager.OpenScene(ScenePath);
            if (Object.FindAnyObjectByType<CrabGuard>() == null)
            {
                const float floor = -4f;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.transform.position = new Vector3(28f, floor + GroundToPivot);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("[CrabBuilder] Xong. Mở _Sandbox_A, cua ở đáy giữa bẫy gai và cột đá.");
        }

        private static void AssignSounds(EnemyConfig config)
        {
            AudioClip Load(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/SFX/{name}.wav");
            if (config.attackSound == null) config.attackSound = Load("crab_orange_attack");
            if (config.blockSound == null) config.blockSound = Load("crab_orange_block");
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        private static PhysicsMaterial2D NoFriction()
        {
            const string path = "Assets/_Project/Data/Enemies/NoFriction.physicsMaterial2D";
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (material != null) return material;
            material = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Sprite Import(string name, Vector2 pivot, FilterMode filter)
        {
            string path = $"{Dir}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = Ppu;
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
            string path = Dir + "/CrabOrange.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in sm.states) sm.RemoveState(child.state);

            var states = new Dictionary<string, AnimatorState>();
            foreach (var (anim, count, fps, loop) in Anims)
            {
                var keys = new List<ObjectReferenceKeyframe>();
                for (int i = 0; i < count; i++)
                    keys.Add(new ObjectReferenceKeyframe
                    {
                        time = i / fps,
                        value = Import($"crab_{anim}_{i:00}", Pivot, FilterMode.Point)
                    });

                string clipPath = $"{Dir}/CrabOrange_{anim}.anim";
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
                states[anim] = state;
                if (anim == "idle") sm.defaultState = state;
            }
            // Thu vào giáp xong thì giật theo viên đạn rồi giữ thế.
            AnimatorStateTransition toBlock = states["guard"].AddTransition(states["block"]);
            toBlock.hasExitTime = true;
            toBlock.exitTime = 1f;
            toBlock.duration = 0f;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static EnemyConfig BuildConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<EnemyConfig>(ConfigPath);
            if (config != null) return config; // giữ số nhóm đã chỉnh
            config = ScriptableObject.CreateInstance<EnemyConfig>();
            config.id = "crab_orange";
            config.displayName = "Cua cam";
            config.maxHealth = 100f;          // 4 nhát dao
            config.patrolSpeed = 0.5f;
            config.patrolRadius = 2f;
            config.chaseSpeed = 1.4f;
            config.acceleration = 8f;
            config.detectRange = 7f;
            config.loseRange = 10f;
            config.windupTime = 0.55f;      // từ lúc dang càng tới lúc kẹp
            config.lungeTime = 0.22f;
            config.lungeSpeed = 7f;
            config.recoverTime = 0.2f;
            config.damage = 18f;
            config.strikeRange = 2.8f;
            config.strikeCenter = new Vector2(0f, 0.7f);
            config.strikeSize = new Vector2(2.4f, 1.4f);
            config.strikeCooldown = 0.6f;
            config.blockPush = 0.2f;
            config.blockPushPerDamage = 0.015f;
            config.blockHoldTime = 0.6f;
            config.contactDamage = 8f;
            config.hurtTime = 0.25f;
            AssetDatabase.CreateAsset(config, ConfigPath);
            return config;
        }

        private static GameObject BuildPrefab(AnimatorController controller, EnemyConfig config)
        {
            var square = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Placeholder/Square.png");
            var root = new GameObject("CrabOrange");
            var rb = root.AddComponent<Rigidbody2D>();
            rb.mass = 20f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = root.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(1.2f, 0.8f);
            col.offset = new Vector2(0f, 0.4f - GroundToPivot);   // đáy collider chạm đất
            col.sharedMaterial = NoFriction();   // vận tốc do code đặt, sàn không được hãm lại

            var body = new GameObject("Visual").AddComponent<SpriteRenderer>();
            body.transform.SetParent(root.transform, false);
            body.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Dir}/crab_idle_00.png");
            body.sortingOrder = 8;
            var animator = body.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            var bar = new GameObject("HealthBar").transform;
            bar.SetParent(root.transform, false);
            bar.localPosition = new Vector3(0f, 1.1f);
            var back = new GameObject("Back").AddComponent<SpriteRenderer>();
            back.transform.SetParent(bar, false);
            back.transform.localScale = new Vector3(0.9f, 0.14f, 1f);
            back.sprite = square;
            back.color = new Color(0f, 0f, 0f, 0.7f);
            back.sortingOrder = 12;
            var fill = new GameObject("Fill").AddComponent<SpriteRenderer>();
            fill.transform.SetParent(bar, false);
            fill.transform.localScale = new Vector3(0.84f, 0.08f, 1f);
            fill.sprite = square;
            fill.color = new Color(1f, 0.31f, 0.36f);
            fill.sortingOrder = 13;

            var crab = root.AddComponent<CrabGuard>(); // tự thêm AudioSource
            root.GetComponent<AudioSource>().playOnAwake = false;
            var serialized = new SerializedObject(crab);
            void Set(string field, Object value) => serialized.FindProperty(field).objectReferenceValue = value;
            Set("config", config);
            Set("body", body);
            Set("animator", animator);
            Set("healthBar", bar);
            Set("healthFill", fill.transform);
            SerializedProperty shield = serialized.FindProperty("shieldFrames");
            shield.arraySize = 6;
            for (int i = 0; i < 6; i++)
                shield.GetArrayElementAtIndex(i).objectReferenceValue =
                    Import($"crab_shield_{i:00}", new Vector2(0.5f, 0.5f), FilterMode.Bilinear);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
