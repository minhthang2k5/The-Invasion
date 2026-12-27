using Invasion.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Invasion.Core
{
    /// <summary>
    /// Menu gỡ lỗi (GDD 4.12): F1 bật/tắt. Chỉ có trong Editor / Development Build, không xuất hiện ở bản nộp.
    /// </summary>
    public class DebugMenu : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private bool visible;
        private PlayerHealth health;
        private PlayerOxygen oxygen;
        private Inventory inventory;
        private PlayerProgression progression;
        private PlayerEquipment equipment;

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) visible = !visible;
        }

        private void OnGUI()
        {
            if (!visible) return;
            if (health == null) health = FindAnyObjectByType<PlayerHealth>();
            if (oxygen == null && health != null) oxygen = health.GetComponent<PlayerOxygen>();
            if (inventory == null && health != null) inventory = health.GetComponent<Inventory>();
            if (progression == null && health != null) progression = health.GetComponent<PlayerProgression>();
            if (equipment == null && health != null) equipment = health.GetComponent<PlayerEquipment>();

            GUILayout.BeginArea(new Rect(Screen.width - 260, 20, 240, 640), "DEBUG (F1)", GUI.skin.window);
            if (oxygen != null)
            {
                if (GUILayout.Button("Đầy oxy")) oxygen.Refill();
                oxygen.InfiniteOxygen = GUILayout.Toggle(oxygen.InfiniteOxygen, "Oxy vô hạn");
            }
            if (health != null)
            {
                health.GodMode = GUILayout.Toggle(health.GodMode, "Bất tử");
                if (GUILayout.Button("Hồi đầy máu")) health.Heal(health.Max);
                if (GUILayout.Button("Tự sát (test hồi sinh)")) health.Kill();
            }
            if (inventory != null && inventory.Database != null)
            {
                GUILayout.Space(8);
                if (GUILayout.Button("Túi: +5 mỗi loại vật phẩm"))
                    foreach (var item in inventory.Database.items)
                        if (item != null) inventory.TryAdd(item, Mathf.Min(5, item.maxStack));
                if (GUILayout.Button("Túi: đổ đầy (test túi đầy)")) inventory.DebugFill();
                if (GUILayout.Button("Túi: xóa sạch")) inventory.DebugClear();
            }
            if (progression != null && progression.Config != null)
            {
                GUILayout.Space(8);
                GUILayout.Label($"Cấp {progression.Level} · {progression.Xp} XP · {progression.SkillPoints} điểm");
                if (GUILayout.Button("+50 XP")) progression.DebugAddXp(50);
                if (GUILayout.Button("Kỹ năng: trả lại điểm")) progression.DebugResetSkills();
                if (GUILayout.Button("XP: về 0 (quái cho XP lại)")) progression.DebugResetAll();
            }
            if (equipment != null && equipment.Config != null && inventory != null && inventory.Database != null)
            {
                GUILayout.Space(8);
                if (GUILayout.Button("Túi: +20 kim loại & đá, vật phẩm đặc biệt"))
                    foreach (var item in inventory.Database.items)
                        if (item != null && (item.kind == Invasion.Data.ItemKind.Metal || item.kind == Invasion.Data.ItemKind.Gem
                                             || item.kind == Invasion.Data.ItemKind.BossItem || item.kind == Invasion.Data.ItemKind.Special))
                            inventory.TryAdd(item, Mathf.Min(20, item.maxStack));
                if (GUILayout.Button("Trang bị: về mặc định")) equipment.DebugReset();
            }
            GUILayout.Space(8);
            if (GUILayout.Button("Xóa bản lưu"))
            {
                GameProgress.NewGame();
                if (progression != null) progression.Refresh();
                if (equipment != null) equipment.Refresh();
            }
            GUILayout.Label($"Save: {SaveSystem.SavePath}");
            GUILayout.EndArea();
        }
#endif
    }
}
