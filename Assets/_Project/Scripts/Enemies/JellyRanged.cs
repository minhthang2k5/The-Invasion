using Invasion.World;
using UnityEngine;

namespace Invasion.Enemies
{
    // GDD 7.3 sứa tím: giữ khoảng cách và bắn điện tầm xa. Lơ lửng -> thấy người chơi -> giữ cự ly
    // -> tụ điện (báo trước) -> bắn các tia toả quạt -> nghỉ.
    [RequireComponent(typeof(AudioSource))]
    public class JellyRanged : EnemyBase
    {
        private enum Mode { Hover, Engage, Charge, Fire, Hurt }

        [SerializeField] private SpriteRenderer chargeEffect;
        [SerializeField] private Sprite[] chargeFrames;
        [SerializeField] private Sprite[] boltFrames;
        [SerializeField] private Sprite[] hitFrames;
        [Tooltip("Chỗ tia điện phóng ra (dưới vòm chuông), so với tâm sứa.")]
        [SerializeField] private Vector2 muzzle = new Vector2(-0.04f, 0.12f);

        private Mode mode;
        private float timer, cooldown, stingTimer;
        private Vector2 wanted;
        private Collider2D[] playerColliders;
        private AudioSource sound;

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
            cooldown = config.fireCooldown * 0.5f;
            if (chargeEffect != null) chargeEffect.enabled = false;
            if (sound != null) sound.Stop();
            Enter(Mode.Hover);
        }

        protected override void OnHurt()
        {
            // Đang tụ điện thì không ngắt, để bắn liên tục không khoá được nó.
            if (mode == Mode.Charge || mode == Mode.Fire) return;
            Enter(Mode.Hurt);
        }

        private void Enter(Mode next)
        {
            mode = next;
            chargeEffect.enabled = next == Mode.Charge;
            switch (next)
            {
                case Mode.Hover: Play("Idle"); break;
                case Mode.Engage: Play("Idle"); break;
                case Mode.Charge:
                    timer = config.windupTime;
                    Play("Charge");
                    if (config.attackSound != null) sound.PlayOneShot(config.attackSound, 0.85f);
                    break;
                case Mode.Fire: timer = config.recoverTime; Play("Fire"); break;
                case Mode.Hurt: timer = config.hurtTime; Play("Hurt"); break;
            }
        }

        protected override void Update()
        {
            base.Update();
            // Bị hạ giữa lúc tụ điện: tắt hiệu ứng và tiếng.
            if (!IsDead) return;
            if (chargeEffect.enabled)
            {
                chargeEffect.enabled = false;
                sound.Stop();
            }
        }

        protected override void Think(float dt)
        {
            timer -= dt;
            cooldown -= dt;
            stingTimer -= dt;
            bool attackable = PlayerAttackable;
            float distance = attackable ? ToPlayer.magnitude : float.MaxValue;

            switch (mode)
            {
                case Mode.Hover:
                    // Bập bềnh quanh chỗ cũ.
                    wanted = Vector2.ClampMagnitude(home + new Vector2(Mathf.Sin(Time.time * 0.7f), Mathf.Sin(Time.time * 1.6f) * 0.5f)
                        * config.patrolRadius - rb.position, config.patrolSpeed);
                    if (distance <= config.detectRange && CanSeePlayer()) Enter(Mode.Engage);
                    break;

                case Mode.Engage:
                    if (!attackable || distance > config.loseRange) { Enter(Mode.Hover); break; }
                    Vector2 toward = ToPlayer.normalized;
                    wanted = distance < config.keepMin ? -toward * config.chaseSpeed
                        : distance > config.keepMax ? toward * config.chaseSpeed
                        : new Vector2(0f, Mathf.Sin(Time.time * 1.8f) * config.patrolSpeed);
                    if (cooldown <= 0f && distance <= config.detectRange && CanSeePlayer()) Enter(Mode.Charge);
                    break;

                case Mode.Charge:
                    wanted = Vector2.zero;
                    float charged = 1f - Mathf.Clamp01(timer / config.windupTime);
                    if (chargeFrames.Length > 0)
                        chargeEffect.sprite = chargeFrames[Mathf.Min(chargeFrames.Length - 1, (int)(charged * chargeFrames.Length))];
                    if (timer <= 0f)
                    {
                        if (attackable) Shoot();
                        cooldown = config.fireCooldown;
                        Enter(Mode.Fire);
                    }
                    break;

                case Mode.Fire:
                    wanted = Vector2.zero;
                    if (timer <= 0f) Enter(attackable ? Mode.Engage : Mode.Hover);
                    break;

                case Mode.Hurt:
                    wanted = Vector2.zero;
                    if (timer <= 0f) Enter(attackable ? Mode.Engage : Mode.Hover);
                    break;
            }

            if (attackable) Sting();
        }

        private void FixedUpdate()
        {
            if (IsDead) return;
            rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, wanted, config.acceleration * Time.fixedDeltaTime);
        }

        private void Shoot()
        {
            Vector2 origin = rb.position + muzzle;
            Vector2 aim = (Vector2)player.transform.position - origin;
            float middle = (config.boltCount - 1) * 0.5f;
            for (int i = 0; i < config.boltCount; i++)
            {
                Vector2 direction = Quaternion.Euler(0f, 0f, (i - middle) * config.boltSpread) * aim.normalized;
                ElectricBolt.Fire(boltFrames, hitFrames, origin, direction, config.boltSpeed, config.boltRange,
                    config.boltRadius, config.damage, config.stunDuration, player);
            }
        }

        // Chạm vào xúc tu thì bị đốt.
        private void Sting()
        {
            if (stingTimer > 0f || player.IsInvulnerable) return;
            foreach (var other in playerColliders)
            {
                ColliderDistance2D gap = Hitbox.Distance(other);
                if (!gap.isValid || gap.distance > 0.02f) continue;
                player.TakeDamage(config.contactDamage);
                SpriteBurst.Spawn(hitFrames, (gap.pointA + gap.pointB) * 0.5f, 16f);
                stingTimer = 1f;
                return;
            }
        }
    }
}
