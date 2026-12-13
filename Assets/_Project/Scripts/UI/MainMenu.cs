using Invasion.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// UI-MENU-01 (GDD 9.2): menu chính. Chơi mới (hỏi lại nếu đã có bản lưu), Tiếp tục (khóa khi chưa có bản lưu;
    /// đọc lỗi → báo, không tự chơi mới), Cài đặt, Điều khiển, Danh đề, Thoát.
    /// Esc / nút B tay cầm: đóng màn con đang mở.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button controlsButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private TMP_Text statusText;

        [Header("Màn con")]
        [SerializeField] private SettingsScreen settings;
        [SerializeField] private InfoPanel controls;
        [SerializeField] private InfoPanel credits;
        [SerializeField] private ConfirmDialog confirm;

        [Header("Scene")]
        [Tooltip("Scene bắt đầu khi chơi mới, và khi bản lưu không ghi scene.")]
        [SerializeField] private string firstScene = "Base1";

        private Button lastFocus;

        private void Start()
        {
            Time.timeScale = 1f;
            UIHelpers.EnsureEventSystem();
            newGameButton.onClick.AddListener(OnNewGame);
            continueButton.onClick.AddListener(OnContinue);
            settingsButton.onClick.AddListener(() => OpenChild(settingsButton, settings.Open));
            controlsButton.onClick.AddListener(() => OpenChild(controlsButton, controls.Open));
            creditsButton.onClick.AddListener(() => OpenChild(creditsButton, credits.Open));
            quitButton.onClick.AddListener(OnQuit);
            settings.Closed += ShowMain;
            controls.Closed += ShowMain;
            credits.Closed += ShowMain;

            continueButton.interactable = SaveSystem.HasSave;
            var continueLabel = continueButton.GetComponentInChildren<TMP_Text>();
            if (continueLabel != null) continueLabel.alpha = continueButton.interactable ? 1f : 0.4f;
            statusText.text = SaveSystem.HasSave ? "" : "Chưa có bản lưu – chọn Chơi mới";
            lastFocus = continueButton.interactable ? continueButton : newGameButton;
            ShowMain();
        }

        private void Update()
        {
            bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                        || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
            if (!back) return;
            if (confirm.IsOpen) confirm.Close();
            else if (settings.IsOpen) settings.Close();
            else if (controls.IsOpen) controls.Close();
            else if (credits.IsOpen) credits.Close();
        }

        private void OpenChild(Button from, System.Action open)
        {
            lastFocus = from;
            mainPanel.SetActive(false);
            open();
        }

        private void ShowMain()
        {
            mainPanel.SetActive(true);
            UIHelpers.Select(lastFocus);
        }

        private void OnNewGame()
        {
            lastFocus = newGameButton;
            if (SaveSystem.HasSave)
                confirm.Show("Chơi mới?", "Bản lưu hiện tại sẽ bị xóa và không lấy lại được.", "Chơi mới", StartNewGame);
            else
                StartNewGame();
        }

        private void StartNewGame()
        {
            if (!CanLoad(firstScene)) return;
            GameProgress.NewGame();
            SceneManager.LoadScene(firstScene);
        }

        private void OnContinue()
        {
            lastFocus = continueButton;
            if (!GameProgress.LoadFromDisk())
            {
                // GDD 9.2: không tự chơi mới khi bản lưu lỗi.
                statusText.text = "Không đọc được bản lưu (file hỏng hoặc bị xóa). Hãy chọn Chơi mới, hoặc thử lại.";
                return;
            }
            string scene = string.IsNullOrEmpty(GameProgress.Data.sceneName) ? firstScene : GameProgress.Data.sceneName;
            if (!CanLoad(scene)) return;
            SceneManager.LoadScene(scene);
        }

        private bool CanLoad(string scene)
        {
            if (Application.CanStreamedLevelBeLoaded(scene)) return true;
            statusText.text = $"Không tìm thấy màn \"{scene}\" – thêm scene vào Build Profiles.";
            return false;
        }

        private void OnQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
