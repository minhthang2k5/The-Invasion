using System.Collections.Generic;
using Invasion.Data;
using Invasion.Enemies;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>ART + MEC-05: import frame người cá thương thủ, tạo animation, config, prefab và đặt vào _Sandbox_A.</summary>
    public static class MermanBuilder
    {
        private const string Dir = "Assets/_Project/Art/Enemies/MermanShark";
        private const string ConfigPath = "Assets/_Project/Data/Enemies/MermanLancer.asset";
        private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/MermanLancer.prefab";
        private const string ScenePath = "Assets/_Project/Scenes/_Sandbox_A.unity";

        private const float Ppu = 150f;                                  // ảnh đã thu nhỏ 50%: quái cao khoảng 3.2 unit
        // Pivot = eo (đai lưng đỏ). Bơi/đâm dùng khung 505x520, Lao Thương dùng khung 780x520.
        private static readonly Vector2 PivotNormal = new Vector2(143f / 505f, 1f - 294f / 520f);
        private static readonly Vector2 PivotCharge = new Vector2(353f / 780f, 1f - 289f / 520f);

        // Tên clip, tên state, thời lượng từng khung (ms), lặp, pivot. Thời gian khớp với EnemyConfig (xem ANIMATION_SPEC.md).
        private static readonly (string, string, int[], bool, bool)[] Clips =
        {
            ("swim", "Swim", new[] { 100, 100, 100, 100, 100, 100, 100, 100 }, true, false),
            ("attack", "Attack", new[] { 110, 110, 110, 260, 70, 90, 200, 90, 90, 90, 100, 120 }, false, false),
            ("charge", "Charge", new[] { 110, 110, 110, 300, 200, 70, 70, 90, 220, 90, 100, 100, 110, 120 }, false, true),
        };

        [MenuItem("Invasion/Quái/Dựng người cá thương thủ và đặt vào _Sandbox_A")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            AnimatorController controller = BuildAnimations();
            EnemyConfig config = BuildConfig();
            GameObject prefab = BuildPrefab(controller, config);

            var scene = EditorSceneManager.OpenScene(ScenePath);
            if (Object.FindAnyObjectByType<MermanLancer>() == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.transform.position = new Vector3(46f, 0.5f);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("[MermanBuilder] Xong. Mở _Sandbox_A: người cá ở khoảng x=46 (sau điểm oxy 2). Lại gần để thử đâm giáo, đứng xa 5-10 unit để gọi Lao Thương.");
        }

        private static Sprite Import(string name, Vector2 pivot)
        {
            string path = $"{Dir}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = Ppu;
            importer.filterMode = FilterMode.Bilinear;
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

        private static AnimationClip MakeClip(string name, List<ObjectReferenceKeyframe> keys, bool loop)
        {
            string clipPath = $"{Dir}/MermanLancer_{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            clip.frameRate = 100f;
            AnimationUtility.SetObjectReferenceCurve(clip,
                EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimatorController BuildAnimations()
        {
            string path = Dir + "/MermanLancer.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in sm.states) sm.RemoveState(child.state);

            Sprite swimFirst = null, swimHurt = null;
            foreach (var (anim, stateName, ms, loop, isCharge) in Clips)
            {
                Vector2 pivot = isCharge ? PivotCharge : PivotNormal;
                var keys = new List<ObjectReferenceKeyframe>();
                float time = 0f;
                Sprite first = null, last = null;
                for (int i = 0; i < ms.Length; i++)
                {
                    last = Import($"merman_{anim}_{i:00}", pivot);
                    if (i == 0) first = last;
                    keys.Add(new ObjectReferenceKeyframe { time = time, value = last });
                    time += ms[i] / 1000f;
                }
                // Khung cuối giữ đủ thời lượng (lặp thì nối về khung đầu).
                keys.Add(new ObjectReferenceKeyframe { time = time, value = loop ? first : last });
                if (anim == "swim")
                {
                    swimFirst = first;
                    swimHurt = AssetDatabase.LoadAssetAtPath<Sprite>($"{Dir}/merman_swim_03.png");
                }

                AnimatorState state = sm.AddState(stateName);
                state.motion = MakeClip(anim, keys, loop);
                if (anim == "swim") sm.defaultState = state;
            }

            // Hurt/Death chưa có art riêng: giữ một khung. Chết thì script cho chìm + mờ dần.
            AnimatorState hurt = sm.AddState("Hurt");
            hurt.motion = MakeClip("hurt", new List<ObjectReferenceKeyframe>
            {
                new ObjectReferenceKeyframe { time = 0f, value = swimHurt },
                new ObjectReferenceKeyframe { time = 0.2f, value = swimHurt },
            }, false);
            AnimatorState death = sm.AddState("Death");
            death.motion = MakeClip("death", new List<ObjectReferenceKeyframe>
            {
                new ObjectReferenceKeyframe { time = 0f, value = swimHurt },
                new ObjectReferenceKeyframe { time = 1.1f, value = swimHurt },
            }, false);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static EnemyConfig BuildConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<EnemyConfig>(ConfigPath);
            if (config != null)
            {
                // Giữ số nhóm đã chỉnh, chỉ gắn tiếng nếu còn trống.
                if (config.stabSound == null) config.stabSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/merman_stab.wav");
                if (config.attackSound == null) config.attackSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/merman_charge.wav");
                EditorUtility.SetDirty(config);
                return config;
            }
            config = ScriptableObject.CreateInstance<EnemyConfig>();
            config.id = "merman_lancer";
            config.displayName = "Người cá thương thủ";
            config.maxHealth = 160f;
            config.patrolSpeed = 2f;
            config.patrolRadius = 3f;
            config.chaseSpeed = 7.5f;
            config.acceleration = 22f;
            config.detectRange = 15f;
            config.loseRange = 45f;
            config.hurtTime = 0.2f;
            config.contactDamage = 8f;
            config.biteSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/fish_red_bite.wav");
            config.stabSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/merman_stab.wav");
            config.attackSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/merman_charge.wav");

            // Đâm thường (merman_attack, trúng ở khung 05 ~0.66 s).
            config.stabRange = 2.4f;
            config.stabWindup = 0.66f;
            config.stabActive = 0.29f;
            config.stabRecover = 0.49f;
            config.stabDamage = 20f;
            config.stabReach = 1.9f;
            config.stabWidth = 0.7f;
            config.stabCooldown = 1.2f;
            config.lungeSpeed = 3.5f;

            // Lao Thương (merman_charge: nhắm tới 0.83 s, lao+đâm 0.45 s, hồi 0.52 s).
            config.chargeMinRange = 3f;
            config.chargeMaxRange = 14f;
            config.chargeCooldown = 2.5f;
            config.chargeTelegraph = 0.83f;
            config.chargeLockTime = 0.55f;
            config.chargeDash = 0.45f;
            config.chargeRecover = 0.52f;
            config.chargeSpeed = 14f;
            config.chargeDamage = 30f;
            config.chargeReach = 2.6f;
            config.chargeWidth = 0.8f;
            AssetDatabase.CreateAsset(config, ConfigPath);
            return config;
        }

        private static GameObject BuildPrefab(AnimatorController controller, EnemyConfig config)
        {
            var square = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Placeholder/Square.png");
            var root = new GameObject("MermanLancer");
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.mass = 30f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = root.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Vertical;
            col.size = new Vector2(1.1f, 2.4f);
            col.offset = new Vector2(0.05f, 0f);   // phủ thân trên; đuôi thò ra ngoài collider

            var body = new GameObject("Visual").AddComponent<SpriteRenderer>();
            body.transform.SetParent(root.transform, false);
            body.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Dir}/merman_swim_00.png");
            body.sortingOrder = 8;
            var animator = body.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            var bar = new GameObject("HealthBar").transform;
            bar.SetParent(root.transform, false);
            bar.localPosition = new Vector3(0f, 2.15f);
            var back = new GameObject("Back").AddComponent<SpriteRenderer>();
            back.transform.SetParent(bar, false);
            back.transform.localScale = new Vector3(1.2f, 0.16f, 1f);
            back.sprite = square;
            back.color = new Color(0f, 0f, 0f, 0.7f);
            back.sortingOrder = 12;
            var fill = new GameObject("Fill").AddComponent<SpriteRenderer>();
            fill.transform.SetParent(bar, false);
            fill.transform.localScale = new Vector3(1.14f, 0.1f, 1f);
            fill.sprite = square;
            fill.color = new Color(1f, 0.31f, 0.36f);
            fill.sortingOrder = 13;

            var lancer = root.AddComponent<MermanLancer>(); // tự thêm AudioSource
            root.GetComponent<AudioSource>().playOnAwake = false;
            var serialized = new SerializedObject(lancer);
            void Set(string field, Object value) => serialized.FindProperty(field).objectReferenceValue = value;
            Set("config", config);
            Set("body", body);
            Set("animator", animator);
            Set("healthBar", bar);
            Set("healthFill", fill.transform);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
