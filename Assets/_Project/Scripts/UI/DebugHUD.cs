using System.Collections.Generic;
using Invasion.Core;
using Invasion.Player;
using UnityEngine;

namespace Invasion.UI
{
    /// <summary>
    /// HUD TẠM bằng OnGUI để test prototype (UI-HUD-01): máu, oxy, dash, gợi ý tương tác, toast, pause.
    /// Người B thay bằng HUD uGUI + TextMeshPro, đọc cùng các property này.
    /// </summary>
    public class DebugHUD : MonoBehaviour
    {
        [SerializeField] private PlayerHealth health;
        [SerializeField] private PlayerOxygen oxygen;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private string objective = "Tới lối ra phía bên phải";

        private readonly List<(string text, float until)> toasts = new List<(string, float)>();
        private bool paused;
        private bool dead;
        private bool hasStatusHud; // StatusHUD (uGUI) đã vẽ máu/oxy/dash
        private bool hasNoticeHud; // PromptToastHUD (uGUI) đã vẽ gợi ý tương tác và thông báo
        private bool hasPauseMenu; // PauseMenu (uGUI) đã vẽ màn tạm dừng
        private bool hasObjectiveHud; // ObjectiveHUD (uGUI) đã vẽ mục tiêu và "Vùng an toàn"
        private bool hasXpHud;     // ProgressHUD (uGUI) đang chiếm góc trên trái
        private GUIStyle label, center, big;
        private Texture2D white;

        private void Awake()
        {
            if (string.IsNullOrEmpty(Objectives.Main)) Objectives.SetMain(objective);
            hasStatusHud = FindAnyObjectByType<StatusHUD>() != null;
            hasNoticeHud = FindAnyObjectByType<PromptToastHUD>() != null;
            hasPauseMenu = FindAnyObjectByType<PauseMenu>() != null;
            hasObjectiveHud = FindAnyObjectByType<ObjectiveHUD>() != null;
            hasXpHud = FindAnyObjectByType<XpBarHUD>() != null;
            var player = FindAnyObjectByType<PlayerHealth>();
            if (health == null) health = player;
            if (player != null)
            {
                if (oxygen == null) oxygen = player.GetComponent<PlayerOxygen>();
                if (movement == null) movement = player.GetComponent<PlayerMovement>();
                if (interactor == null) interactor = player.GetComponent<PlayerInteractor>();
            }
        }

        private void OnEnable()
        {
            GameEvents.Toast += OnToast;
            GameEvents.PauseChanged += OnPause;
            GameEvents.PlayerDied += OnDied;
            GameEvents.PlayerRespawned += OnRespawned;
        }

        private void OnDisable()
        {
            GameEvents.Toast -= OnToast;
            GameEvents.PauseChanged -= OnPause;
            GameEvents.PlayerDied -= OnDied;
            GameEvents.PlayerRespawned -= OnRespawned;
        }

        private void OnToast(string msg) => toasts.Add((msg, Time.unscaledTime + 2f));
        private void OnPause(bool p) => paused = p;
        private void OnDied() => dead = true;
        private void OnRespawned() => dead = false;

        private void EnsureStyles()
        {
            if (label != null) return;
            white = Texture2D.whiteTexture;
            label = new GUIStyle(GUI.skin.label) { fontSize = 18, normal = { textColor = Color.white } };
            center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            big = new GUIStyle(center) { fontSize = 40, fontStyle = FontStyle.Bold, richText = true };
        }

        private void OnGUI()
        {
            if (health == null || oxygen == null) return;
            // Màn khác (hành trang) đang tạm dừng game và tự vẽ giao diện: không vẽ đè.
            if (paused && GameManager.Instance != null && (!GameManager.Instance.ShowPauseMenu || hasPauseMenu)) return;
            EnsureStyles();

            // StatusHUD nằm góc dưới trái nên chữ mục tiêu lên góc trên.
            float left = 20f;
            float top = hasStatusHud ? 20f : 104f;
            if (!hasStatusHud) DrawStatusBars();
            if (hasXpHud)
            {
                // Khung cấp độ co theo chiều cao màn (khung chuẩn 1080, đáy nhãn điểm kỹ năng ở 142): chữ xếp ngay dưới.
                float scale = Screen.height / 1080f;
                left = 24f * scale;
                top = Mathf.Max(top, 152f * scale);
            }

            if (!hasObjectiveHud)
            {
                GUI.Label(new Rect(left, top, 600, 26), $"Mục tiêu: {Objectives.Main ?? objective}", label);
                if (oxygen.InSafeZone) GUI.Label(new Rect(left, top + 26, 300, 26), "● Vùng an toàn", label);
            }
            DrawOverlays();
        }

        private void DrawStatusBars()
        {
            // Máu
            DrawBar(new Rect(20, 20, 300, 22), health.Normalized, new Color(0.85f, 0.2f, 0.25f),
                $"Máu {Mathf.CeilToInt(health.Current)}/{Mathf.CeilToInt(health.Max)}");

            // Oxy: nhấp nháy khi thấp (có cả chữ, không chỉ dựa vào màu – GDD 9.1)
            bool blink = oxygen.IsLow && Mathf.PingPong(Time.unscaledTime * 3f, 1f) > 0.5f;
            Color oxyColor = oxygen.IsEmpty ? Color.red : blink ? new Color(1f, 0.6f, 0.1f) : new Color(0.3f, 0.8f, 1f);
            string oxyText = $"Oxy {Mathf.CeilToInt(oxygen.Normalized * 100)}%";
            if (oxygen.IsEmpty) oxyText += "  ⚠ HẾT OXY";
            else if (oxygen.IsLow) oxyText += "  ⚠ Oxy thấp";
            DrawBar(new Rect(20, 50, 300, 22), oxygen.Normalized, oxyColor, oxyText);

            // Dash
            if (movement != null)
                DrawBar(new Rect(20, 80, 140, 16), movement.DashReady01,
                    movement.DashReady ? new Color(0.4f, 1f, 0.5f) : Color.gray,
                    movement.DashReady ? "Dash sẵn sàng" : "Dash đang hồi");
        }

        private void DrawOverlays()
        {
            toasts.RemoveAll(t => t.until < Time.unscaledTime);
            if (!hasNoticeHud) // PromptToastHUD có trong scene thì nó vẽ phần này
            {
                // Gợi ý tương tác
                string prompt = interactor != null ? interactor.CurrentPrompt : null;
                if (!string.IsNullOrEmpty(prompt))
                    GUI.Label(new Rect(0, Screen.height * 0.7f, Screen.width, 30), prompt, center);

                // Toast
                for (int i = 0; i < toasts.Count; i++)
                    GUI.Label(new Rect(0, Screen.height * 0.25f + i * 28, Screen.width, 28), toasts[i].text, center);
            }

            if (dead) GUI.Label(new Rect(0, 0, Screen.width, Screen.height), "BẠN ĐÃ GỤC", big);
            if (paused)
            {
                GUI.color = new Color(0, 0, 0, 0.6f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), white);
                GUI.color = Color.white;
                GUI.Label(new Rect(0, 0, Screen.width, Screen.height), "TẠM DỪNG\n<size=18>Esc để tiếp tục</size>", big);
            }
        }

        private void DrawBar(Rect r, float value, Color fill, string text)
        {
            GUI.color = new Color(0, 0, 0, 0.6f);
            GUI.DrawTexture(r, white);
            GUI.color = fill;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value), r.height), white);
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 6, r.y - 1, r.width + 300, r.height + 4), text, label);
        }
    }
}
