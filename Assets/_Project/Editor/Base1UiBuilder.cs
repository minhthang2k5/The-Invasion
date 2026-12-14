using Invasion.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>
    /// Gắn giao diện chơi vào Base1: hành trang (Tab), thanh XP, thông báo, menu tạm dừng (Esc), cảnh báo hết oxy và rơi đồ.
    /// Chỉ thêm thứ còn thiếu, chạy lại nhiều lần không sao. Zone1Builder gọi sau khi dựng lại Base1.
    /// </summary>
    public static class Base1UiBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Base1.unity";

        [MenuItem("Invasion/Màn chơi/Gắn giao diện vào Base1")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            string[] prefabs =
            {
                "Assets/_Project/Prefabs/UI/InventoryScreen.prefab",
                NoticeHudBuilder.PrefabPath,
                ProgressionBuilder.HudPrefabPath,
                MenuBuilder.PausePrefabPath,
                OxygenWarningBuilder.PrefabPath,
            };
            foreach (string path in prefabs)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) Debug.LogWarning($"[Base1UiBuilder] Thiếu {path}");
                else if (GameObject.Find(prefab.name) == null) PrefabUtility.InstantiatePrefab(prefab, scene);
            }

            if (Object.FindAnyObjectByType<LootDropper>() == null)
                LootBuilder.AddDropper();
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Base1UiBuilder] Xong.");
        }
    }
}
