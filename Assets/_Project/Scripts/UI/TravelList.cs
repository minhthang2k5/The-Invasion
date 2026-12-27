using System;
using System.Collections.Generic;
using Invasion.Data;
using Invasion.World;
using UnityEngine;

namespace Invasion.UI
{
    // UI-TRAVEL-01: danh sách nơi đến của tàu ngầm, dùng chung cho màn ở bãi đáp và tab Tàu ngầm trong hành trang.
    public class TravelList : MonoBehaviour
    {
        [SerializeField] private TravelRowView rowTemplate;
        [Tooltip("Chữ ở cuối dòng khi đi được.")]
        [SerializeField] private string readyText = "Khởi hành";

        private readonly List<TravelRowView> rows = new List<TravelRowView>();

        public event Action<SubmarineConfig.Destination> Chosen;

        private void Awake() => rowTemplate.gameObject.SetActive(false);

        /// <param name="blocked">true = tàu không đi được lúc này: mọi dòng đều mờ.</param>
        /// <returns>Dòng đầu tiên đi được, null nếu không có.</returns>
        public TravelRowView Show(SubmarineTravel travel, bool blocked = false)
        {
            foreach (TravelRowView row in rows) Destroy(row.gameObject);
            rows.Clear();
            TravelRowView first = null;
            foreach (SubmarineConfig.Destination destination in travel.Config.destinations)
            {
                SubmarineTravel.State state = travel.StateOf(destination);
                bool ready = state == SubmarineTravel.State.Ready && !blocked;
                string text = state switch
                {
                    SubmarineTravel.State.Future => "Sắp mở",
                    SubmarineTravel.State.Here => "Đang ở đây",
                    SubmarineTravel.State.Locked => "Chưa khám phá",
                    _ => blocked ? "Không gọi được" : readyText,
                };
                TravelRowView row = Instantiate(rowTemplate, rowTemplate.transform.parent);
                row.gameObject.SetActive(true);
                row.Show(destination.title, destination.subtitle, text, ready);
                row.Clicked += () => Chosen?.Invoke(destination);
                rows.Add(row);
                if (ready && first == null) first = row;
            }
            return first;
        }
    }
}
