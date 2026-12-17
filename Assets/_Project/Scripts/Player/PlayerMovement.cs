using Invasion.Core;
using Invasion.Data;
using UnityEngine;

namespace Invasion.Player
{
    // MEC-01: bơi 2D bằng WASD (có quán tính nước) + dash theo hướng di chuyển,
    // đứng yên thì dash theo hướng chuột. Không xuyên tường (Collision Detection = Continuous).
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private PlayerConfig config;
        [SerializeField] private SpriteRenderer spriteRenderer;

        private Rigidbody2D rb;
        private PlayerInputReader input;
        private PlayerHealth health;
        private PlayerStun stun;

        private float dashTimer;
        private float dashCooldownTimer;
        private Vector2 dashDirection;
        private float lastDashDeniedToast;
        private bool facingLeft;

        /// <summary>Vừa bắt đầu một cú dash (cho âm thanh, VFX).</summary>
        public event System.Action Dashed;

        public PlayerConfig Config => config;
        /// <summary>Hệ số tốc bơi từ kỹ năng (PlayerProgression). 1 = gốc.</summary>
        public float SpeedMultiplier { get; set; } = 1f;
        /// <summary>Hệ số thời gian hồi dash từ kỹ năng (PlayerProgression). 1 = gốc, nhỏ hơn = hồi nhanh hơn.</summary>
        public float DashCooldownMultiplier { get; set; } = 1f;
        /// <summary>Hệ số tốc bơi từ giáp (PlayerEquipment). 1 = gốc.</summary>
        public float GearSpeedMultiplier { get; set; } = 1f;
        /// <summary>Hệ số hồi dash từ giáp + đá xanh lá (PlayerEquipment). 1 = gốc.</summary>
        public float GearDashCooldownMultiplier { get; set; } = 1f;
        /// <summary>Sàn của tổng hệ số hồi dash (kỹ năng × trang bị), đặt bởi PlayerEquipment.</summary>
        public float MinDashCooldownMultiplier { get; set; }
        public float DashCooldown => config.dashCooldown * Mathf.Max(MinDashCooldownMultiplier, DashCooldownMultiplier * GearDashCooldownMultiplier);
        public bool IsDashing => dashTimer > 0f;
        /// <summary>0 = vừa dash, 1 = sẵn sàng. Dùng cho icon dash trên HUD.</summary>
        public float DashReady01 => DashCooldown <= 0f ? 1f : 1f - Mathf.Clamp01(dashCooldownTimer / DashCooldown);
        public bool DashReady => dashCooldownTimer <= 0f;
        public Vector2 Velocity => rb.linearVelocity;
        /// <summary>Hướng ngắm chuẩn hóa từ người chơi tới con trỏ.</summary>
        public Vector2 AimDirection
        {
            get
            {
                Vector2 d = input.AimWorld - (Vector2)transform.position;
                return d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.right;
            }
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            input = GetComponent<PlayerInputReader>();
            health = GetComponent<PlayerHealth>();
            stun = GetComponent<PlayerStun>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            rb.gravityScale = 0f;
            rb.linearDamping = config.waterDrag;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;

            if (dashCooldownTimer > 0f) dashCooldownTimer -= Time.deltaTime;

            if (health != null && health.IsDead) return;
            if (stun != null && stun.IsStunned) return; // tê liệt: không dash, không đổi hướng

            if (input.DashPressed)
            {
                if (DashReady && !IsDashing) StartDash();
                else if (Time.unscaledTime - lastDashDeniedToast > 0.75f)
                {
                    lastDashDeniedToast = Time.unscaledTime;
                    GameEvents.RaiseToast("Dash chưa hồi", ToastKind.Warning);
                }
            }

            // Quay mặt theo phím A/D; chỉ bấm W/S thì giữ hướng cũ. Lúc bắn/chém PlayerAnimator quay theo chuột.
            if (Mathf.Abs(input.Move.x) > 0.01f) facingLeft = input.Move.x < 0f;
            if (spriteRenderer != null) spriteRenderer.flipX = facingLeft;
        }

        private void FixedUpdate()
        {
            if (health != null && health.IsDead)
            {
                rb.linearVelocity = Vector2.zero;
                dashTimer = 0f;
                return;
            }

            if (stun != null && stun.IsStunned) // đứng im bất động
            {
                rb.linearVelocity = Vector2.zero;
                dashTimer = 0f;
                return;
            }

            if (IsDashing)
            {
                rb.linearVelocity = dashDirection * config.dashSpeed;
                dashTimer -= Time.fixedDeltaTime;
                return;
            }

            // Lực kéo về tốc độ mục tiêu + bù lực cản để tốc độ ổn định đúng bằng moveSpeed.
            // Dùng AddForce (không gán velocity) để dòng chảy (CurrentZone) vẫn đẩy được người chơi.
            Vector2 target = input.Move * (config.moveSpeed * SpeedMultiplier * GearSpeedMultiplier);
            Vector2 force = (target - rb.linearVelocity) * config.acceleration + target * config.waterDrag;
            rb.AddForce(force * rb.mass);
        }

        private void StartDash()
        {
            dashDirection = input.Move.sqrMagnitude > 0.01f ? input.Move.normalized : AimDirection;
            if (Mathf.Abs(dashDirection.x) > 0.01f) facingLeft = dashDirection.x < 0f;
            dashTimer = config.dashDuration;
            dashCooldownTimer = DashCooldown;
            Dashed?.Invoke();
        }

        /// <summary>Bị bật lại (luồng hơi nóng...): cắt ngang cú dash đang dở và đổi vận tốc.</summary>
        public void Knockback(Vector2 velocity)
        {
            dashTimer = 0f;
            rb.linearVelocity = velocity;
        }

        /// <summary>Dịch chuyển tức thời (hồi sinh, tải game).</summary>
        public void Teleport(Vector2 position)
        {
            rb.position = position;
            transform.position = position;
            rb.linearVelocity = Vector2.zero;
            dashTimer = 0f;
        }
    }
}
