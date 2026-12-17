using System;
using System.Collections.Generic;
using Invasion.Core;
using Invasion.Data;
using Invasion.World;
using UnityEngine;

namespace Invasion.Player
{
    // MEC-05: chuột trái bắn (giữ để bắn liên tiếp), chuột phải chém, R nạp đạn, Q kỹ năng súng. Chỉ số nằm trong WeaponConfig.
    [RequireComponent(typeof(PlayerMovement), typeof(PlayerWeaponVisual))]
    public class PlayerCombat : MonoBehaviour
    {
        private PlayerInputReader input;
        private PlayerMovement movement;
        private PlayerHealth health;
        private PlayerWeaponVisual weapons;
        private PlayerStun stun;
        private bool Stunned => stun != null && stun.IsStunned;
        private readonly HashSet<IDamageable> slashed = new HashSet<IDamageable>();

        private float fireTimer, knifeTimer, slashDelay;
        private Vector2 slashDirection;
        private bool slashPending;

        private WeaponConfig loadedGun; // băng đạn đang tính cho khẩu nào
        private float reloadTimer;
        private int lastShotFrame = -1;
        private float lastReloadToast;
        private float skillTimer; // giây còn lại tới khi kỹ năng đầy
        private float lastSkillToast;
        private float chargeTimer;
        private WeaponConfig charging; // khẩu đang tụ lực, null = không tụ

        /// <summary>Vừa bắn một viên / vung một nhát (cho âm thanh, VFX).</summary>
        public event Action<WeaponConfig> Used;

        /// <summary>Vừa bắt đầu nạp đạn.</summary>
        public event Action<WeaponConfig> ReloadStarted;

        /// <summary>Đạn vừa trúng một mục tiêu nhận được sát thương.</summary>
        public event Action<WeaponConfig> TargetHit;

        internal void NotifyHit(WeaponConfig weapon) => TargetHit?.Invoke(weapon);

        /// <summary>Vừa bấm Q: bắt đầu tụ lực.</summary>
        public event Action<WeaponConfig> SkillCharging;
        /// <summary>Đang tụ lực thì bị hủy (chết).</summary>
        public event Action SkillCancelled;
        public bool IsCharging => charging != null;
        /// <summary>0 = vừa bấm, 1 = bắn.</summary>
        public float Charge01 => charging == null || charging.skillChargeTime <= 0f
            ? 1f : 1f - Mathf.Clamp01(chargeTimer / charging.skillChargeTime);

        /// <summary>Tụ xong, chiêu vừa bắn ra.</summary>
        public event Action<WeaponConfig> SkillUsed;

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
        /// <summary>Hệ số sát thương đạn thường từ đá đỏ (PlayerEquipment). 1 = gốc.</summary>
        public float DamageMultiplier { get; set; } = 1f;
        /// <summary>Hệ số thời gian giữa hai phát bắn từ đá vàng (PlayerEquipment). Nhỏ hơn 1 = bắn nhanh hơn.</summary>
        public float FireCooldownMultiplier { get; set; } = 1f;
        /// <summary>Số tia mỗi phát (nâng cấp súng 1/2/3 tia). Một phát vẫn chỉ tốn 1 viên.</summary>
        public int Beams { get; set; } = 1;
        /// <summary>Góc giữa hai tia cạnh nhau (độ).</summary>
        public float BeamSpread { get; set; } = 10f;
        /// <summary>Tỉ lệ sát thương mỗi tia khi bắn nhiều tia.</summary>
        public float BeamDamage { get; set; } = 1f;
        /// <summary>Hình đạn theo bậc súng (null = hình của WeaponConfig).</summary>
        public Sprite ProjectileOverride { get; set; }
        /// <summary>Hình tia nổ theo bậc súng (null = hình của WeaponConfig).</summary>
        public Sprite ImpactOverride { get; set; }
        /// <summary>Hình chớp đầu nòng theo bậc súng (null = hình của HandPoseSet). PlayerWeaponVisual đọc.</summary>
        public Sprite MuzzleFlashOverride { get; set; }
        /// <summary>Súng đang trang bị (kỹ năng thuộc về súng này).</summary>
        public WeaponConfig Gun => weapons.Gun;
        public bool HasSkill => weapons.Gun != null && weapons.Gun.skillCooldown > 0f;
        public bool SkillReady => HasSkill && skillTimer <= 0f;
        public float SkillRemaining => Mathf.Max(0f, skillTimer);
        /// <summary>0 = vừa dùng, 1 = đầy.</summary>
        public float Skill01 => HasSkill ? 1f - Mathf.Clamp01(skillTimer / weapons.Gun.skillCooldown) : 0f;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            movement = GetComponent<PlayerMovement>();
            health = GetComponent<PlayerHealth>();
            weapons = GetComponent<PlayerWeaponVisual>();
            stun = GetComponent<PlayerStun>();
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
            skillTimer = loadedGun != null ? loadedGun.skillCooldown : 0f; // bắt đầu từ trống
        }

