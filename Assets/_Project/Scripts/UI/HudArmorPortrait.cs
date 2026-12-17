using Invasion.Data;
using Invasion.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    // MEC-08 / UI-HUD: mũ trong đồng hồ máu (góc trái HUD) đổi theo bộ giáp đang mặc.
    // Gắn lên Image "Helmet" của StatusHUD (menu Invasion/B/8 tự gắn). Giáp không có hudPortrait -> giữ hình gốc.
    [RequireComponent(typeof(Image))]
    public class HudArmorPortrait : MonoBehaviour
    {
        [SerializeField] private Image image;

        private Sprite defaultSprite;
        private PlayerEquipment equipment;
        private float nextSearch;

        private void Awake()
        {
            if (image == null) image = GetComponent<Image>();
            defaultSprite = image.sprite;
        }

        private void OnDisable()
        {
            if (equipment != null) equipment.Changed -= Refresh;
            equipment = null;
        }

        private void Update()
        {
            // Player có thể sinh sau HUD (đổi scene, hồi sinh) -> tìm lại đến khi thấy.
            if (equipment != null || Time.unscaledTime < nextSearch) return;
            nextSearch = Time.unscaledTime + 0.5f;
            equipment = FindAnyObjectByType<PlayerEquipment>();
            if (equipment == null) return;
            equipment.Changed += Refresh;
            Refresh();
        }

        private void Refresh()
        {
            if (equipment == null) return;
            EquipmentConfig.Armor armor = equipment.EquippedArmor;
            image.sprite = armor != null && armor.hudPortrait != null ? armor.hudPortrait : defaultSprite;
        }
    }
}
