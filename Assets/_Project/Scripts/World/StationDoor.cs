using Invasion.Core;
using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // MEC-02 / UI-BASE-01: cửa trạm, bấm E để vào bên trong (StationInterior: đi bộ, hòm đồ, máy nâng cấp).
    // Ra khỏi trạm thì người chơi trở lại đúng chỗ exitPoint của cửa này.
    public class StationDoor : InteractableBase
    {
        [SerializeField] private SafeZone zone;
        [Tooltip("Prefab nội thất trạm (dùng chung mọi trạm). Menu Invasion/B/7 tự gán.")]
        [SerializeField] private StationInterior interiorPrefab;
        [Tooltip("Chỗ người chơi xuất hiện khi ra khỏi trạm. Trống = ngay tại cửa.")]
        [SerializeField] private Transform exitPoint;
        [Tooltip("Tên hiện trên màn tối khi vào, vd \"TRẠM A\".")]
        [SerializeField] private string stationName = "TRẠM AN TOÀN";
        [SerializeField] private string stationSubtitle = "Căn cứ nghiên cứu dưới biển";

        public override string Prompt => zone.IsActive ? "[E] Vào trạm" : "Trạm đang bị chiếm";

        public override void Interact(PlayerInteractor player)
        {
            if (!zone.IsActive)
            {
                GameEvents.RaiseToast("Trạm đang bị chiếm", ToastKind.Warning);
                return;
            }

            var interior = StationInterior.GetOrCreate(interiorPrefab);
            if (interior == null)
            {
                Debug.LogWarning("[StationDoor] Chưa có phòng bên trong trạm – chạy menu Invasion/B/7. Dựng bên trong trạm + nâng cấp trang bị.");
                GameEvents.RaiseToast("Bên trong trạm chưa mở", ToastKind.Warning);
                return;
            }
            Vector2 exit = exitPoint != null ? exitPoint.position : transform.position;
            interior.Enter(player, exit, stationName, stationSubtitle);
        }
    }
}
