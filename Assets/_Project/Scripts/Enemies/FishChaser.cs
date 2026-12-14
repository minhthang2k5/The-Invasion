using Invasion.World;
using UnityEngine;

namespace Invasion.Enemies
{
    // GDD 7.3 cá đỏ: áp sát nhanh, máu thấp. Tuần tra -> phát hiện -> đuổi -> báo hiệu -> lao cắn -> nghỉ.
    // Lao trúng hoặc bị người chơi đụng: cắn, người chơi mất máu, cá bật lui rồi đuổi tiếp.
    [RequireComponent(typeof(AudioSource))]
    public class FishChaser : EnemyBase
    {
        private enum Mode { Patrol, Alert, Chase, Windup, Lunge, Recover, Hurt, Knockback }

        [SerializeField] private Sprite[] biteEffect;

        private Mode mode;
        private Collider2D[] playerColliders;
        private float timer;
        private int patrolDirection = 1;
        private Vector2 lungeDirection = Vector2.right;
        private Vector2 wanted;

        protected override void Start()
        {
            base.Start();
            if (player != null) playerColliders = player.GetComponentsInChildren<Collider2D>();
        }

        protected override void OnRestored() => Enter(Mode.Patrol);

        protected override void OnHurt()
        {
            // Đang báo hiệu/lao thì không ngắt, để bắn liên tục không khoá được nó.
            if (mode == Mode.Windup || mode == Mode.Lunge || mode == Mode.Knockback) return;
            if (config.hurtTime > 0f) Enter(Mode.Hurt);
        }

        private void Enter(Mode next)
        {
            mode = next;
            switch (next)
            {
                case Mode.Patrol: timer = 0f; Play("Swim"); break;
                case Mode.Alert: timer = config.alertTime; Play("Alert"); break;
                case Mode.Chase: timer = 0f; Play("Swim"); break;
                case Mode.Windup:
                    timer = config.windupTime;
                    if (PlayerAttackable) lungeDirection = ToPlayer.normalized; // quay đầu đúng ngay từ frame đầu
                    Play("Windup");
                    break;
                case Mode.Lunge: timer = config.lungeTime; Play("Bite"); break;
                case Mode.Knockback: timer = config.knockbackTime; Play("Bite"); break; // há miệng cắn trong lúc bật ra
                case Mode.Recover: timer = config.recoverTime; Play("Swim"); break;
                case Mode.Hurt: timer = config.hurtTime; Play("Hurt"); break;
            }
        }

        protected override void Think(float dt)
        {
            timer -= dt;
            bool attackable = PlayerAttackable;
            float distance = attackable ? ToPlayer.magnitude : float.MaxValue;
            animator.speed = mode == Mode.Chase ? 1.6f : 1f;

            switch (mode)
            {
                case Mode.Patrol:
                    float offset = rb.position.x - home.x;
                    if (Mathf.Abs(offset) > config.patrolRadius) patrolDirection = offset > 0f ? -1 : 1;
                    float backToDepth = Mathf.Clamp(home.y - rb.position.y, -1f, 1f);
                    wanted = new Vector2(patrolDirection, backToDepth + Mathf.Sin(Time.time * 2f) * 0.25f) * config.patrolSpeed;
                    if (distance <= config.detectRange && CanSeePlayer()) Enter(Mode.Alert);
                    break;

                case Mode.Alert:
                    wanted = Vector2.zero;
                    if (!attackable) Enter(Mode.Patrol);
                    else if (timer <= 0f) Enter(Mode.Chase);
                    break;

                case Mode.Chase:
                    if (!attackable || distance > config.loseRange) { Enter(Mode.Patrol); break; }
                    wanted = ToPlayer.normalized * config.chaseSpeed;
                    if (distance <= config.attackRange && CanSeePlayer()) Enter(Mode.Windup);
                    break;

                case Mode.Windup:
                    wanted = Vector2.zero;
                    // Ngắm theo người chơi tới gần cuối, rồi khoá hướng để còn né được.
                    if (attackable && timer > config.windupTime * 0.3f) lungeDirection = ToPlayer.normalized;
                    if (timer <= 0f) Enter(Mode.Lunge);
                    break;

                case Mode.Lunge:
                    wanted = lungeDirection * config.lungeSpeed;
                    if (timer <= 0f) Enter(Mode.Recover);
                    break;

                case Mode.Knockback:
                    wanted = Vector2.zero; // FixedUpdate hãm dần vận tốc bật lui
                    if (timer <= 0f) Enter(attackable ? Mode.Chase : Mode.Patrol);
                    break;

                case Mode.Recover:
                    wanted = Vector2.zero;
                    if (timer <= 0f) Enter(attackable ? Mode.Chase : Mode.Patrol);
                    break;

                case Mode.Hurt:
                    wanted = Vector2.zero;
                    if (timer <= 0f) Enter(attackable ? Mode.Chase : Mode.Patrol);
                    break;
            }

            if (mode != Mode.Knockback && attackable) TryHit();
            Face();
        }

