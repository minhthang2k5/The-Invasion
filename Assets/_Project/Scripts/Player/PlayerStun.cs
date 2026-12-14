using Invasion.Core;
using Invasion.Data;
using UnityEngine;

namespace Invasion.Player
{
    // Tê liệt (trúng điện sứa): đứng im, không dash/bắn/chém/tương tác. Hết tê có một khoảng miễn nhiễm
    // để không bị khóa liên tục. Lớp hiệu ứng điện nằm ở đây; thân đổi màu do state "Stun" của Animator.
    [RequireComponent(typeof(PlayerHealth))]
    public class PlayerStun : MonoBehaviour
    {
        [SerializeField] private PlayerConfig config;
        [SerializeField] private SpriteRenderer effect;
        [SerializeField] private Sprite[] effectFrames;
        [SerializeField] private float effectFps = 14f;

        private PlayerHealth health;
        private float timer, immuneTimer;

        public bool IsStunned => timer > 0f;

        private void Awake()
        {
            health = GetComponent<PlayerHealth>();
            if (effect != null) effect.enabled = false;
        }

        private void OnEnable()
        {
            GameEvents.PlayerDied += Clear;
            GameEvents.PlayerRespawned += Clear;
        }

        private void OnDisable()
        {
            GameEvents.PlayerDied -= Clear;
            GameEvents.PlayerRespawned -= Clear;
        }

        /// <summary>Làm tê liệt. Trả về false nếu đang tê, đang miễn nhiễm hoặc đã chết.</summary>
        public bool Stun(float duration)
        {
            if (duration <= 0f || immuneTimer > 0f || health.IsDead) return false;
            timer = duration;
            immuneTimer = duration + config.stunImmunity;
            GameEvents.RaiseToast("Tê liệt!");
            return true;
        }

        private void Clear()
        {
            timer = immuneTimer = 0f;
            if (effect != null) effect.enabled = false;
        }

        private void Update()
        {
            if (immuneTimer > 0f) immuneTimer -= Time.deltaTime;
            if (timer > 0f) timer -= Time.deltaTime;

            if (effect == null) return;
            effect.enabled = IsStunned;
            if (IsStunned && effectFrames.Length > 0)
                effect.sprite = effectFrames[(int)(Time.time * effectFps) % effectFrames.Length];
        }
    }
}
