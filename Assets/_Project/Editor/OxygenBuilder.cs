using Invasion.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Invasion.EditorTools
{
    /// <summary>ART: import frame trai oxy và gắn vào OxygenPoint.prefab.</summary>
    public static class OxygenBuilder
    {
        private const string Dir = "Assets/_Project/Art/Environment/OxygenClam";
        private const string PrefabPath = "Assets/_Project/Prefabs/Interactables/OxygenPoint.prefab";

        [MenuItem("Invasion/Môi trường/Gắn hình trai vào điểm oxy")]
        public static void Build()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var body = root.transform.Find("Visual").GetComponent<SpriteRenderer>();
                body.sprite = Frame("ready", 0);
                body.color = Color.white;
                body.transform.localScale = Vector3.one;
                body.sortingOrder = 5;

                Transform child = root.transform.Find("Ring");
                if (child == null)
                {
                    child = new GameObject("Ring").transform;
                    child.SetParent(root.transform, false);
                }
                var ring = child.GetComponent<SpriteRenderer>();
                if (ring == null) ring = child.gameObject.AddComponent<SpriteRenderer>();
                ring.sharedMaterial = body.sharedMaterial;
                ring.sprite = Frame("ring", 0);
                ring.sortingOrder = 4;

                var light = body.GetComponent<Light2D>();
                if (light != null) light.intensity = 0.4f; // đủ tỏa sáng mà không làm cháy hình

                var visual = root.GetComponent<OxygenPointVisual>();
                if (visual == null) visual = root.AddComponent<OxygenPointVisual>();
                var serialized = new SerializedObject(visual);
                serialized.FindProperty("body").objectReferenceValue = body;
                serialized.FindProperty("ring").objectReferenceValue = ring;
                Fill(serialized, "ready", "ready", 8);
                Fill(serialized, "use", "use", 6);
                Fill(serialized, "grow", "grow", 48);
                Fill(serialized, "open", "open", 6);
                Fill(serialized, "ringReady", "ring", 4);
                serialized.ApplyModifiedPropertiesWithoutUndo();

                // OxygenPoint tô màu hình theo trạng thái; hình mới tự mang màu nên để trắng.
                var point = new SerializedObject(root.GetComponent<OxygenPoint>());
                point.FindProperty("readyColor").colorValue = Color.white;
                point.FindProperty("rechargingColor").colorValue = Color.white;
                point.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[OxygenBuilder] Đã gắn hình trai vào điểm oxy.");
        }

        private static void Fill(SerializedObject target, string field, string anim, int count)
        {
            SerializedProperty array = target.FindProperty(field);
            array.arraySize = count;
            for (int i = 0; i < count; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = Frame(anim, i);
        }

        private static Sprite Frame(string anim, int i)
        {
            string path = $"{Dir}/oxy_clam_{anim}_{i:00}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single
                || !Mathf.Approximately(importer.spritePixelsPerUnit, 150f) || importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 150f;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
