using Invasion.Core;
using Invasion.Data;
using UnityEngine;

namespace Invasion.Player
{
    // GDD 10.3: tiếng của người chơi. Tiếng vũ khí nằm trong WeaponConfig.
    // AudioSource có ô Output để sau này nối vào nhóm SFX của AudioMixer.
    [RequireComponent(typeof(AudioSource), typeof(PlayerMovement), typeof(PlayerCombat))]
    public class PlayerAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip dashSound;
        [Tooltip("Bị đánh hoặc đâm gai. Cạn oxy trừ máu liên tục nên không phát.")]
        [SerializeField] private AudioClip hurtSound;
        [SerializeField, Range(0f, 1f)] private float hurtVolume = 0.9f;
        [SerializeField, Range(0f, 1f)] private float weaponVolume = 0.6f;
        [SerializeField, Range(0f, 1f)] private float dashVolume = 0.85f;
        [Tooltip("Đổi cao độ ngẫu nhiên để bắn liên tục không bị lặp đơn điệu.")]
        [SerializeField, Range(0f, 0.2f)] private float pitchJitter = 0.06f;

        private AudioSource source;
        private AudioSource reloadSource; // tách riêng để không bị đổi cao độ, lệch thời gian nạp
        private AudioSource skillSource;  // tiếng kỹ năng cũng phải khớp thời gian tụ lực
        private PlayerMovement movement;
        private PlayerCombat combat;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            reloadSource = gameObject.AddComponent<AudioSource>();
            reloadSource.playOnAwake = false;
            reloadSource.spatialBlend = 0f;
            reloadSource.outputAudioMixerGroup = source.outputAudioMixerGroup;
            skillSource = gameObject.AddComponent<AudioSource>();
            skillSource.playOnAwake = false;
            skillSource.spatialBlend = 0f;
            skillSource.outputAudioMixerGroup = source.outputAudioMixerGroup;
            movement = GetComponent<PlayerMovement>();
            combat = GetComponent<PlayerCombat>();
        }

        private void OnEnable()
        {
            movement.Dashed += OnDashed;
            combat.Used += OnWeaponUsed;
            combat.ReloadStarted += OnReload;
            combat.TargetHit += OnTargetHit;
            combat.SkillCharging += OnSkillCharging;
            combat.SkillCancelled += StopSkill;
            GameEvents.PlayerRespawned += StopReload; // hồi sinh là đầy đạn
            GameEvents.PlayerHit += OnHurt;
        }

        private void OnDisable()
        {
            movement.Dashed -= OnDashed;
            combat.Used -= OnWeaponUsed;
            combat.ReloadStarted -= OnReload;
            combat.TargetHit -= OnTargetHit;
            combat.SkillCharging -= OnSkillCharging;
            combat.SkillCancelled -= StopSkill;
            GameEvents.PlayerRespawned -= StopReload;
            GameEvents.PlayerHit -= OnHurt;
        }

        private void OnHurt() => Play(hurtSound, hurtVolume);
        private void OnReload(WeaponConfig weapon)
        {
            if (weapon.reloadSound != null) reloadSource.PlayOneShot(weapon.reloadSound, weaponVolume);
        }

        private void OnTargetHit(WeaponConfig weapon) => Play(weapon.hitSound, weaponVolume);
        private void OnSkillCharging(WeaponConfig weapon)
        {
            if (weapon.skillSound != null) skillSource.PlayOneShot(weapon.skillSound, 0.9f);
        }

        private void StopSkill() => skillSource.Stop();
        private void StopReload() => reloadSource.Stop();
        private void OnDashed() => Play(dashSound, dashVolume);
        private void OnWeaponUsed(WeaponConfig weapon) => Play(weapon.useSound, weaponVolume);

        private void Play(AudioClip clip, float volume)
        {
            if (clip == null) return;
            source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            source.PlayOneShot(clip, volume);
        }
    }
}
