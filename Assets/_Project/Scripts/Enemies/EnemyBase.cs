using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using Invasion.World;
using UnityEngine;

namespace Invasion.Enemies
{
    // MEC-05: khung chung cho quái: máu, nháy khi trúng, chết, hồi lại khi người chơi hồi sinh.
    // Lớp con viết hành vi trong Think().
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        private const float DeathDuration = 1.1f;

        [SerializeField] protected EnemyConfig config;
        [SerializeField] protected SpriteRenderer body;
        [SerializeField] protected Animator animator;
        [SerializeField] private Transform healthBar;
        [SerializeField] private Transform healthFill;

        protected Rigidbody2D rb;
        protected PlayerHealth player;
        protected Vector2 home;

        private Collider2D hitbox;
        private PlayerOxygen playerOxygen;
        private float flashTimer, deathTimer, barTimer, fillWidth;
        private string currentState;

        protected Collider2D Hitbox => hitbox;
        public float Health { get; private set; }
        public bool IsDead { get; private set; }
        /// <summary>Khóa ổn định của chỗ spawn (scene + loại + vị trí gốc): chống farm XP khi quái hồi lại.</summary>
        public string SpawnKey { get; private set; }
        public string State => currentState;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            hitbox = GetComponent<Collider2D>();
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            home = transform.position;
            SpawnKey = $"{gameObject.scene.name}/{(config != null ? config.id : name)}@{Mathf.RoundToInt(home.x * 10f)},{Mathf.RoundToInt(home.y * 10f)}";
            fillWidth = healthFill.localScale.x;
        }

        protected virtual void Start()
        {
            player = FindAnyObjectByType<PlayerHealth>();
            if (player != null)
            {
                playerOxygen = player.GetComponent<PlayerOxygen>();
                // Không xô đẩy người chơi: sát thương tính bằng vùng cắn.
                foreach (var other in player.GetComponentsInChildren<Collider2D>())
                    Physics2D.IgnoreCollision(hitbox, other);
            }
            Restore();
        }

        protected virtual void OnEnable() => GameEvents.PlayerRespawned += Restore;

        protected virtual void OnDestroy() => GameEvents.PlayerRespawned -= Restore;

        /// <summary>Người chơi còn đánh được không (sống, ngoài trạm an toàn).</summary>
        protected bool PlayerAttackable =>
            player != null && !player.IsDead && (playerOxygen == null || !playerOxygen.InSafeZone);

        protected Vector2 ToPlayer => (Vector2)player.transform.position - rb.position;

        /// <summary>Không bị tường che.</summary>
        protected bool CanSeePlayer()
        {
            foreach (var hit in Physics2D.LinecastAll(rb.position, player.transform.position))
            {
                Collider2D other = hit.collider;
                if (other.isTrigger || other == hitbox) continue;
                if (other.transform.IsChildOf(player.transform) || other.GetComponentInParent<IDamageable>() != null) continue;
                return false;
            }
            return true;
        }

        protected void Play(string state)
        {
            currentState = state;
            animator.Play(state, 0, 0f);
        }

        public virtual void TakeDamage(float amount, Vector2 hitPoint)
        {
            if (IsDead) return;
            Health = Mathf.Max(0f, Health - amount);
            flashTimer = 0.09f;
            barTimer = 2.5f;
            if (Health > 0f)
            {
                OnHurt();
                return;
            }

            IsDead = true;
            deathTimer = DeathDuration;
            hitbox.enabled = false;
            rb.linearVelocity = Vector2.zero;
            body.color = Color.white;
            healthBar.gameObject.SetActive(false);
            Play("Death");
            GameEvents.RaiseEnemyKilled(config.id, rb.position, SpawnKey);
        }

        protected virtual void OnHurt() { }

        /// <summary>Đầy máu, về chỗ cũ (quái thường hồi lại sau khi người chơi chết).</summary>
        public void Restore()
        {
            IsDead = false;
            Health = config.maxHealth;
            flashTimer = barTimer = 0f;
            rb.position = home;
            transform.position = home;
            rb.linearVelocity = Vector2.zero;
            hitbox.enabled = true;
            body.enabled = true;
            body.color = Color.white;
            healthBar.gameObject.SetActive(false);
            OnRestored();
        }

        protected virtual void OnRestored() { }

        protected virtual void Update()
        {
            if (Time.timeScale == 0f) return;
            if (IsDead)
            {
                // Giữ object (đã ẩn) để còn hồi lại được.
                if (deathTimer > 0f && (deathTimer -= Time.deltaTime) <= 0f) body.enabled = false;
                return;
            }

            if (flashTimer > 0f) flashTimer -= Time.deltaTime;
            body.color = flashTimer > 0f ? new Color(1f, 0.55f, 0.55f) : Color.white;

            if (barTimer > 0f) barTimer -= Time.deltaTime;
            healthBar.gameObject.SetActive(barTimer > 0f);
            float t = Health / config.maxHealth;
            healthFill.localScale = new Vector3(fillWidth * t, healthFill.localScale.y, 1f);
            healthFill.localPosition = new Vector3(-fillWidth * (1f - t) * 0.5f, 0f, 0f);

            Think(Time.deltaTime);
        }

        protected abstract void Think(float dt);
    }
}
