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

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) visible = !visible;
        }

        private void OnGUI()
        {
            if (!visible) return;
            if (health == null) health = FindAnyObjectByType<PlayerHealth>();
            if (oxygen == null && health != null) oxygen = health.GetComponent<PlayerOxygen>();

            GUILayout.BeginArea(new Rect(Screen.width - 260, 20, 240, 320), "DEBUG (F1)", GUI.skin.window);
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
            GUILayout.Space(8);
            if (GUILayout.Button("Xóa bản lưu")) GameProgress.NewGame();
            GUILayout.Label($"Save: {SaveSystem.SavePath}");
            GUILayout.EndArea();
        }
#endif
    }
}
