using Invasion.Data;
using UnityEngine;

namespace Invasion.Player
{
    // MEC-08: ngoại hình theo trang bị. Giáp đang mặc -> đổi frame thân + tay trước sang bộ frame của giáp đó
    // (bơi, bắn, dao, dash, trúng đòn, chết, đi bộ trong trạm); bậc súng -> đổi hình súng.
    // Animator / PlayerWalkMode / PlayerWeaponVisual vẫn làm việc với frame gốc, component này chạy sau cùng và chỉ đổi sprite.
    [DefaultExecutionOrder(200)] // sau PlayerAnimator, PlayerWalkMode, PlayerWeaponVisual (100)
    [RequireComponent(typeof(PlayerEquipment))]
    public class PlayerGearLook : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer arm;
        [SerializeField] private SpriteRenderer weapon;

        private PlayerEquipment equipment;
        private PlayerWeaponVisual weaponVisual;
        private SpriteSwapSet look;
        private Sprite baseGun;
        private Sprite tierGun;

        private void Awake()
        {
            equipment = GetComponent<PlayerEquipment>();
            weaponVisual = GetComponent<PlayerWeaponVisual>();
        }

        private void OnEnable()
        {
            equipment.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => equipment.Changed -= Refresh;

        private void Refresh()
        {
            var config = equipment.Config;
            var armor = equipment.EquippedArmor;
            look = armor != null ? armor.look : null;
            if (baseGun == null && weaponVisual != null && weaponVisual.Gun != null) baseGun = weaponVisual.Gun.sprite;
            var gun = config != null ? config.GetGunTier(equipment.GunTier) : null;
            tierGun = gun != null ? gun.sprite : null;
        }

        /// <summary>Frame gốc của frame đang hiện (frame đã đổi theo giáp -> frame giáp cơ bản). Dùng để tra bảng tư thế tay.</summary>
        public Sprite BaseOf(Sprite shown) => look != null && look.TryGetBase(shown, out Sprite from) ? from : shown;

        private void LateUpdate()
        {
            if (look != null)
            {
                Swap(body);
                Swap(arm);
            }
            if (weapon != null && tierGun != null && weapon.sprite == baseGun) weapon.sprite = tierGun;
        }

        private void Swap(SpriteRenderer r)
        {
            if (r == null || r.sprite == null) return;
            r.sprite = look.Get(r.sprite);
        }
    }
}
