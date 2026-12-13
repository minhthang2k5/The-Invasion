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

        [Header("Chiến đấu")]
        public float damage;
        [Tooltip("Giây giữa hai phát bắn / hai nhát chém.")]
        public float cooldown;

        [Header("Băng đạn")]
        [Tooltip("Số viên mỗi băng. 0 = không giới hạn. Đạn dự trữ vô hạn.")]
        public int magazineSize;
        public float reloadTime;
        [Tooltip("HUD cảnh báo khi còn từ chừng này viên trở xuống.")]
        public int lowAmmo;

        [Header("Kỹ năng đặc biệt")]
        [Tooltip("Giây nạp đầy kỹ năng. 0 = súng không có kỹ năng.")]
        public float skillCooldown;
        [Tooltip("Biểu tượng trên ô kỹ năng khi đầy. Mỗi súng một ảnh trong Art/UI/SkillIcons.")]
        public Sprite skillIcon;
        public float skillDamage;
        [Tooltip("Giây tụ lực từ lúc bấm Q tới lúc bắn. Nên khớp đoạn tụ lực của skillSound.")]
        public float skillChargeTime;
        public Sprite[] skillChargeFrames;
        public Sprite[] skillBurstFrames;
        public AudioClip skillSound;
        public float skillSpeed;
        [Tooltip("Đi hết quãng này (unit) thì tan.")]
        public float skillRange;
        [Tooltip("Bán kính trúng quái quanh đầu cá mập.")]
        public float skillRadius;
        [Tooltip("Frame đạn kỹ năng, quay sang phải, pivot giữa thân.")]
        public Sprite[] skillFrames;

        [Header("Âm thanh")]
        public AudioClip useSound;
        [Tooltip("Nên dài bằng reloadTime.")]
        public AudioClip reloadSound;
        [Tooltip("Đạn trúng quái/bia (bắn vào tường thì im).")]
        public AudioClip hitSound;

        [Header("Súng")]
        public Sprite projectileSprite;
        public Sprite impactSprite;
        public float projectileSpeed;
        public float range;
        public float projectileRadius;

        [Header("Dao")]
        [Tooltip("Tâm vùng chém cách người bao xa (unit).")]
        public float reach;
        public float hitRadius;
        [Tooltip("Trễ từ lúc bấm đến lúc lưỡi dao quét tới (giây).")]
        public float hitDelay;
    }
}
