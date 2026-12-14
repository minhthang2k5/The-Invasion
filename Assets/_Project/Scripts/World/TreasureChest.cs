using Invasion.Core;
using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // LVL-B1-01: rương đơn giản ở nhánh phụ. Bấm E để mở, mở rồi thì giữ nguyên (lưu bằng cờ).
    // Phần thưởng nối với túi đồ sau (MEC-02).
    public class TreasureChest : InteractableBase
    {
        [Tooltip("Id duy nhất để lưu trạng thái đã mở.")]
        [SerializeField] private string id = "b1_z1_chest";
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private BubbleVents burst;

        private bool opened;

        public override string Prompt => "[E] Mở rương";
        public override bool IsAvailable => !opened;

        private void Start()
        {
            opened = GameProgress.HasFlag(id);
            Show();
        }

        public override void Interact(PlayerInteractor player)
        {
            if (opened) return;
            opened = true;
            GameProgress.SetFlag(id);
            GameEvents.RaiseToast("Đã mở rương");
            Show();
        }

        private void Show()
        {
            body.sprite = opened ? openSprite : closedSprite;
            if (burst != null) burst.gameObject.SetActive(opened);
        }
    }
}
