using Invasion.World;
using UnityEngine;

namespace Invasion.Enemies
{
    // GDD 7.3 cua cam: giáp cao, chỉ đi trên đáy. Đạn (mọi loại súng) không xuyên giáp, chỉ đẩy lùi;
    // chỉ dao gây sát thương. Lại gần thì dang hai càng (báo trước) rồi khép gọng kìm trên mai.
    [RequireComponent(typeof(AudioSource))]
    public class CrabGuard : EnemyBase, IMeleeTarget
    {
        private enum Mode { Patrol, Chase, Attack, Guard, Hurt, Recover }

        private const float Gravity = 4f;
        private const float PushDecay = 10f;       // lực đẩy tắt dần: quãng đường = vận tốc đầu / PushDecay
        private const float StrikeAt = 1.03f;      // mốc hai càng khép trong animation gốc; config.windupTime quyết định nhanh chậm
        private const float StrikeWindow = 0.14f;
        private const float AttackLength = 2.1f;
        private const float UnguardTime = 0.18f;
        private const float WalkAnimSpeed = 0.22f; // tốc độ (unit/s) khớp với bước chân ở animator.speed = 1

        [SerializeField] private Sprite[] shieldFrames;

        private Mode mode;
        private float timer, cooldown, stingTimer, wanted, walk, push;
        private float patrolDirection = -1f;
        private bool struck, releasing;
        private Collider2D[] playerColliders;

        protected override void Awake()
        {
            base.Awake();
            rb.gravityScale = Gravity;
        }

        protected override void Start()
        {
            base.Start();
            GetComponent<AudioSource>().spatialBlend = 0f;
            gameObject.AddComponent<Invasion.Audio.AudioChannelVolume>(); // theo thanh Tiếng game
            if (player != null) playerColliders = player.GetComponentsInChildren<Collider2D>();
        }

        protected override void OnRestored()
        {
            rb.gravityScale = Gravity;
            animator.speed = 1f;
            wanted = walk = push = cooldown = 0f;
            Enter(Mode.Patrol);
        }

        /// <summary>Đạn và mọi đòn không phải dao: đỡ bằng giáp, mất 0 máu, bị đẩy ra xa người bắn.</summary>
        public override void TakeDamage(float amount, Vector2 hitPoint)
        {
            if (IsDead) return;
            float from = player != null ? player.transform.position.x : hitPoint.x;
            float away = rb.position.x >= from ? 1f : -1f;
            push += away * (config.blockPush + amount * config.blockPushPerDamage) * PushDecay;
            SpriteBurst.Spawn(shieldFrames, hitPoint, 22f);
            if (config.blockSound != null) GetComponent<AudioSource>().PlayOneShot(config.blockSound, 0.85f);
            if (mode == Mode.Attack) return; // đang ra đòn thì chỉ bị đẩy, không ngắt
            walk = 0f;                  // khựng lại ngay để lực đẩy thấy rõ
            bool alreadyGuarding = mode == Mode.Guard && !releasing;
            Enter(Mode.Guard);
            Play(alreadyGuarding ? "Block" : "Guard");
        }

        /// <summary>Dao xuyên được giáp.</summary>
        public void TakeMelee(float amount, Vector2 hitPoint) => base.TakeDamage(amount, hitPoint);

        protected override void OnHurt()
        {
            if (mode == Mode.Attack) return;
            Enter(Mode.Hurt);
        }

        private void Enter(Mode next)
        {
            mode = next;
            animator.speed = 1f;
            switch (next)
            {
                case Mode.Patrol:
                case Mode.Chase:
                case Mode.Recover: Play("Idle"); break;
                case Mode.Attack:
                    timer = 0f;
                    struck = false;
                    animator.speed = AttackSpeed;
                    Play("Attack");
                    if (config.attackSound != null) GetComponent<AudioSource>().PlayOneShot(config.attackSound, 0.85f);
                    break;
                case Mode.Guard: timer = config.blockHoldTime; releasing = false; break;
                case Mode.Hurt: timer = config.hurtTime; Play("Hurt"); break;
            }
        }

        protected override void Update()
        {
            base.Update();
            // Chết thì tắt va chạm, nên phải tắt trọng lực để xác không rơi xuyên sàn.
            if (!IsDead || rb.gravityScale == 0f) return;
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
            animator.speed = 1f;
            push = walk = wanted = 0f;
        }

