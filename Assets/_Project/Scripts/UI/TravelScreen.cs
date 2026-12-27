using Invasion.Core;
using Invasion.Data;
using Invasion.World;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    // UI-TRAVEL-01: màn chọn nơi đến khi lên tàu ở bãi đáp. Mở = tạm dừng game; Esc hoặc nút Đóng để đóng.
    // Khu chưa tới lần nào bị khóa, bấm vào chỉ báo lý do.
    public class TravelScreen : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TravelList list;
        [SerializeField] private Button closeButton;

        private SubmarineDock dock;
        private SubmarineTravel travel;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            root.SetActive(false);
            closeButton.onClick.AddListener(Close);
            list.Chosen += Choose;
        }

        private void OnEnable() => GameEvents.PauseChanged += OnPauseChanged;
        private void OnDisable() => GameEvents.PauseChanged -= OnPauseChanged;

        public void Open(SubmarineDock from, SubmarineTravel with)
        {
            var gm = GameManager.Instance;
            if (IsOpen || gm == null || gm.IsPaused || Time.timeScale == 0f) return;
            dock = from;
            travel = with;
            IsOpen = true;
            root.SetActive(true);
            gm.SetPaused(true, showPauseMenu: false);
            TravelRowView first = list.Show(travel);
            UIHelpers.Select(first != null ? first.Button : closeButton);
        }

        private void Choose(SubmarineConfig.Destination destination)
        {
            if (!IsOpen || !travel.CheckDestination(destination)) return;
            Close();
            travel.DepartFromDock(destination, dock.Submarine);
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
