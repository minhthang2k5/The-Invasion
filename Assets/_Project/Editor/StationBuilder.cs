using System.Collections.Generic;
using Invasion.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Invasion.EditorTools
{
    /// <summary>
    /// Dựng prefab Station (khu an toàn, mẫu 3B): pháo đài nghiên cứu, hai trụ phát, lá chắn oxy, cửa bấm E.
    /// Sửa tại chỗ prefab có sẵn nên các trạm trong scene giữ nguyên id checkpoint.
    /// Gốc prefab nằm cao hơn mặt đất 4 unit (GroundY) để khớp hành lang cao 8 unit.
    /// </summary>
    public static class StationBuilder
    {
        private const string ArtDir = "Assets/_Project/Art/Environment/Station";
        private const string PrefabPath = "Assets/_Project/Prefabs/Interactables/Station.prefab";
        private const string SpriteMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        private const float GroundY = -4f;
        private const float Scale = 0.75f / 110f;          // pixel bản vẽ → unit
        private const float PixelsPerUnit = 1.25f / Scale; // ảnh xuất ra to gấp 1.25 bản vẽ

        private static readonly Color Cyan = new Color(0.45f, 0.85f, 1f);

        [MenuItem("Invasion/Dựng lại trạm an toàn (Station)")]
        public static void BuildFromMenu() => Build();

        public static GameObject Build()
        {
            // Pivot tính theo gốc bản vẽ: giữa trạm, sát mặt đất (glow/bubble: tâm ảnh).
            var body = Import("station_body", new Vector2(0.5f, 24f / 704f));
            var pylon = Import("station_pylon", new Vector2(0.5f, 24f / 424f));
            var shieldSprite = Import("station_shield", new Vector2(0.5f, 11f / 864f));
            var flashSprite = Import("station_flash", new Vector2(0.5f, 11f / 864f));
            var glow = Import("station_glow", new Vector2(0.5f, 0.5f));
            var bubble = Import("station_bubble", new Vector2(0.5f, 0.5f));

            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
            var root = exists ? PrefabUtility.LoadPrefabContents(PrefabPath) : new GameObject("Station");

            while (root.transform.childCount > 0) Object.DestroyImmediate(root.transform.GetChild(0).gameObject);

            var area = root.GetComponent<PolygonCollider2D>();
            if (area == null) area = root.AddComponent<PolygonCollider2D>();
            var oldBox = root.GetComponent<BoxCollider2D>();
            if (oldBox != null) Object.DestroyImmediate(oldBox);
            area.isTrigger = true;
            area.pathCount = 1;
            area.SetPath(0, ShieldOutline());

            var zone = root.GetComponent<SafeZone>();
            if (zone == null) zone = root.AddComponent<SafeZone>();
            var checkpoint = root.GetComponent<Checkpoint>();
            if (checkpoint == null) checkpoint = root.AddComponent<Checkpoint>();

            // Hình: lá chắn sau cùng, trạm trước lá chắn, chân trạm khuất sau nền đất (order 0), nhân vật (10) phía trước.
            var shield = Sprite(root, "Shield", shieldSprite, Vector2.zero, -8);
            var flash = Sprite(root, "ShieldFlash", flashSprite, Vector2.zero, -7);
            flash.color = new Color(1f, 1f, 1f, 0f);
            Sprite(root, "Fortress", body, Vector2.zero, -5);

            var glows = new List<Object>();
            var lights = new List<Object>();
            foreach (int side in new[] { -1, 1 })
            {
                string suffix = side < 0 ? "L" : "R";
                Sprite(root, "Pylon_" + suffix, pylon, new Vector2(side * 690f, 0f), -4).flipX = side > 0;
                var crystal = Sprite(root, "PylonGlow_" + suffix, glow, new Vector2(side * 690f, 302f), -3);
                glows.Add(crystal);
                lights.Add(PointLight(crystal.gameObject, 0.6f, 2.5f));
            }

            var door = new GameObject("Door");
            Place(door, root, new Vector2(0f, 165f));
            var doorArea = door.AddComponent<BoxCollider2D>();
            doorArea.isTrigger = true;
            doorArea.size = new Vector2(2f, 2.2f);
            lights.Add(PointLight(door, 0.5f, 3f));
            Set(door.AddComponent<StationDoor>(), "zone", zone);

            var respawn = new GameObject("RespawnPoint");
            Place(respawn, root, new Vector2(0f, 190f));
            Set(checkpoint, "respawnPoint", respawn.transform);

            var view = root.GetComponent<StationShield>();
            if (view == null) view = root.AddComponent<StationShield>();
            Set(view, "zone", zone);
            Set(view, "shield", shield);
            Set(view, "flash", flash);
            Set(view, "bubbles", Bubbles(root, bubble));
            SetArray(view, "glows", glows);
            SetArray(view, "lights", lights);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (exists) PrefabUtility.UnloadPrefabContents(root);
            else Object.DestroyImmediate(root);
            Debug.Log("[StationBuilder] Đã dựng " + PrefabPath);
            return prefab;
        }

        private static Sprite Import(string name, Vector2 pivot)
        {
            string path = $"{ArtDir}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Đường viền lá chắn, cùng công thức với hình station_shield.</summary>
        private static Vector2[] ShieldOutline()
        {
            const int steps = 32;
            var points = new List<Vector2> { ToLocal(new Vector2(-700f, 0f)) };
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.PI * (1f - i / (float)steps);
                float cos = Mathf.Cos(angle), sin = Mathf.Abs(Mathf.Sin(angle));
                points.Add(ToLocal(new Vector2(
                    Mathf.Sign(cos) * Mathf.Pow(Mathf.Abs(cos), 0.76f) * 700f,
                    40f + Mathf.Pow(sin, 0.8f) * 765f)));
            }
            points.Add(ToLocal(new Vector2(700f, 0f)));
            return points.ToArray();
        }

        private static Vector2 ToLocal(Vector2 drawing) => drawing * Scale + new Vector2(0f, GroundY);

        private static void Place(GameObject go, GameObject root, Vector2 drawing)
        {
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = ToLocal(drawing);
        }

        private static SpriteRenderer Sprite(GameObject root, string name, Sprite sprite, Vector2 drawing, int order)
        {
            var go = new GameObject(name);
            Place(go, root, drawing);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        private static Light2D PointLight(GameObject go, float intensity, float radius)
        {
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = Cyan;
            light.intensity = intensity;
            light.pointLightInnerRadius = 0.2f;
            light.pointLightOuterRadius = radius;
            return light;
        }

        private static ParticleSystem Bubbles(GameObject root, Sprite sprite)
        {
            var go = new GameObject("Bubbles");
            Place(go, root, new Vector2(0f, 60f));
            var system = go.AddComponent<ParticleSystem>();

            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.18f);
            main.maxParticles = 60;
            main.prewarm = true;

            var emission = system.emission;
            emission.rateOverTime = 9f;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(6.4f, 0.3f, 0f);

            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0.9f, 0.8f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var sheet = system.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Sprites;
            sheet.AddSprite(sprite);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterial);
            renderer.sortingOrder = -2;
            return system;
        }

        private static void Set(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string property, List<Object> values)
        {
            var so = new SerializedObject(target);
            var array = so.FindProperty(property);
            array.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
