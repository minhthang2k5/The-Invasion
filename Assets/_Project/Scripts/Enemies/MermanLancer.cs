using UnityEngine;

namespace Invasion.Enemies
{
    // MEC-05: người cá thương thủ. Tuần tra -> phát hiện -> đuổi -> (gần) đâm giáo | (tầm trung) chiêu Lao Thương.
    // Lao Thương: nhắm giáo ngang (telegraph, khoá hướng sớm để né được) -> lao thẳng -> đâm -> nghỉ.
    // Thời lượng từng đoạn nằm trong EnemyConfig, khớp với animation (merman_attack / merman_charge).
    [RequireComponent(typeof(AudioSource))]
    public class MermanLancer : EnemyBase
    {
        private enum Mode { Patrol, Chase, Stab, Charge, Hurt }

        private Mode mode;
        private float elapsed, stabCooldown, chargeCooldown, contactCooldown, deadTime;
        private int patrolDirection = 1;
        private Vector2 wanted;
        private Vector2 aimDirection = Vector2.right;
        private bool hitDone, stabSoundDone;
        private Collider2D[] playerColliders;
        private AudioSource sound;

        private bool Dashing => mode == Mode.Charge && elapsed >= config.chargeTelegraph
                                && elapsed < config.chargeTelegraph + config.chargeDash;

        protected override void Start()
        {
            sound = GetComponent<AudioSource>();
            sound.spatialBlend = 0f;
            gameObject.AddComponent<Invasion.Audio.AudioChannelVolume>(); // theo thanh Tiếng game
            base.Start();
            if (player != null) playerColliders = player.GetComponentsInChildren<Collider2D>();
        }

        protected override void OnRestored()
        {
            deadTime = 0f;
            stabCooldown = 0f;
            chargeCooldown = 2f; // vừa hồi lại thì chưa lao ngay
            if (body != null)
            {
                body.transform.localRotation = Quaternion.identity;
                body.transform.localPosition = Vector3.zero;
            }
            Enter(Mode.Patrol);
        }

        protected override void OnHurt()
        {
            // Đang ra đòn thì không ngắt, để bắn liên tục không khoá được nó.
            if (mode == Mode.Stab || mode == Mode.Charge || mode == Mode.Hurt) return;
            if (config.hurtTime > 0f) Enter(Mode.Hurt);
        }

        private void Enter(Mode next)
        {
            mode = next;
            elapsed = 0f;
            hitDone = false;
            stabSoundDone = false;
            switch (next)
            {
                case Mode.Patrol:
                case Mode.Chase:
                    Play("Swim");
                    break;
                case Mode.Stab:
                    if (PlayerAttackable) aimDirection = ToPlayer.normalized;
                    Play("Attack");
                    break;
                case Mode.Charge:
                    if (PlayerAttackable) aimDirection = ToPlayer.normalized;
                    Play("Charge");
                    if (config.attackSound != null) sound.PlayOneShot(config.attackSound, 0.9f);
                    break;
                case Mode.Hurt:
                    Play("Hurt");
                    break;
            }
        }

        protected override void Update()
        {
            base.Update();
            if (Time.timeScale == 0f) return;
            if (!IsDead) { deadTime = 0f; return; }

            // Chết: chìm xuống, ngả ra và mờ dần (chưa có animation chết riêng).
            deadTime += Time.deltaTime;
            float t = Mathf.Clamp01(deadTime / 1f);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, (body.flipX ? 1f : -1f) * 80f * t);
            body.transform.localPosition = new Vector3(0f, -1.2f * t, 0f);
            body.color = new Color(1f, 1f, 1f, 1f - t);
        }

        protected override void Think(float dt)
        {
            elapsed += dt;
            stabCooldown -= dt;
            chargeCooldown -= dt;
            contactCooldown -= dt;
            bool attackable = PlayerAttackable;
            float distance = attackable ? ToPlayer.magnitude : float.MaxValue;
            animator.speed = mode == Mode.Chase ? 1.8f : 1f;

            switch (mode)
            {
                case Mode.Patrol:
                    float offset = rb.position.x - home.x;
                    if (Mathf.Abs(offset) > config.patrolRadius) patrolDirection = offset > 0f ? -1 : 1;
                    float backToDepth = Mathf.Clamp(home.y - rb.position.y, -1f, 1f);
                    wanted = new Vector2(patrolDirection, backToDepth * 0.8f + Mathf.Sin(Time.time * 1.5f) * 0.25f) * config.patrolSpeed;
                    if (distance <= config.detectRange && CanSeePlayer()) Enter(Mode.Chase);
                    break;

                case Mode.Chase:
                    if (!attackable || distance > config.loseRange) { Enter(Mode.Patrol); break; }
                    bool visible = CanSeePlayer();
                    if (visible && chargeCooldown <= 0f && distance >= config.chargeMinRange && distance <= config.chargeMaxRange)
                    {
                        Enter(Mode.Charge);
                        break;
                    }
                    if (visible && stabCooldown <= 0f && distance <= config.stabRange)
                    {
                        Enter(Mode.Stab);
                        break;
                    }
                    wanted = distance > config.stabRange * 0.85f ? ToPlayer.normalized * config.chaseSpeed : Vector2.zero;
                    break;

                case Mode.Stab:
                    StabStep(attackable);
                    break;

                case Mode.Charge:
                    ChargeStep(attackable);
                    break;

                case Mode.Hurt:
                    wanted = Vector2.zero;
                    if (elapsed >= config.hurtTime) Enter(attackable ? Mode.Chase : Mode.Patrol);
                    break;
            }

            if (attackable && mode != Mode.Stab && mode != Mode.Charge) TouchDamage();
            Face();
        }

