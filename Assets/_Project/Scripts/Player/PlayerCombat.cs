using System;
using System.Collections.Generic;
using Invasion.Data;
using Invasion.World;
using UnityEngine;

namespace Invasion.Player
{
    // MEC-05: chuột trái bắn (giữ để bắn liên tiếp), chuột phải chém. Chỉ số nằm trong WeaponConfig.
    [RequireComponent(typeof(PlayerMovement), typeof(PlayerWeaponVisual))]
    public class PlayerCombat : MonoBehaviour
    {
        private PlayerInputReader input;
        private PlayerMovement movement;
        private PlayerHealth health;
        private PlayerWeaponVisual weapons;
        private readonly HashSet<IDamageable> slashed = new HashSet<IDamageable>();

        private float fireTimer, knifeTimer, slashDelay;
        private Vector2 slashDirection;
        private bool slashPending;

        /// <summary>Vừa bắn một viên / vung một nhát (cho âm thanh, VFX).</summary>
        public event Action<WeaponConfig> Used;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            movement = GetComponent<PlayerMovement>();
            health = GetComponent<PlayerHealth>();
            weapons = GetComponent<PlayerWeaponVisual>();
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            fireTimer -= Time.deltaTime;
            knifeTimer -= Time.deltaTime;

            if (health != null && health.IsDead)
            {
                slashPending = false;
                return;
            }

            if (slashPending && (slashDelay -= Time.deltaTime) <= 0f)
            {
                slashPending = false;
                ApplySlash(slashDirection);
            }

            if (movement.IsDashing) return;

            if (input.MeleePressed) Slash(movement.AimDirection);
            else if (input.FireHeld && knifeTimer <= 0f) Fire(movement.AimDirection);
        }

        public bool Fire(Vector2 direction)
        {
            WeaponConfig gun = weapons.Gun;
            if (gun == null || fireTimer > 0f) return false;
            fireTimer = gun.cooldown;
            Bullet.Fire(gun, transform, weapons.MuzzleFor(direction), direction);
            Used?.Invoke(gun);
            return true;
        }

        public bool Slash(Vector2 direction)
        {
            WeaponConfig knife = weapons.Knife;
            if (knife == null || knifeTimer > 0f) return false;
            knifeTimer = knife.cooldown;
            slashDirection = direction.normalized;
            slashDelay = knife.hitDelay;
            slashPending = true;
            Used?.Invoke(knife);
            return true;
        }

        private void ApplySlash(Vector2 direction)
        {
            WeaponConfig knife = weapons.Knife;
            Vector2 center = (Vector2)transform.position + direction * knife.reach;
            slashed.Clear();
            foreach (Collider2D other in Physics2D.OverlapCircleAll(center, knife.hitRadius))
            {
                if (other.transform.IsChildOf(transform)) continue;
                var target = other.GetComponentInParent<IDamageable>();
                if (target == null || !slashed.Add(target)) continue; // mỗi mục tiêu một lần mỗi nhát
                Vector2 point = other.ClosestPoint(center);
                target.TakeDamage(knife.damage, point);
                HitEffect.Spawn(weapons.Gun != null ? weapons.Gun.impactSprite : null, point, 0.8f);
            }
        }
    }
}
