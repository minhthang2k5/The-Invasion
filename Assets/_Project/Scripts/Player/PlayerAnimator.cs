using Invasion.Core;
using UnityEngine;

namespace Invasion.Player
{
    // MEC-01 / GDD 7.8: chọn hoạt ảnh theo trạng thái (đứng nước, bơi, dash, bắn, dao, trúng đòn, chết, tương tác)
    // và nghiêng thân theo hướng bơi. Sprite vẽ quay sang phải; flipX theo A/D (PlayerMovement), riêng bắn/dao theo chuột.
    // Bắn/dao hiện chỉ phát hình theo input; PlayerCombat (sau này) lo đạn và sát thương.
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerAnimator : MonoBehaviour
    {
        // Số càng lớn càng được ưu tiên.
        private enum Action { None, Interact, Shoot, Knife, Dash, Hurt, Stun, Death }

        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Thời lượng clip một lần (giây) = số frame / fps trong PlayerSuitBuilder")]
        [SerializeField] private float interactTime = 0.5f;
        [SerializeField] private float shootTime = 0.25f;
        [SerializeField] private float knifeTime = 0.3f;
        [SerializeField] private float dashTime = 0.3f;
        [SerializeField] private float hurtTime = 0.29f;

        [Header("Nghiêng theo hướng bơi")]
        [SerializeField, Range(0f, 90f)] private float maxPitch = 80f;
        [SerializeField] private float pitchSpeed = 420f;
        [Tooltip("Tốc độ tối thiểu để chuyển từ đứng nước sang bơi.")]
        [SerializeField] private float swimThreshold = 0.8f;

        private PlayerMovement movement;
        private PlayerInputReader input;
        private PlayerInteractor interactor;
        private PlayerCombat combat;
        private PlayerStun stun;
        private Action action;
        private float actionTimer;
        private float pitch;
        private bool wasDashing;
        private int locomotion;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            input = GetComponent<PlayerInputReader>();
            interactor = GetComponent<PlayerInteractor>();
            combat = GetComponent<PlayerCombat>();
            stun = GetComponent<PlayerStun>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void OnEnable()
        {
            GameEvents.PlayerHit += OnHit;
            GameEvents.PlayerDied += OnDied;
            GameEvents.PlayerRespawned += OnRespawned;
            if (combat != null) combat.SkillUsed += OnSkill;
        }

        private void OnDisable()
        {
            GameEvents.PlayerHit -= OnHit;
            GameEvents.PlayerDied -= OnDied;
            GameEvents.PlayerRespawned -= OnRespawned;
            if (combat != null) combat.SkillUsed -= OnSkill;
        }

        private void OnSkill(Invasion.Data.WeaponConfig gun) => Play(Action.Shoot, "Shoot", shootTime);
        private void OnHit() => Play(Action.Hurt, "Hurt", hurtTime);
        private void OnDied() => Play(Action.Death, "Death", float.PositiveInfinity);

        private void OnRespawned()
        {
            action = Action.None;
            locomotion = 0;
            pitch = 0f;
        }

        private void Play(Action next, string state, float duration)
        {
            if (next < action) return;
            action = next;
            actionTimer = duration;
            locomotion = 0;
            animator.speed = 1f;
            animator.Play(state, 0, 0f);
        }

        // LateUpdate: chạy sau PlayerMovement.Update nên ghi đè được flipX khi dash, bắn, chém.
        private void LateUpdate()
        {
            if (Time.timeScale == 0f) return;

            if (action != Action.None)
            {
                actionTimer -= Time.deltaTime;
                if (actionTimer <= 0f) action = Action.None;
            }

            if (stun != null && stun.IsStunned && action != Action.Death)
            {
                if (action != Action.Stun) Play(Action.Stun, "Stun", float.PositiveInfinity);
                return; // giữ nguyên góc người lúc bị giật
            }
            if (action == Action.Stun) { action = Action.None; locomotion = 0; }

            bool dashing = movement.IsDashing;
            if (dashing && !wasDashing) Play(Action.Dash, "Dash", dashTime);
            wasDashing = dashing;

            // Đang tụ lực kỹ năng: giữ tư thế cầm súng (frame đầu, chưa giật, chưa chớp nòng).
            bool charging = combat != null && combat.IsCharging && action <= Action.Shoot;
            if (charging)
            {
                action = Action.Shoot;
                actionTimer = 0.05f;
                locomotion = 0;
                animator.speed = 0f;
                animator.Play("Shoot", 0, 0f);
            }

            // Giữ chuột trái = bắn liên tiếp (clip chạy lại khi vừa xong).
            if (action != Action.Death && !charging)
            {
                if (input.MeleePressed && action < Action.Knife) Play(Action.Knife, "Knife", knifeTime);
                else if (input.FireHeld && action < Action.Shoot && (combat == null || combat.CanShoot)) Play(Action.Shoot, "Shoot", shootTime);
                else if (input.InteractPressed && action < Action.Interact && interactor != null && interactor.Current != null)
                    Play(Action.Interact, "Interact", interactTime);
            }

            Vector2 velocity = movement.Velocity;
            float speed = velocity.magnitude;

            if (action == Action.None)
            {
                bool swimming = speed > swimThreshold;
                int wanted = swimming ? 2 : 1;
                if (wanted != locomotion)
                {
                    locomotion = wanted;
                    animator.Play(swimming ? "Swim" : "Idle", 0, 0f);
                }
                animator.speed = swimming
                    ? Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(speed / movement.Config.moveSpeed))
                    : 1f;
            }

            ApplyRotation(velocity, speed);
        }

        private void ApplyRotation(Vector2 velocity, float speed)
        {
            // pitch: góc ngẩng/chúc so với phương ngang, dương = hướng lên.
            float target = 0f;
            bool instant = false;

            if (action == Action.Dash && speed > 1f)
            {
                spriteRenderer.flipX = velocity.x < -0.01f;
                target = Mathf.Atan2(velocity.y, Mathf.Abs(velocity.x)) * Mathf.Rad2Deg;
                instant = true;
            }
            else if (action == Action.Shoot || action == Action.Knife)
            {
                Vector2 aim = movement.AimDirection;
                spriteRenderer.flipX = aim.x < 0f; // súng/dao hướng về phía chuột
                target = Mathf.Atan2(aim.y, Mathf.Abs(aim.x)) * Mathf.Rad2Deg;
                instant = true;
            }
            else if (action == Action.None && speed > swimThreshold)
            {
                target = Mathf.Clamp(Mathf.Atan2(velocity.y, Mathf.Abs(velocity.x)) * Mathf.Rad2Deg, -maxPitch, maxPitch);
            }

            pitch = instant ? target : Mathf.MoveTowardsAngle(pitch, target, pitchSpeed * Time.deltaTime);
            animator.transform.localRotation = Quaternion.Euler(0f, 0f, spriteRenderer.flipX ? -pitch : pitch);
        }
    }
}