        private void StabStep(bool attackable)
        {
            wanted = Vector2.zero;
            if (attackable && elapsed < config.stabWindup * 0.7f) aimDirection = ToPlayer.normalized;
            if (!stabSoundDone && elapsed >= Mathf.Max(0f, config.stabWindup - 0.2f))
            {
                stabSoundDone = true; // tiếng vút rơi đúng lúc vung giáo
                if (config.stabSound != null) sound.PlayOneShot(config.stabSound, 0.9f);
            }

            float hitEnd = config.stabWindup + config.stabActive;
            if (elapsed >= config.stabWindup && elapsed < hitEnd)
            {
                wanted = aimDirection * config.lungeSpeed;
                SpearHit(config.stabReach, config.stabWidth, config.stabDamage);
                if (hitDone) { wanted = Vector2.zero; rb.linearVelocity = -aimDirection * 1.5f; } // trúng rồi thì khựng lại, không xuyên qua người chơi
            }
            if (elapsed >= hitEnd + config.stabRecover)
            {
                stabCooldown = config.stabCooldown;
                Enter(attackable ? Mode.Chase : Mode.Patrol);
            }
        }

        private void ChargeStep(bool attackable)
        {
            float dashEnd = config.chargeTelegraph + config.chargeDash;
            if (elapsed < config.chargeTelegraph)
            {
                wanted = Vector2.zero;
                // Ngắm theo người chơi tới thời điểm khoá, rồi giữ hướng để còn né được.
                if (attackable && elapsed < config.chargeLockTime) aimDirection = ToPlayer.normalized;
            }
            else if (elapsed < dashEnd)
            {
                wanted = aimDirection * config.chargeSpeed;
                SpearHit(config.chargeReach, config.chargeWidth, config.chargeDamage);
                if (hitDone)
                {
                    // Đâm trúng thì dừng lao ngay, lùi nhẹ ra, không bay xuyên qua người chơi.
                    elapsed = dashEnd;
                    wanted = Vector2.zero;
                    rb.linearVelocity = -aimDirection * 3f;
                }
            }
            else
            {
                wanted = Vector2.zero;
                if (elapsed >= dashEnd + config.chargeRecover)
                {
                    chargeCooldown = config.chargeCooldown;
                    stabCooldown = Mathf.Max(stabCooldown, 0.6f);
                    Enter(attackable ? Mode.Chase : Mode.Patrol);
                }
            }
        }

        private void FixedUpdate()
        {
            if (IsDead) return;
            float rate = Dashing ? 200f : config.acceleration * (mode == Mode.Charge ? 3f : 1f);
            rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, wanted, rate * Time.fixedDeltaTime);
        }

        // Mũi giáo là hình chữ nhật dài từ tâm quái theo hướng đâm. Mỗi đòn chỉ trúng một lần; đang dash thì lách qua được.
        private void SpearHit(float reach, float width, float damage)
        {
            if (hitDone || !PlayerAttackable || player.IsInvulnerable) return;
            Vector2 center = rb.position + aimDirection * (reach * 0.5f);
            float angle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
            foreach (var other in Physics2D.OverlapBoxAll(center, new Vector2(reach, width), angle))
            {
                if (!other.transform.IsChildOf(player.transform)) continue;
                hitDone = true;
                player.TakeDamage(damage);
                if (config.biteSound != null) sound.PlayOneShot(config.biteSound, 0.95f);
                break;
            }
        }

        // Thân quái đụng người chơi (không đang ra đòn) thì gây sát thương nhẹ.
        private void TouchDamage()
        {
            if (contactCooldown > 0f || player.IsInvulnerable || playerColliders == null) return;
            foreach (var other in playerColliders)
            {
                ColliderDistance2D gap = Hitbox.Distance(other);
                if (!gap.isValid || gap.distance > 0.02f) continue;
                player.TakeDamage(config.contactDamage);
                contactCooldown = 1f;
                return;
            }
        }

        // Sprite quay sang phải; quay trái thì lật. Lao Thương xoay cả thân theo hướng lao.
        private void Face()
        {
            Vector2 look = mode == Mode.Stab || mode == Mode.Charge ? aimDirection
                : mode == Mode.Chase && player != null ? ToPlayer
                : rb.linearVelocity;
            if (Mathf.Abs(look.x) > 0.05f) body.flipX = look.x < 0f;

            float pitch = 0f;
            if ((mode == Mode.Stab || mode == Mode.Charge) && look.sqrMagnitude > 0.01f)
            {
                float limit = mode == Mode.Charge ? 55f : 25f;
                pitch = Mathf.Clamp(Mathf.Atan2(look.y, Mathf.Abs(look.x)) * Mathf.Rad2Deg, -limit, limit);
            }
            var target = Quaternion.Euler(0f, 0f, body.flipX ? -pitch : pitch);
            body.transform.localRotation = Quaternion.RotateTowards(body.transform.localRotation, target, 540f * Time.deltaTime);
        }
    }
}
