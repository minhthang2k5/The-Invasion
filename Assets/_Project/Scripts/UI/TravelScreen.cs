using System.Collections.Generic;
using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using Invasion.World;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    // UI-TRAVEL-01: màn chọn nơi đến của tàu ngầm. Mở = tạm dừng game; Esc hoặc nút Đóng để đóng.
    // Khu chưa tới lần nào bị khóa, bấm vào chỉ báo lý do.
    public class TravelScreen : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform list;
        [SerializeField] private TravelRowView rowTemplate;
        [SerializeField] private Button closeButton;

        private readonly List<TravelRowView> rows = new List<TravelRowView>();
        private SubmarineDock dock;
        private PlayerInteractor player;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            root.SetActive(false);
            rowTemplate.gameObject.SetActive(false);
            closeButton.onClick.AddListener(Close);
        }

        private void OnEnable() => GameEvents.PauseChanged += OnPauseChanged;
        private void OnDisable() => GameEvents.PauseChanged -= OnPauseChanged;

        public void Open(SubmarineDock from, PlayerInteractor who)
        {
            var gm = GameManager.Instance;
            if (IsOpen || gm == null || gm.IsPaused || Time.timeScale == 0f) return;
            dock = from;
            player = who;
            IsOpen = true;
            root.SetActive(true);
            gm.SetPaused(true, showPauseMenu: false);

            foreach (TravelRowView row in rows) Destroy(row.gameObject);
            rows.Clear();
            TravelRowView first = null;
            foreach (SubmarineConfig.Destination destination in dock.Config.destinations)
            {
                TravelRowView row = Instantiate(rowTemplate, list);
                row.gameObject.SetActive(true);
                bool unlocked = dock.IsUnlocked(destination);
                bool future = string.IsNullOrEmpty(destination.zoneId);
                row.Show(destination.title, destination.subtitle, unlocked ? "Khởi hành" : future ? "Sắp mở" : "Chưa khám phá", unlocked);
                row.Clicked += () => Choose(destination);
                rows.Add(row);
                if (unlocked && first == null) first = row;
            }
            UIHelpers.Select(first != null ? first.Button : closeButton);
        }

        private void Choose(SubmarineConfig.Destination destination)
        {
            if (!IsOpen) return;
            if (!dock.IsUnlocked(destination))
            {
                GameEvents.RaiseToast(string.IsNullOrEmpty(destination.zoneId)
                    ? "Vùng biển này chưa mở"
                    : $"Bơi tới {destination.title} một lần rồi mới đi tàu được", ToastKind.Warning);
                return;
            }
            Close();
            dock.Travel(destination, player);
        }

        public void Close()
        {
            if (!IsOpen) return;
            if (GameManager.Instance != null) GameManager.Instance.SetPaused(false); // → OnPauseChanged(false) ẩn màn
            else Hide();
        }

        private void OnPauseChanged(bool paused)
        {
            if (!paused) Hide();
        }

        private void Hide()
        {
            IsOpen = false;
            root.SetActive(false);
        }
    }
}
