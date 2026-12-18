using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Invasion.UI
{
    // UI-BASE-01: báo khi chuột vào/ra một phần tử UI (dùng để xem trước chỉ số khi rê lên nút ở máy nâng cấp).
    public class PointerHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action Entered;
        public Action Exited;

        public void OnPointerEnter(PointerEventData eventData) => Entered?.Invoke();

        public void OnPointerExit(PointerEventData eventData) => Exited?.Invoke();

        private void OnDisable() => Exited?.Invoke();
    }
}
