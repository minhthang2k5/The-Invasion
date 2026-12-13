using System;
using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // MEC-03: vùng an toàn (trạm A/B). Vừa vào vùng: oxy đầy ngay; trong vùng: không mất oxy.
    // Thường đặt chung GameObject với Checkpoint để trạm vừa hồi oxy vừa là điểm hồi sinh.
    [RequireComponent(typeof(Collider2D))]
    public class SafeZone : MonoBehaviour
    {
        [Tooltip("Tắt nếu trạm còn bị chiếm (vd trạm B trước khi hạ boss).")]
        [SerializeField] private bool isActive = true;

        private PlayerOxygen playerInside;

        public bool IsActive => isActive;

        /// <summary>Người chơi vừa bơi vào vùng đang hoạt động (cho hiệu ứng lá chắn).</summary>
        public event Action PlayerEntered;
        public event Action<bool> ActiveChanged;

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        /// <summary>Bật/tắt vùng an toàn (vd trạm B mở sau khi hạ boss).</summary>
        public void SetActive(bool active)
        {
            if (isActive == active) return;
            isActive = active;
            ActiveChanged?.Invoke(active);
            if (playerInside == null) return;
            if (active) EnterZone(playerInside);
            else playerInside.ExitSafeZone();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var oxygen = PlayerLookup.Get<PlayerOxygen>(other);
            if (oxygen == null || playerInside == oxygen) return;
            playerInside = oxygen;
            if (isActive) EnterZone(oxygen);
        }

        private void EnterZone(PlayerOxygen oxygen)
        {
            oxygen.EnterSafeZone();
            PlayerEntered?.Invoke();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            var oxygen = PlayerLookup.Get<PlayerOxygen>(other);
            if (oxygen == null || playerInside != oxygen) return;
            if (isActive) oxygen.ExitSafeZone();
            playerInside = null;
        }

        private void OnDisable()
        {
            if (playerInside != null && isActive) playerInside.ExitSafeZone();
            playerInside = null;
        }
    }
}
