using Invasion.Player;
using Invasion.UI;
using UnityEngine;

namespace Invasion.World
{
    // UI-TRAVEL-01: tàu ngầm đậu ở bãi đáp cạnh trạm. Bấm E mở màn chọn khu (TravelScreen), SubmarineTravel lo cảnh tàu chạy.
    public class SubmarineDock : InteractableBase
    {
        [SerializeField] private TravelScreen screenPrefab;
        [SerializeField] private Submarine submarine;

        private TravelScreen screen;
        private SubmarineTravel travel;

        public Submarine Submarine => submarine;
        public override string Prompt => "[E] Lên tàu ngầm";
        public override bool IsAvailable => travel == null || !travel.IsTravelling;

        public override void Interact(PlayerInteractor player)
        {
            travel = player.GetComponent<SubmarineTravel>();
            if (travel == null || travel.IsTravelling) return;
            if (screen == null)
            {
                screen = FindAnyObjectByType<TravelScreen>();
                if (screen == null) screen = Instantiate(screenPrefab);
            }
            screen.Open(this, travel);
        }
    }
}
