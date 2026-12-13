using Invasion.Core;
using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // MEC-02: cửa trạm, bấm E để vào. Bên trong trạm làm sau: chuyển cảnh/khu đặt trong Interact().
    public class StationDoor : InteractableBase
    {
        [SerializeField] private SafeZone zone;

        public override string Prompt => zone.IsActive ? "[E] Vào trạm" : "Trạm đang bị chiếm";

        public override void Interact(PlayerInteractor player)
        {
            if (!zone.IsActive)
            {
                GameEvents.RaiseToast("Trạm đang bị chiếm", ToastKind.Warning);
                return;
            }

            // TODO: vào bên trong trạm (nâng cấp, hành trang, hội thoại bộ đàm).
            GameEvents.RaiseToast("Bên trong trạm chưa mở", ToastKind.Warning);
        }
    }
}
