using Invasion.Data;
using UnityEngine;

namespace Invasion.Player
{
    // MEC-05: ghép 3 lớp khi bắn/chém: thân (Animator) -> vũ khí -> tay trước, thêm chớp đầu nòng.
    // Tra theo sprite thân đang hiện nên luôn khớp frame; frame không có trong bảng thì ẩn vũ khí.
    [DefaultExecutionOrder(100)] // chạy sau PlayerAnimator (đã chốt flipX)
    public class PlayerWeaponVisual : MonoBehaviour
    {
        [SerializeField] private HandPoseSet poses;
        [SerializeField] private WeaponConfig gun;
        [SerializeField] private WeaponConfig knife;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer weapon;
        [SerializeField] private SpriteRenderer arm;
        [SerializeField] private SpriteRenderer flash;

        /// <summary>Đầu nòng trong world space của frame đang hiện (cho PlayerCombat bắn đạn).</summary>
        public Vector3 MuzzlePosition { get; private set; }

        public WeaponConfig Gun => gun;
        public WeaponConfig Knife => knife;

        /// <summary>Đầu nòng khi ngắm theo hướng aim, tính từ bảng tư thế nên đúng ngay cả trước khi frame bắn hiện ra.</summary>
        public Vector3 MuzzleFor(Vector2 aim)
        {
            if (gun == null || poses == null) return body.transform.position;
            foreach (var pose in poses.poses)
            {
                if (pose.kind != WeaponKind.Gun) continue;
                Vector2 local = pose.grip + gun.muzzleOffset;
                if (aim.x < 0f) local.y = -local.y;
                float angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
                return body.transform.position + Quaternion.Euler(0f, 0f, angle) * local;
            }
            return body.transform.position;
        }

        public void Equip(WeaponConfig config)
        {
            if (config == null) return;
            if (config.kind == WeaponKind.Gun) gun = config;
            else knife = config;
        }

        private PlayerGearLook gearLook;
        private PlayerCombat combat;

        private void Awake()
        {
            gearLook = GetComponent<PlayerGearLook>();
            combat = GetComponent<PlayerCombat>();
        }

        private void LateUpdate() => Refresh();

        public void Refresh()
        {
            // Thân có thể đang hiện frame của giáp khác (PlayerGearLook): tra tư thế theo frame gốc.
            HandPoseSet.Pose pose = Find(gearLook != null ? gearLook.BaseOf(body.sprite) : body.sprite);
            WeaponConfig config = pose == null ? null : pose.kind == WeaponKind.Gun ? gun : knife;
            weapon.enabled = config != null;
            arm.enabled = pose != null;
            flash.enabled = false;
            MuzzlePosition = body.transform.position;
            if (pose == null) return;

            arm.sprite = pose.arm;
            arm.flipX = body.flipX;
            arm.color = body.color;
            if (config == null) return;

            bool left = body.flipX;
            var grip = new Vector3(left ? -pose.grip.x : pose.grip.x, pose.grip.y, 0f);
            Quaternion rotation = Quaternion.Euler(0f, 0f, left ? -pose.angle : pose.angle);
            weapon.sprite = config.sprite;
            weapon.flipX = left;
            weapon.color = body.color;
            weapon.transform.localPosition = grip;
            weapon.transform.localRotation = rotation;

            if (config.kind != WeaponKind.Gun) return;
            Vector2 offset = config.muzzleOffset;
            Vector3 muzzle = grip + rotation * new Vector3(left ? -offset.x : offset.x, offset.y, 0f);
            MuzzlePosition = body.transform.TransformPoint(muzzle);
            if (pose.flash <= 0f) return;
            flash.enabled = true;
            // màu chớp theo bậc súng (PlayerEquipment -> PlayerCombat.MuzzleFlashOverride)
            flash.sprite = combat != null && combat.MuzzleFlashOverride != null ? combat.MuzzleFlashOverride : poses.muzzleFlash;
            flash.flipX = left;
            flash.transform.localPosition = muzzle;
            flash.transform.localRotation = rotation;
            flash.transform.localScale = Vector3.one * pose.flash;
        }

        private HandPoseSet.Pose Find(Sprite sprite)
        {
            if (poses == null) return null;
            foreach (var pose in poses.poses)
                if (pose.body == sprite) return pose;
            return null;
        }
    }
}
