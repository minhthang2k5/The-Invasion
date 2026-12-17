using System.Collections.Generic;
using Invasion.Data;
using Invasion.World;
using UnityEngine;

namespace Invasion.Player
{
    /// <summary>
    /// UI-BASE-01: bên trong trạm là một căn phòng nhìn chéo từ trên. Người chơi tháo chân vịt, đi bộ tự do 8 hướng
    /// bằng WASD (không trọng lực), không bắn/chém/dash. Có 3 hướng nhìn: nghiêng (A/D, lật trái/phải), trực diện (S),
    /// sau lưng (W); đứng yên thì giữ hướng cuối.
    /// Bật thì tạm tắt PlayerMovement, PlayerCombat, PlayerAnimator, Animator và ẩn súng/tay cầm súng; hoạt ảnh
    /// đi/đứng chạy bằng cách đổi sprite thân (cùng bộ giáp khi bơi, sinh bởi Docs/ArtPreview/gen_station_chars.py).
    /// Va chạm thu về bàn chân; thứ tự vẽ của thân đổi theo độ sâu (<see cref="StationDepth"/>) để đi vòng ra sau
    /// đồ đạc được. Tắt thì trả lại như cũ. StationInterior gọi Enter/Exit.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerWalkMode : MonoBehaviour
    {
        [SerializeField] private StationConfig config;
        [SerializeField] private SpriteRenderer body;
        [Tooltip("Hoạt ảnh đi bộ, quay sang phải.")]
        [SerializeField] private Sprite[] walkFrames;
        [Tooltip("Hoạt ảnh đứng thở, quay sang phải.")]
        [SerializeField] private Sprite[] idleFrames;
        [Tooltip("Đi xuống (S): nhìn trực diện.")]
        [SerializeField] private Sprite[] walkDownFrames;
        [SerializeField] private Sprite[] idleDownFrames;
        [Tooltip("Đi lên (W): nhìn sau lưng.")]
        [SerializeField] private Sprite[] walkUpFrames;
        [SerializeField] private Sprite[] idleUpFrames;

        private enum Facing { Side, Down, Up }

        private Rigidbody2D rb;
        private CapsuleCollider2D capsule;
        private PlayerInputReader input;
        private PlayerMovement movement;
        private PlayerCombat combat;
        private PlayerAnimator playerAnimator;
        private Animator animator;

        // Trạng thái lúc bơi để trả lại khi ra khỏi trạm.
        private float savedGravity, savedDamping;
        private Vector2 savedSize, savedOffset;
        private CapsuleDirection2D savedDirection;
        private Sprite savedSprite;
        private int savedOrder;
        private readonly List<Renderer> hidden = new List<Renderer>();

        private float frameClock;
        private bool walking;
        private bool facingLeft;
        private Facing facing = Facing.Side;

        public bool IsActive { get; private set; }
        public StationConfig Config => config;

        private float Feet => rb.position.y + (capsule != null ? capsule.offset.y - capsule.size.y * 0.5f : 0f);

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            capsule = GetComponent<CapsuleCollider2D>();
            input = GetComponent<PlayerInputReader>();
            movement = GetComponent<PlayerMovement>();
            combat = GetComponent<PlayerCombat>();
            playerAnimator = GetComponent<PlayerAnimator>();
            if (body == null) body = GetComponentInChildren<SpriteRenderer>();
            if (body != null) animator = body.GetComponent<Animator>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        /// <summary>Chuyển sang đi bộ (gọi khi đã dịch người chơi vào trong trạm).</summary>
        public void Enter()
        {
            if (IsActive || config == null) return;
            IsActive = true;
            facingLeft = body != null && body.flipX;
            facing = Facing.Down;                                     // vừa qua cửa: quay mặt vào phòng

            if (movement != null) movement.enabled = false;
            if (combat != null) combat.enabled = false;
            if (playerAnimator != null) playerAnimator.enabled = false;
            if (animator != null)
            {
                animator.enabled = false;
                animator.transform.localRotation = Quaternion.identity; // bỏ góc nghiêng khi bơi
            }
            if (body != null)
            {
                savedSprite = body.sprite;
                savedOrder = body.sortingOrder;
            }
            // Ẩn súng, tay cầm súng, lửa đầu nòng...: trong trạm chỉ còn thân người.
            hidden.Clear();
            foreach (var r in GetComponentsInChildren<Renderer>())
                if (r != body && r.enabled)
                {
                    r.enabled = false;
                    hidden.Add(r);
                }

            savedGravity = rb.gravityScale;
            savedDamping = rb.linearDamping;
            rb.gravityScale = 0f;
            rb.linearDamping = 0f;
            rb.linearVelocity = Vector2.zero;

            if (capsule != null)
            {
                savedSize = capsule.size;
                savedOffset = capsule.offset;
                savedDirection = capsule.direction;
                capsule.direction = CapsuleDirection2D.Horizontal;
                capsule.size = config.walkColliderSize;
                capsule.offset = config.walkColliderOffset;
            }
            frameClock = 0f;
            walking = false;
            ShowFrame();
        }

        /// <summary>Trở lại bơi (gọi trước khi đưa người chơi ra ngoài nước).</summary>
        public void Exit()
        {
            if (!IsActive) return;
            IsActive = false;

            rb.gravityScale = savedGravity;
            rb.linearDamping = savedDamping;
            rb.linearVelocity = Vector2.zero;
            if (capsule != null)
            {
                capsule.direction = savedDirection;
                capsule.size = savedSize;
                capsule.offset = savedOffset;
            }

            foreach (var r in hidden)
                if (r != null) r.enabled = true;
            hidden.Clear();
            if (body != null)
            {
                if (savedSprite != null) body.sprite = savedSprite;
                body.sortingOrder = savedOrder;
            }
            if (animator != null) animator.enabled = true;
            if (movement != null) movement.enabled = true;
            if (combat != null) combat.enabled = true;
            if (playerAnimator != null) playerAnimator.enabled = true;
        }

        private void Update()
        {
            if (!IsActive) return;
            if (body != null) body.sortingOrder = StationDepth.OrderAtWorld(Feet);
            if (Time.timeScale == 0f) return;

            Vector2 move = input != null ? input.Move : Vector2.zero;
            if (move.sqrMagnitude > 0.01f)
            {
                // Hướng nhìn theo trục nhấn mạnh hơn; đi chéo thì ưu tiên nghiêng (thấy rõ trái/phải).
                if (Mathf.Abs(move.y) > Mathf.Abs(move.x) * 1.2f) facing = move.y > 0f ? Facing.Up : Facing.Down;
                else facing = Facing.Side;
                if (Mathf.Abs(move.x) > 0.01f) facingLeft = move.x < 0f;
            }

            bool nowWalking = rb.linearVelocity.sqrMagnitude > 0.09f;
            if (nowWalking != walking)
            {
                walking = nowWalking;
                frameClock = 0f;
            }
            frameClock += Time.deltaTime;
            ShowFrame();
        }

        private void FixedUpdate()
        {
            if (!IsActive) return;
            Vector2 move = input != null ? Vector2.ClampMagnitude(input.Move, 1f) : Vector2.zero;
            rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, move * config.walkSpeed,
                config.walkAcceleration * Time.fixedDeltaTime);
        }

        private void ShowFrame()
        {
            if (body == null) return;
            Sprite[] frames = facing switch
            {
                Facing.Down => walking ? walkDownFrames : idleDownFrames,
                Facing.Up => walking ? walkUpFrames : idleUpFrames,
                _ => walking ? walkFrames : idleFrames,
            };
            if (frames == null || frames.Length == 0) frames = walking ? walkFrames : idleFrames; // thiếu hình hướng này thì dùng hình nghiêng
            if (frames == null || frames.Length == 0) frames = walkFrames;
            if (frames == null || frames.Length == 0) return;
            float fps = walking ? config.walkFps : config.idleFps;
            int index = Mathf.FloorToInt(frameClock * fps) % frames.Length;
            body.sprite = frames[index];
            body.flipX = facing == Facing.Side && facingLeft;
        }

        private void OnDisable()
        {
            if (IsActive) Exit();
        }
    }
}
