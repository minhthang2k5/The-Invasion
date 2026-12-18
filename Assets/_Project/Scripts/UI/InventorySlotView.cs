using Invasion.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Invasion.UI
{
    // UI-BASE-01: một ô trong lưới hành trang / kho trạm. Rê chuột hoặc bấm để chọn; màn chủ (ISlotGridOwner) xử lý.
    public class InventorySlotView : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        [SerializeField] private Image frame;
        [SerializeField] private Image icon;
        [SerializeField] private Image glow;
        [SerializeField] private GameObject countBadge;
        [SerializeField] private TMP_Text countText;

        private ISlotGridOwner owner;
        private int index;

        public void Bind(ISlotGridOwner screen, int slotIndex)
        {
            owner = screen;
            index = slotIndex;
        }

        public void Show(InventorySlot slot, bool selected, Sprite normalFrame, Sprite selectedFrame)
        {
            frame.sprite = selected ? selectedFrame : normalFrame;
            bool hasItem = !slot.IsEmpty;
            icon.enabled = hasItem && slot.item.icon != null;
            if (hasItem) icon.sprite = slot.item.icon;
            if (glow != null)
            {
                glow.enabled = hasItem;
                if (hasItem)
                {
                    Color c = slot.item.accentColor;
                    c.a = selected ? 0.75f : 0.45f;
                    glow.color = c;
                }
            }
            bool showCount = hasItem && slot.count > 1;
            if (countBadge != null) countBadge.SetActive(showCount);
            countText.text = showCount ? slot.count.ToString() : "";
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (owner != null) owner.Select(index);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (owner != null) owner.ClickSlot(index, eventData);
        }
    }
}
