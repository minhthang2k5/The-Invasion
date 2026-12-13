using Invasion.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// UI-PAUSE-01 (GDD 9.2): menu tạm dừng (Esc). Tiếp tục, Hành trang & mục tiêu, Điều khiển, Cài đặt, Về menu chính.
    /// Hiện khi GameManager tạm dừng với ShowPauseMenu (hành trang Tab tạm dừng nhưng tự vẽ giao diện riêng).
    /// Esc lần nữa (GameManager) là tiếp tục chơi, kể cả khi đang ở màn con.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button inventoryButton;
        [SerializeField] private Button controlsButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Màn con")]
        [SerializeField] private SettingsScreen settings;
        [SerializeField] private InfoPanel controls;
        [SerializeField] private ConfirmDialog confirm;

        [SerializeField] private string mainMenuScene = "MainMenu";

        private Button lastFocus;

        private void Awake()
        {
            root.SetActive(false);
            resumeButton.onClick.AddListener(Resume);
            inventoryButton.onClick.AddListener(OpenInventory);
            controlsButton.onClick.AddListener(() => OpenChild(controlsButton, controls.Open));
            settingsButton.onClick.AddListener(() => OpenChild(settingsButton, settings.Open));
            mainMenuButton.onClick.AddListener(AskMainMenu);
            settings.Closed += ShowMain;
            controls.Closed += ShowMain;
        }

        private void Start() => UIHelpers.EnsureEventSystem();

        private void OnEnable() => GameEvents.PauseChanged += OnPauseChanged;
        private void OnDisable() => GameEvents.PauseChanged -= OnPauseChanged;

        private void OnPauseChanged(bool paused)
        {
            var gm = GameManager.Instance;
            if (paused && gm != null && gm.ShowPauseMenu)
            {
                root.SetActive(true);
                lastFocus = resumeButton;
                ShowMain();
            }
            else HideAll();
        }

        private void HideAll()
        {
            if (!root.activeSelf) return;
            confirm.Close();
            if (settings.IsOpen) settings.Close(); // ghi cài đặt
            if (controls.IsOpen) controls.Close();
            root.SetActive(false);
        }

        private void ShowMain()
        {
            if (!root.activeSelf) return;
            mainPanel.SetActive(true);
            UIHelpers.Select(lastFocus);
        }

        private void OpenChild(Button from, System.Action open)
        {
            lastFocus = from;
            mainPanel.SetActive(false);
            open();
        }

        private void Resume()
        {
            if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
        }

        private void OpenInventory()
        {
            var inventory = FindAnyObjectByType<InventoryScreen>();
            if (inventory == null)
            {
                GameEvents.RaiseToast("Màn này chưa có hành trang", ToastKind.Warning);
                return;
            }
            Resume(); // hành trang tự tạm dừng lại, không hiện menu này
            inventory.Open();
        }

        private void AskMainMenu()
        {
            lastFocus = mainMenuButton;
            confirm.Show("Về menu chính?", "Tiến độ từ checkpoint gần nhất tới giờ sẽ mất.", "Về menu", () =>
            {
                if (!Application.CanStreamedLevelBeLoaded(mainMenuScene))
                {
                    GameEvents.RaiseToast($"Không tìm thấy scene {mainMenuScene} trong Build Profiles", ToastKind.Warning);
                    return;
                }
                Time.timeScale = 1f;
                SceneManager.LoadScene(mainMenuScene);
            });
        }
    }
}
