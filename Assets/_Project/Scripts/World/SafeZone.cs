using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // MEC-03: vùng an toàn (trạm A/B). Trong vùng: không mất oxy và oxy hồi dần tới đầy.
    // Thường đặt chung GameObject với Checkpoint để trạm vừa hồi oxy vừa là điểm hồi sinh.
    [RequireComponent(typeof(Collider2D))]
    public class SafeZone : MonoBehaviour
    {
        [Tooltip("Tắt nếu trạm còn bị chiếm (vd trạm B trước khi hạ boss).")]
        [SerializeField] private bool isActive = true;

        private PlayerOxygen playerInside;

        public bool IsActive => isActive;

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        /// <summary>Bật/tắt vùng an toàn (vd trạm B mở sau khi hạ boss).</summary>
        public void SetActive(bool active)
        {
            if (isActive == active) return;
            isActive = active;
            if (playerInside == null) return;
            if (active) playerInside.EnterSafeZone();
            else playerInside.ExitSafeZone();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var oxygen = PlayerLookup.Get<PlayerOxygen>(other);
            if (oxygen == null || playerInside == oxygen) return;
            playerInside = oxygen;
            if (isActive) oxygen.EnterSafeZone();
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
