using Invasion.Core;
using Invasion.Data;
using Invasion.World;
using TMPro;
using UnityEngine;

namespace Invasion.UI
{
    // UI-TRAVEL-01: tab Tàu ngầm trong hành trang (Tab): gọi tàu tới rước ngay chỗ đang đứng rồi đi thẳng tới khu đã chọn.
    public class SubmarinePanel : MonoBehaviour
    {
        [SerializeField] private InventoryScreen screen;
        [SerializeField] private TravelList list;
        [SerializeField] private TMP_Text status;
        [SerializeField] private Color readyColor = new Color(0.49f, 0.95f, 0.6f);
        [SerializeField] private Color blockedColor = new Color(1f, 0.6f, 0.45f);

        private SubmarineTravel travel;

        private void Awake() => list.Chosen += Choose;

        private void OnEnable()
        {
            if (travel == null) travel = FindAnyObjectByType<SubmarineTravel>();
            if (travel == null) return;
            string problem = travel.PickupProblem();
            status.text = problem ?? "Tàu tới rước được ở đây. Chọn nơi muốn đến.";
            status.color = problem == null ? readyColor : blockedColor;
            list.Show(travel, blocked: problem != null);
        }

        private void Choose(SubmarineConfig.Destination destination)
        {
            string problem = travel.PickupProblem();
            if (problem != null)
            {
                GameEvents.RaiseToast(problem, ToastKind.Warning);
                return;
            }
            if (!travel.CheckDestination(destination)) return;
            screen.Close();
            travel.CallPickup(destination);
        }
    }
}
