using UnityEngine.EventSystems;

namespace Invasion.UI
{
    /// <summary>Màn có lưới ô vật phẩm (hành trang, kho trạm): nhận rê chuột / bấm từ InventorySlotView.</summary>
    public interface ISlotGridOwner
    {
        /// <summary>Rê chuột vào ô.</summary>
        void Select(int index);

        /// <summary>Bấm vào ô (chuột trái/phải, có thể giữ Shift).</summary>
        void ClickSlot(int index, PointerEventData eventData);
    }
}