        private void FixedUpdate()
        {
            if (IsDead) return;
            float rate = mode == Mode.Lunge ? 200f : config.acceleration;
            rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, wanted, rate * Time.fixedDeltaTime);
        }

        private void TryHit()
        {
            if (player.IsInvulnerable) return; // đang dash thì lách qua được, vừa trúng đòn thì chưa trúng lại
            bool lunging = mode == Mode.Lunge;
            if (!Touching(out Vector2 point) && !(lunging && MouthHits(out point))) return;

            player.TakeDamage(lunging ? config.damage : config.contactDamage);
            SpriteBurst.Spawn(biteEffect, point, 18f);
            if (config.biteSound != null) GetComponent<AudioSource>().PlayOneShot(config.biteSound, 0.95f);

            Vector2 away = rb.position - (Vector2)player.transform.position;
            away = away.sqrMagnitude > 0.01f ? away.normalized : -lungeDirection;
            Enter(Mode.Knockback);
            wanted = Vector2.zero;
            rb.linearVelocity = away * config.knockbackSpeed;
        }

        private bool Touching(out Vector2 point)
        {
            foreach (var other in playerColliders)
            {
                ColliderDistance2D gap = Hitbox.Distance(other);
                if (!gap.isValid || gap.distance > 0.02f) continue;
                point = (gap.pointA + gap.pointB) * 0.5f;
                return true;
            }
            point = default;
            return false;
        }

        private bool MouthHits(out Vector2 point)
        {
            Vector2 mouth = rb.position + lungeDirection * config.biteReach;
            foreach (var other in Physics2D.OverlapCircleAll(mouth, config.biteRadius))
            {
                if (!other.transform.IsChildOf(player.transform)) continue;
                point = other.ClosestPoint(mouth);
                return true;
            }
            point = default;
            return false;
        }

        // Sprite quay sang phải; quay trái thì lật và đảo góc nghiêng.
        private void Face()
        {
            Vector2 look = mode == Mode.Windup || mode == Mode.Lunge ? lungeDirection
                : mode == Mode.Alert || mode == Mode.Chase || mode == Mode.Knockback ? (player != null ? ToPlayer : Vector2.right) // bật lui vẫn quay mặt về người chơi
                : rb.linearVelocity;
            if (Mathf.Abs(look.x) > 0.05f) body.flipX = look.x < 0f;
            float pitch = look.sqrMagnitude > 0.01f ? Mathf.Atan2(look.y, Mathf.Abs(look.x)) * Mathf.Rad2Deg : 0f;
            pitch = Mathf.Clamp(pitch, -45f, 45f);
            var target = Quaternion.Euler(0f, 0f, body.flipX ? -pitch : pitch);
            body.transform.localRotation = Quaternion.RotateTowards(body.transform.localRotation, target, 360f * Time.deltaTime);
        }
    }
}
