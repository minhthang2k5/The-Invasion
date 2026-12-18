using Invasion.Player;
using Invasion.UI;
using UnityEngine;

namespace Invasion.World
{
    // UI-BASE-01: hòm đồ trong trạm. Bấm E mở màn kho (StorageScreen): chuyển vật phẩm giữa túi và kho chung mọi trạm.
    public class StorageLocker : InteractableBase
    {
        [SerializeField] private StationInterior interior;
        [SerializeField] private StorageScreen screen;
        [Tooltip("Hình hòm đóng / mở (đổi khi màn kho mở).")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openSprite;

        public override string Prompt => "[E] Mở hòm đồ";

        public override void Interact(PlayerInteractor player)
        {
            if (screen == null || interior == null) return;
            screen.Open(player.GetComponent<Inventory>(), interior.Storage, this);
            SetOpen(true);
        }

        /// <summary>StorageScreen gọi khi đóng.</summary>
        public void SetOpen(bool open)
        {
            if (spriteRenderer == null) return;
            Sprite s = open ? openSprite : closedSprite;
            if (s != null) spriteRenderer.sprite = s;
        }
    }
}
