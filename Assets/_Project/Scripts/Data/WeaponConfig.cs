using UnityEngine;

namespace Invasion.Data
{
    public enum WeaponKind { Gun, Knife }

    // MEC-05 / MEC-08: dữ liệu một vũ khí. Thêm vũ khí mới = 1 ảnh + 1 asset này, không vẽ lại giáp.
    [CreateAssetMenu(menuName = "Invasion/Weapon Config")]
    public class WeaponConfig : ScriptableObject
    {
        public string id;
        public string displayName;
        public WeaponKind kind;
        [Tooltip("Vẽ nằm ngang, quay sang phải, PPU 180. Pivot đặt đúng chỗ tay cầm.")]
        public Sprite sprite;
        [Tooltip("Súng: vị trí đầu nòng so với pivot (unit).")]
        public Vector2 muzzleOffset;
    }
}