        protected override void Think(float dt)
        {
            cooldown -= dt;
            stingTimer -= dt;
            bool attackable = PlayerAttackable;
            Vector2 toPlayer = attackable ? ToPlayer : Vector2.zero;
            float flat = Mathf.Abs(toPlayer.x);
            wanted = 0f;

            switch (mode)
            {
                case Mode.Patrol:
                    float offset = rb.position.x - home.x;
                    if (Mathf.Abs(offset) > config.patrolRadius) patrolDirection = -Mathf.Sign(offset);
                    else if (!CanStep(patrolDirection)) patrolDirection = -patrolDirection;
                    if (CanStep(patrolDirection)) wanted = patrolDirection * config.patrolSpeed;
                    Face(patrolDirection);
                    PlayWalk();
                    if (attackable && toPlayer.magnitude <= config.detectRange && CanSeePlayer()) Enter(Mode.Chase);
                    break;

                case Mode.Chase:
                    if (!attackable || toPlayer.magnitude > config.loseRange) { Enter(Mode.Patrol); break; }
                    Face(toPlayer.x);
                    if (flat <= config.strikeRange && InReach(toPlayer))
                    {
                        if (cooldown <= 0f) Enter(Mode.Attack);
                        else PlayIdle();
                        break;
                    }
                    float side = Mathf.Sign(toPlayer.x);
                    if (flat > config.strikeRange * 0.6f && CanStep(side)) wanted = side * config.chaseSpeed;
                    PlayWalk();
                    break;

                case Mode.Attack:
                    timer += dt * AttackSpeed;
                    Lunge(toPlayer.x);
                    if (!struck && timer >= StrikeAt && timer <= StrikeAt + StrikeWindow && attackable) Strike();
                    if (timer >= AttackLength)
                    {
                        cooldown = config.strikeCooldown;
                        Enter(Mode.Recover);
                        timer = config.recoverTime;
                    }
                    break;

                case Mode.Guard:
                    timer -= dt;
                    if (timer > 0f) break;
                    if (!releasing) { releasing = true; timer = UnguardTime; Play("Unguard"); }
                    else Enter(attackable ? Mode.Chase : Mode.Patrol);
                    break;

                case Mode.Hurt:
                case Mode.Recover:
                    timer -= dt;
                    if (timer <= 0f) Enter(attackable ? Mode.Chase : Mode.Patrol);
                    break;
            }

            // Đang ra đòn thì chỉ tính cú kẹp: chồm trúng người mà tính va chạm thì bất tử tạm sẽ nuốt mất cú kẹp.
            if (attackable && mode != Mode.Guard && mode != Mode.Attack) Pinch();
        }

        private void FixedUpdate()
        {
            if (IsDead) return;
            walk = Mathf.MoveTowards(walk, wanted, config.acceleration * Time.fixedDeltaTime);
            push *= Mathf.Exp(-PushDecay * Time.fixedDeltaTime);
            // Không để bị đẩy rơi khỏi mép đá.
            if (Mathf.Abs(push) < 0.05f || !CanStep(Mathf.Sign(push))) push = 0f;
            rb.linearVelocity = new Vector2(walk + push, rb.linearVelocity.y);
        }

        private float AttackSpeed => StrikeAt / Mathf.Max(0.1f, config.windupTime);

        // Ngay trước khi kẹp thì chồm tới phía người chơi để với xa hơn.
        private void Lunge(float side)
        {
            float start = StrikeAt - config.lungeTime * AttackSpeed;
            bool lunging = timer >= start && timer <= StrikeAt && Mathf.Abs(side) > 0.7f && CanStep(Mathf.Sign(side));
            if (lunging) walk = wanted = Mathf.Sign(side) * config.lungeSpeed;
            else if (timer > StrikeAt) walk = 0f;
        }

        private bool InReach(Vector2 toPlayer) =>
            toPlayer.y <= config.strikeCenter.y + config.strikeSize.y * 0.5f + 0.4f && toPlayer.y > -1f;

        /// <summary>Phía trước còn đáy để đứng và không có tường.</summary>
        private bool CanStep(float direction)
        {
            Bounds bounds = Hitbox.bounds;
            var edge = new Vector2(bounds.center.x + direction * (bounds.extents.x + 0.1f), bounds.min.y + 0.3f);
            return Solid(edge, Vector2.down, 0.8f) && !Solid(new Vector2(bounds.center.x, bounds.center.y),
                new Vector2(direction, 0f), bounds.extents.x + 0.15f);
        }

        private bool Solid(Vector2 origin, Vector2 direction, float distance)
        {
            foreach (var hit in Physics2D.RaycastAll(origin, direction, distance))
            {
                Collider2D other = hit.collider;
                if (other.isTrigger || other == Hitbox || other.GetComponentInParent<IDamageable>() != null) continue;
                if (player != null && other.transform.IsChildOf(player.transform)) continue;
                return true;
            }
            return false;
        }

        // Ảnh gốc quay sang trái.
        private void Face(float direction)
        {
            if (Mathf.Abs(direction) > 0.05f) body.flipX = direction > 0f;
        }

        private void PlayWalk()
        {
            float speed = Mathf.Abs(walk);
            if (speed < 0.05f) { PlayIdle(); return; }
            if (State != "Walk") Play("Walk");
            animator.speed = Mathf.Clamp(speed / WalkAnimSpeed, 0.6f, 3.5f);
        }

        private void PlayIdle()
        {
            animator.speed = 1f;
            if (State != "Idle") Play("Idle");
        }

        private void Strike()
        {
            foreach (var other in Physics2D.OverlapBoxAll(rb.position + config.strikeCenter, config.strikeSize, 0f))
            {
                if (!other.transform.IsChildOf(player.transform)) continue;
                struck = true;
                if (player.IsInvulnerable) return; // dash lách qua được
                player.TakeDamage(config.damage);
                if (config.biteSound != null) GetComponent<AudioSource>().PlayOneShot(config.biteSound, 0.95f);
                return;
            }
        }

        // Đụng vào mai gai thì xước.
        private void Pinch()
        {
            if (stingTimer > 0f || player.IsInvulnerable) return;
            foreach (var other in playerColliders)
            {
                ColliderDistance2D gap = Hitbox.Distance(other);
                if (!gap.isValid || gap.distance > 0.02f) continue;
                player.TakeDamage(config.contactDamage);
                stingTimer = 1f;
                return;
            }
        }
    }
}
