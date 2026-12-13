using Invasion.Data;
using UnityEngine;

namespace Invasion.Player
{
    // Hiệu ứng tại đầu nòng của kỹ năng súng: tụ lực (bám theo nòng, theo hướng ngắm) rồi chớp bung lúc bắn.
    [RequireComponent(typeof(PlayerCombat), typeof(PlayerWeaponVisual))]
    [DefaultExecutionOrder(150)] // sau khi hình nhân vật đã xoay xong
    public class PlayerSkillFx : MonoBehaviour
    {
        private const float BurstFps = 16f;

        private PlayerCombat combat;
        private PlayerMovement movement;
        private PlayerWeaponVisual weapons;
        private SpriteRenderer fx;
        private Sprite[] burst;
        private float burstTime = -1f;

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            movement = GetComponent<PlayerMovement>();
            weapons = GetComponent<PlayerWeaponVisual>();
            fx = new GameObject("SkillFx").AddComponent<SpriteRenderer>();
            fx.transform.SetParent(transform, false);
            fx.sortingOrder = 19;
            fx.enabled = false;
        }

        private void OnEnable()
        {
            combat.SkillUsed += OnReleased;
            combat.SkillCancelled += Hide;
        }

        private void OnDisable()
        {
            combat.SkillUsed -= OnReleased;
            combat.SkillCancelled -= Hide;
        }

        private void OnReleased(WeaponConfig gun)
        {
            burst = gun.skillBurstFrames;
            burstTime = 0f;
        }

        private void Hide()
        {
            burstTime = -1f;
            fx.enabled = false;
        }

        private void LateUpdate()
        {
            Sprite sprite = null;
            if (combat.IsCharging)
            {
                Sprite[] frames = combat.Gun.skillChargeFrames;
                if (frames != null && frames.Length > 0)
                    sprite = frames[Mathf.Min(frames.Length - 1, (int)(combat.Charge01 * frames.Length))];
            }
            else if (burstTime >= 0f && burst != null)
            {
                int i = (int)(burstTime * BurstFps);
                if (i < burst.Length) sprite = burst[i];
                else burstTime = -1f;
                if (burstTime >= 0f) burstTime += Time.deltaTime;
            }

            fx.enabled = sprite != null;
            if (sprite == null) return;
            fx.sprite = sprite;
            fx.transform.position = weapons.MuzzleFor(movement.AimDirection);
        }
    }
}