        public bool UseSkill()
        {
            if (Stunned) return false;
            if (!SkillReady || IsCharging)
            {
                if (HasSkill && Time.unscaledTime - lastSkillToast > 0.75f)
                {
                    lastSkillToast = Time.unscaledTime;
                    GameEvents.RaiseToast("Kỹ năng đang nạp", ToastKind.Warning);
                }
                return false;
            }
            skillTimer = weapons.Gun.skillCooldown;
            charging = weapons.Gun;
            chargeTimer = charging.skillChargeTime;
            LastWeapon = charging;
            SkillCharging?.Invoke(charging);
            if (chargeTimer <= 0f) ReleaseSkill();
            return true;
        }

        // Bắn theo hướng chuột ở thời điểm tụ xong, nên còn chỉnh ngắm được trong lúc tụ.
        private void ReleaseSkill()
        {
            WeaponConfig gun = charging;
            charging = null;
            Vector2 aim = movement.AimDirection;
            SharkShot.Fire(gun, this, weapons.MuzzleFor(aim), aim);
            SkillUsed?.Invoke(gun);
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
            if (skillTimer > 0f) skillTimer -= Time.deltaTime;

            if (health != null && health.IsDead)
            {
                if (IsCharging)
                {
                    charging = null;
                    SkillCancelled?.Invoke();
                }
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

            if (Stunned)
            {
                slashPending = false;
                if (IsCharging) // bị tê giữa lúc tụ lực: hủy và trả lại thanh kỹ năng
                {
                    charging = null;
                    skillTimer = 0f;
                    SkillCancelled?.Invoke();
                }
                return;
            }

            if (input.ReloadPressed) Reload();
            if (input.SkillPressed) UseSkill();
            if (IsCharging)
            {
                if ((chargeTimer -= Time.deltaTime) <= 0f) ReleaseSkill();
                return; // đang tụ lực thì không bắn thường, không chém
            }
            if (movement.IsDashing) return;

            if (input.FirePressed && IsReloading && Time.unscaledTime - lastReloadToast > 0.75f)
            {
                lastReloadToast = Time.unscaledTime;
                GameEvents.RaiseToast("Đang nạp đạn", ToastKind.Warning);
            }

            if (input.MeleePressed) Slash(movement.AimDirection);
            else if (input.FireHeld && knifeTimer <= 0f) Fire(movement.AimDirection);
        }

        public bool Fire(Vector2 direction)
        {
            WeaponConfig gun = weapons.Gun;
            if (gun == null || fireTimer > 0f || IsReloading || Stunned) return false;
            bool limited = gun.magazineSize > 0;
            if (limited && Ammo <= 0)
            {
                Reload();
                return false;
            }
            fireTimer = gun.cooldown * FireCooldownMultiplier;
            Vector2 muzzle = weapons.MuzzleFor(direction);
            int beams = Mathf.Max(1, Beams);
            float damage = gun.damage * DamageMultiplier * (beams > 1 ? BeamDamage : 1f);
            for (int i = 0; i < beams; i++) // các tia xòe đều quanh hướng ngắm
            {
                float angle = (i - (beams - 1) * 0.5f) * BeamSpread;
                Bullet.Fire(gun, transform, muzzle, Quaternion.Euler(0f, 0f, angle) * direction, damage,
                    ProjectileOverride, ImpactOverride);
            }
            lastShotFrame = Time.frameCount;
            LastWeapon = gun;
            Used?.Invoke(gun);
            if (limited && --Ammo <= 0) Reload(); // hết băng thì tự nạp
            return true;
        }

        public bool Slash(Vector2 direction)
        {
            WeaponConfig knife = weapons.Knife;
            if (knife == null || knifeTimer > 0f || Stunned) return false;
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
                if (target is IMeleeTarget armored) armored.TakeMelee(knife.damage, point);
                else target.TakeDamage(knife.damage, point);
                HitEffect.Spawn(weapons.Gun != null ? weapons.Gun.impactSprite : null, point, 0.8f);
            }
        }
    }
}
