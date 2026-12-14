using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // ENT-OXY-01 (MEC-03): điểm oxy nhỏ.
    // Sẵn sàng → người chơi trong tầm bấm E → hồi 1/3 oxy tối đa (không vượt 100%) → Đang hồi → Sẵn sàng sau resetTime.
    // Bấm khi đang hồi hoặc khi oxy đã đầy: không hồi, không tiêu lượt, báo trạng thái.
    public class OxygenPoint : InteractableBase
    {
        [SerializeField] private OxygenConfig config;
        [Tooltip("Hình hiển thị đổi màu theo trạng thái.")]
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Color readyColor = new Color(0.3f, 0.85f, 1f);
        [SerializeField] private Color rechargingColor = new Color(0.35f, 0.4f, 0.45f);
        [Tooltip("Tùy chọn: đèn (Light2D) hoặc hiệu ứng bật khi sẵn sàng, tắt khi đang hồi.")]
        [SerializeField] private Behaviour readyEffect;

        private float rechargeTimer;

        public bool IsReady => rechargeTimer <= 0f;
        public float RechargeRemaining => Mathf.Max(0f, rechargeTimer);
        /// <summary>0 = vừa dùng, 1 = sẵn sàng.</summary>
        public float Recharge01 => config.pointResetTime <= 0f ? 1f : 1f - Mathf.Clamp01(rechargeTimer / config.pointResetTime);

        public override string Prompt => IsReady
            ? "[E] Nạp oxy"
            : $"Điểm oxy đang hồi ({Mathf.CeilToInt(rechargeTimer)}s)";

        private AudioSource sound;

        private void Start()
        {
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0f;
            UpdateVisual();
        }

        private void Update()
        {
            if (rechargeTimer <= 0f) return;
            rechargeTimer -= Time.deltaTime;
            if (rechargeTimer > 0f) return;
            UpdateVisual();
            Play(config.readySound, HearingVolume());
        }

        public override void Interact(PlayerInteractor player)
        {
            if (!IsReady)
            {
                GameEvents.RaiseToast("Điểm oxy đang hồi", ToastKind.Warning);
                return;
            }

            var oxygen = player.GetComponent<PlayerOxygen>();
            if (oxygen == null) return;
            if (oxygen.IsFull)
            {
                GameEvents.RaiseToast("Oxy đã đầy", ToastKind.Warning);
                return;
            }

            oxygen.AddFraction(config.pointRefillFraction);
            rechargeTimer = config.pointResetTime;
            GameEvents.RaiseToast("+ Oxy", ToastKind.Success);
            UpdateVisual();
            // Hình ảnh do OxygenPointVisual lo.
            Play(config.useSound, 1f); // SFX-OXY-01
        }

        private void Play(AudioClip clip, float volume)
        {
            if (clip != null && volume > 0f) sound.PlayOneShot(clip, volume * Settings.Volume(AudioChannel.Sfx));
        }

        // Trai mở lại: ở gần thì nghe rõ, xa dần thì nhỏ, ngoài màn hình xa thì im.
        private float HearingVolume()
        {
            Camera view = Camera.main;
            if (view == null) return 0f;
            float distance = Vector2.Distance(view.transform.position, transform.position);
            return 1f - Mathf.InverseLerp(4f, 14f, distance);
        }

        private void UpdateVisual()
        {
            if (visual != null) visual.color = IsReady ? readyColor : rechargingColor;
            if (readyEffect != null) readyEffect.enabled = IsReady;
        }
    }
}
