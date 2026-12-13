using UnityEngine;
using UnityEngine.InputSystem;

namespace Invasion.Core
{
    /// <summary>
    /// Quản lý trạng thái chung của scene gameplay: tạm dừng (Esc) và nạp bản lưu khi vào scene.
    /// Tạm dừng = timeScale 0 → mọi timer dùng Time.deltaTime (oxy, AI, hồi điểm oxy) đóng băng (GDD 11.1).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Tooltip("Bật để đọc bản lưu (checkpoint, flag) khi scene bắt đầu.")]
        [SerializeField] private bool loadSaveOnStart = true;

        public bool IsPaused { get; private set; }
        /// <summary>false khi tạm dừng vì một màn hình khác (vd hành trang Tab): không vẽ màn "TẠM DỪNG".</summary>
        public bool ShowPauseMenu { get; private set; }

        private InputAction pauseAction;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;

            pauseAction = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            pauseAction.AddBinding("<Gamepad>/start");

            if (loadSaveOnStart) GameProgress.LoadFromDisk();
        }

        private void OnEnable() => pauseAction?.Enable();
        private void OnDisable() => pauseAction?.Disable();

        private void OnDestroy()
        {
            pauseAction?.Dispose();
            if (Instance == this)
            {
                Instance = null;
                Time.timeScale = 1f;
            }
        }

        private void Update()
        {
            if (pauseAction.WasPressedThisFrame()) SetPaused(!IsPaused);
        }

        /// <param name="showPauseMenu">false = màn hình khác (hành trang) tự vẽ giao diện; Esc vẫn bỏ tạm dừng.</param>
        public void SetPaused(bool paused, bool showPauseMenu = true)
        {
            if (IsPaused == paused) return;
            IsPaused = paused;
            ShowPauseMenu = paused && showPauseMenu;
            Time.timeScale = paused ? 0f : 1f;
            GameEvents.RaisePauseChanged(paused);
        }
    }
}
