using System.Collections;
using Invasion.Core;
using Invasion.Data;
using Invasion.World;
using UnityEngine;

namespace Invasion.Player
{
    // MEC-06: máu giảm do quái, gai hoặc cạn oxy; về 0 → hồi sinh ở checkpoint gần nhất với máu/oxy đầy.
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private PlayerConfig config;

        private PlayerMovement movement;
        private PlayerOxygen oxygen;
        private float invulnerableTimer;
        private Vector2 initialSpawn;

        public float BonusMaxHealth { get; set; }
        public float Max => config.maxHealth + BonusMaxHealth;
        public float Current { get; private set; }
        public float Normalized => Max > 0f ? Current / Max : 0f;
        public bool IsLow => !IsDead && Normalized <= config.lowHealthThreshold;
        public bool IsDead { get; private set; }
        public bool IsInvulnerable => invulnerableTimer > 0f || (movement != null && movement.IsDashing && config.dashInvulnerable);

        /// <summary>Debug: không nhận sát thương.</summary>
        public bool GodMode { get; set; }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            oxygen = GetComponent<PlayerOxygen>();
            initialSpawn = transform.position;
            Current = Max;
        }

        private void Update()
        {
            if (invulnerableTimer > 0f) invulnerableTimer -= Time.deltaTime;
        }

        /// <summary>
        /// Nhận sát thương. continuous = true cho sát thương theo thời gian (cạn oxy):
        /// bỏ qua bất tử và không kích hoạt thời gian bất tử.
        /// </summary>
        public void TakeDamage(float amount, bool continuous = false)
        {
            if (IsDead || GodMode || amount <= 0f) return;

            if (!continuous)
            {
                if (IsInvulnerable) return;
                invulnerableTimer = config.hitInvulnerability;
                GameEvents.RaisePlayerHit();
            }

            Current = Mathf.Max(0f, Current - amount);
            if (Current <= 0f) Die();
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            Current = Mathf.Min(Max, Current + amount);
        }

        public void Kill()
        {
            if (IsDead) return;
            Current = 0f;
            Die();
        }

        private void Die()
        {
            IsDead = true;
            GameEvents.RaisePlayerDied();
            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            yield return new WaitForSeconds(config.respawnDelay);
            Respawn();
        }

        public void Respawn()
        {
            Vector2 position = Checkpoint.Active != null ? Checkpoint.Active.RespawnPosition : initialSpawn;
            movement.Teleport(position);
            Current = Max;
            if (oxygen != null) oxygen.Refill();
            invulnerableTimer = config.hitInvulnerability;
            IsDead = false;
            GameEvents.RaisePlayerRespawned();
        }
    }
}
