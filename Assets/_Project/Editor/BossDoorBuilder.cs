using Invasion.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>
    /// LVL-B4-05: hai cửa mở bằng E có huy hiệu đinh ba xoay:
    ///  - cửa VÀO đại sảnh boss (BossDoor ở cuối Khu 4): tách ảnh cửa thành nền + hai cánh + huy hiệu, khoá lối vào cho tới khi cửa mở;
    ///  - cửa RA trong đại sảnh boss (BossHallExitDoor, sát mép trái): cùng kiểu, dẫn về Khu 4 (thay cho việc đụng vách là ra).
    /// Ảnh do Docs/ArtPreview/zone4/door_layers.py xuất. Chạy lại an toàn. Zone4Builder cũng gọi Apply() sau khi dựng Khu 4.
    /// </summary>
    public static class BossDoorBuilder
    {
        private const string Dir = "Assets/_Project/Art/Levels/Zone4";
        private const string ScenePath = "Assets/_Project/Scenes/Base1.unity";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const float Ppu = 90f;                     // cùng LayerPpu của Khu 4
        private const float CanvasH = 700f, CenterX = 240f, CanvasW = 480f;
        private const float HingeLeft = 104f, HingeRight = 376f;   // x bản lề trong ảnh cửa (px)
        private const float MedalY = 522f;                         // y tâm huy hiệu (px, từ trên xuống)
        private const float FloorY = -146f;
        private const float HallDoorX = 463.2f;            // đại sảnh boss nằm ở x 460..500; cửa ra sát mép trái

        private sealed class Sprites { public Sprite Base, LeafL, LeafR, Medal, Halo; }

        [MenuItem("Invasion/Màn chơi/Cửa đại sảnh boss: nhấn E để mở (cửa vào và cửa ra)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Cửa đại sảnh boss", "Hãy thoát Play mode trước khi chạy.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            if (Apply())
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        /// <summary>Làm việc trên scene đang mở. false nếu không dựng được cửa nào.</summary>
        public static bool Apply()
        {
            AssetDatabase.Refresh();
            var s = new Sprites
            {
                Base = Import("boss_door", new Vector2(0.5f, 0f)),
                LeafL = Import("boss_door_leaf_l", new Vector2(HingeLeft / CanvasW, 0f)),
                LeafR = Import("boss_door_leaf_r", new Vector2(HingeRight / CanvasW, 0f)),
                Medal = Import("boss_door_medal", new Vector2(0.5f, 0.5f)),
                Halo = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "/halo.png"),
            };
            if (s.Base == null || s.LeafL == null || s.LeafR == null || s.Medal == null)
            {
                Debug.LogError("[BossDoor] Thiếu ảnh cửa tách lớp: chạy door_layers.py (hoặc export.py) trong Docs/ArtPreview/zone4.");
                return false;
            }

            bool any = false;

            // ---- cửa VÀO (cuối Khu 4)
            SpriteRenderer entrance = null;
            foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (sr.gameObject.name == "BossDoor") { entrance = sr; break; }
            if (entrance != null)
            {
                entrance.sprite = s.Base;
                BuildGate(entrance, s, "BossDoorGate", "Transition_Khu4_Boss", "[E] Mở cửa đại sảnh");
                any = true;
            }
            else Debug.LogWarning("[BossDoor] Không thấy BossDoor (chạy 'Dựng Khu 4 vào Base1' trước).");

            // ---- cửa RA (trong đại sảnh boss)
            var hall = GameObject.Find("Khu4_Boss");
            if (hall != null)
            {
                var old = hall.transform.Find("BossHallExitDoor");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var go = new GameObject("BossHallExitDoor");
                go.transform.SetParent(hall.transform, false);
                go.transform.position = new Vector3(HallDoorX, FloorY, 0f);
                var door = go.AddComponent<SpriteRenderer>();
                door.sprite = s.Base;
                if (entrance != null)
                {
                    door.sortingLayerID = entrance.sortingLayerID;
                    door.sortingOrder = entrance.sortingOrder;
                    door.sharedMaterial = entrance.sharedMaterial;
                }
                else door.sortingOrder = -10;

                var exit = GameObject.Find("Transition_Boss_Khu4");
                if (exit != null)
                {
                    // Lối ra dời từ vách trái tới ngay trước cửa: chỉ đi qua được khi cửa đã mở.
                    exit.transform.position = new Vector3(HallDoorX, FloorY + 3.1f, 0f);
                    var box = exit.GetComponent<BoxCollider2D>();
                    if (box != null) box.size = new Vector2(1.6f, 6.2f);
                }
                BuildGate(door, s, "BossHallExitGate", "Transition_Boss_Khu4", "[E] Mở cửa ra ngoài");
                any = true;
            }
            else Debug.LogWarning("[BossDoor] Không thấy Khu4_Boss (đại sảnh) nên chưa dựng cửa ra.");

            // ---- gợi ý khi tới gần cửa vào: nhấn E
            foreach (var hint in Object.FindObjectsByType<HintZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var hs = new SerializedObject(hint);
                var message = hs.FindProperty("message");
                if (message.stringValue.Contains("Cửa đại sảnh boss"))
                {
                    message.stringValue = "Cửa đại sảnh boss: nhấn E để mở cửa gặp Vua người cá";
                    hs.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            if (any) Debug.Log("[BossDoor] Xong: cửa vào và cửa ra đại sảnh boss mở bằng E (huy hiệu đinh ba xoay một vòng, hai cánh mở).");
            return any;
        }

        // Dựng cụm đối tượng điều khiển một cửa: nền đã có sẵn (door), thêm vầng sáng, hai cánh, huy hiệu và BossDoorGate.
        private static void BuildGate(SpriteRenderer door, Sprites s, string gateName, string passageName, string prompt)
        {
            Transform parent = door.transform.parent;
            var old = parent != null ? parent.Find(gateName) : null;
            if (old != null) Object.DestroyImmediate(old.gameObject);

            Vector3 origin = door.transform.position;
            var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
            var root = new GameObject(gateName);
            root.transform.SetParent(parent, false);
            root.transform.position = origin + new Vector3(0f, 2.5f, 0f);
            var area = root.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(7f, 5f);
            var gate = root.AddComponent<BossDoorGate>();

            int order = door.sortingOrder;
            SpriteRenderer Make(string name, Sprite sprite, Vector3 at, int add, Material material = null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, true);
                go.transform.position = at;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingLayerID = door.sortingLayerID;
                sr.sortingOrder = order + add;
                sr.sharedMaterial = material != null ? material : door.sharedMaterial;
                return sr;
            }

            Vector3 medalAt = origin + new Vector3(0f, (CanvasH - MedalY) / Ppu, 0f);
            var light = Make("DoorLight", s.Halo, origin + new Vector3(0f, 3.0f, 0f), 1, unlit);
            light.transform.localScale = new Vector3(1.05f, 1.55f, 1f);
            light.color = new Color(0.55f, 0.97f, 0.9f, 0f);
            var left = Make("LeafL", s.LeafL, origin + new Vector3((HingeLeft - CenterX) / Ppu, 0f, 0f), 2);
            var right = Make("LeafR", s.LeafR, origin + new Vector3((HingeRight - CenterX) / Ppu, 0f, 0f), 2);
            var medalGlow = Make("MedalGlow", s.Halo, medalAt, 3, unlit);
            medalGlow.color = new Color(0.55f, 0.97f, 0.9f, 0f);
            var medal = Make("Medal", s.Medal, medalAt, 4);

            Collider2D passage = null;
            var transition = GameObject.Find(passageName);
            if (transition != null) passage = transition.GetComponent<Collider2D>();
            else Debug.LogWarning($"[BossDoor] Không thấy {passageName}: lối đi qua cửa sẽ không bị khoá.");

            var so = new SerializedObject(gate);
            so.FindProperty("medal").objectReferenceValue = medal.transform;
            so.FindProperty("medalRenderer").objectReferenceValue = medal;
            so.FindProperty("medalGlow").objectReferenceValue = medalGlow;
            so.FindProperty("leafLeft").objectReferenceValue = left.transform;
            so.FindProperty("leafRight").objectReferenceValue = right.transform;
            var leaves = so.FindProperty("leafRenderers");
            leaves.arraySize = 2;
            leaves.GetArrayElementAtIndex(0).objectReferenceValue = left;
            leaves.GetArrayElementAtIndex(1).objectReferenceValue = right;
            so.FindProperty("doorLight").objectReferenceValue = light;
            so.FindProperty("passage").objectReferenceValue = passage;
            so.FindProperty("prompt").stringValue = prompt;
            so.FindProperty("spinSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/boss_door_spin.wav");
            so.FindProperty("openSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/boss_door_open.wav");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Sprite Import(string name, Vector2 pivot)
        {
            string path = $"{Dir}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) return null;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = Ppu;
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
    }
}
