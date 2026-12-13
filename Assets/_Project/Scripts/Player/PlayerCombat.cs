using System;
using System.Collections.Generic;
using Invasion.Core;
using Invasion.Data;
using Invasion.World;
using UnityEngine;

namespace Invasion.Player
{
    // MEC-05: chuột trái bắn (giữ để bắn liên tiếp), chuột phải chém, R nạp đạn. Chỉ số nằm trong WeaponConfig.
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

        private WeaponConfig loadedGun; // băng đạn đang tính cho khẩu nào
        private float reloadTimer;
        private int lastShotFrame = -1;
        private float lastReloadToast;

        /// <summary>Vừa bắn một viên / vung một nhát (cho âm thanh, VFX).</summary>
        public event Action<WeaponConfig> Used;

        /// <summary>Vừa bắt đầu nạp đạn.</summary>
        public event Action<WeaponConfig> ReloadStarted;

        /// <summary>Đạn vừa trúng một mục tiêu nhận được sát thương.</summary>
        public event Action<WeaponConfig> TargetHit;

        internal void NotifyHit(WeaponConfig weapon) => TargetHit?.Invoke(weapon);

        /// <summary>Số viên còn trong băng.</summary>
        public int Ammo { get; private set; }
        public bool IsReloading => reloadTimer > 0f;
        /// <summary>0 = vừa bắt đầu nạp, 1 = đầy.</summary>
        public float Reload01 => IsReloading && loadedGun != null ? 1f - Mathf.Clamp01(reloadTimer / loadedGun.reloadTime) : 1f;
        public float KnifeReady01 => weapons.Knife == null || weapons.Knife.cooldown <= 0f
            ? 1f : 1f - Mathf.Clamp01(knifeTimer / weapons.Knife.cooldown);
        /// <summary>Vũ khí vừa dùng gần nhất (HUD đổi hình theo nó).</summary>
        public WeaponConfig LastWeapon { get; private set; }
        /// <summary>Còn bắn được, hoặc vừa bắn viên cuối trong frame này (để vẫn phát hình bắn).</summary>
        public bool CanShoot => !IsReloading || lastShotFrame == Time.frameCount;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            movement = GetComponent<PlayerMovement>();
            health = GetComponent<PlayerHealth>();
            weapons = GetComponent<PlayerWeaponVisual>();
        }

        private void OnEnable() => GameEvents.PlayerRespawned += Refill;
        private void OnDisable() => GameEvents.PlayerRespawned -= Refill;

        private void Start()
        {
            Refill();
            LastWeapon = weapons.Gun;
        }

        private void Refill()
        {
            loadedGun = weapons.Gun;
            Ammo = loadedGun != null ? loadedGun.magazineSize : 0;
            reloadTimer = 0f;
        }

        public void Reload()
        {
            WeaponConfig gun = weapons.Gun;
            if (gun == null || gun.magazineSize <= 0 || IsReloading || Ammo >= gun.magazineSize) return;
            reloadTimer = Mathf.Max(0.01f, gun.reloadTime);
            LastWeapon = gun;
            ReloadStarted?.Invoke(gun);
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

            if (weapons.Gun != loadedGun) Refill();
            if (IsReloading && (reloadTimer -= Time.deltaTime) <= 0f) Ammo = loadedGun.magazineSize;

            if (slashPending && (slashDelay -= Time.deltaTime) <= 0f)
            {
                slashPending = false;
                ApplySlash(slashDirection);
            }

            if (input.ReloadPressed) Reload();
            if (movement.IsDashing) return;

            if (input.FirePressed && IsReloading && Time.unscaledTime - lastReloadToast > 0.75f)
            {
                lastReloadToast = Time.unscaledTime;
                GameEvents.RaiseToast("Đang nạp đạn");
            }

            if (input.MeleePressed) Slash(movement.AimDirection);
            else if (input.FireHeld && knifeTimer <= 0f) Fire(movement.AimDirection);
        }

        public bool Fire(Vector2 direction)
        {
            WeaponConfig gun = weapons.Gun;
            if (gun == null || fireTimer > 0f || IsReloading) return false;
            bool limited = gun.magazineSize > 0;
            if (limited && Ammo <= 0)
            {
                Reload();
                return false;
            }
            fireTimer = gun.cooldown;
            Bullet.Fire(gun, transform, weapons.MuzzleFor(direction), direction);
            lastShotFrame = Time.frameCount;
            LastWeapon = gun;
            Used?.Invoke(gun);
            if (limited && --Ammo <= 0) Reload(); // hết băng thì tự nạp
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
            LastWeapon = knife;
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
