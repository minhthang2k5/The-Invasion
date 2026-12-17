using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // UI-BASE-01: cửa khoang bên trong trạm, bấm E để mặc lại chân vịt và ra biển.
    public class StationExit : InteractableBase
    {
        [SerializeField] private StationInterior interior;

        public override string Prompt => "[E] Ra ngoài";

        public override void Interact(PlayerInteractor player)
        {
            var target = interior != null ? interior : StationInterior.Current;
            if (target != null) target.Exit();
        }
    }
}
