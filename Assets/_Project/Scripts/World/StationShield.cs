using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Invasion.World
{
    // MEC-03 / ART-ENV: hình ảnh lá chắn oxy quanh trạm. Chỉ lo phần nhìn, luật oxy nằm ở SafeZone + PlayerOxygen.
    // Nhấp nháy nhẹ khi trạm hoạt động, loé sáng khi người chơi bơi vào, tắt khi trạm còn bị chiếm.
    public class StationShield : MonoBehaviour
    {
        [SerializeField] private SafeZone zone;
        [SerializeField] private SpriteRenderer shield;
        [Tooltip("Lớp lưới sáng hiện lên một nhịp khi người chơi vào vùng.")]
        [SerializeField] private SpriteRenderer flash;
        [SerializeField] private SpriteRenderer[] glows;
        [SerializeField] private Light2D[] lights;
        [SerializeField] private ParticleSystem bubbles;

        [Header("Cảm giác")]
        [SerializeField] private float pulseSpeed = 2f;
        [SerializeField] private float flashDuration = 0.7f;
        [SerializeField] private float powerUpDuration = 0.8f;

        private float power;      // 0 = tắt, 1 = bật hẳn
        private float flashTimer;
        private float[] lightIntensity;

        private void Awake()
        {
            lightIntensity = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++) lightIntensity[i] = lights[i].intensity;
            power = zone.IsActive ? 1f : 0f;
        }

        private void OnEnable()
        {
            zone.PlayerEntered += OnPlayerEntered;
            zone.ActiveChanged += OnActiveChanged;
            OnActiveChanged(zone.IsActive);
            Apply();
        }

        private void OnDisable()
        {
            zone.PlayerEntered -= OnPlayerEntered;
            zone.ActiveChanged -= OnActiveChanged;
        }

        private void OnPlayerEntered() => flashTimer = flashDuration;

        private void OnActiveChanged(bool active)
        {
            if (active) bubbles.Play();
            else bubbles.Stop();
        }

        private void Update()
        {
            power = Mathf.MoveTowards(power, zone.IsActive ? 1f : 0f, Time.deltaTime / powerUpDuration);
            flashTimer = Mathf.Max(0f, flashTimer - Time.deltaTime);
            Apply();
        }

        private void Apply()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed);
            SetAlpha(shield, power * Mathf.Lerp(0.82f, 1f, pulse));
            SetAlpha(flash, power * Mathf.Clamp01(flashTimer / flashDuration));
            foreach (var glow in glows) SetAlpha(glow, power * Mathf.Lerp(0.65f, 1f, pulse));
            for (int i = 0; i < lights.Length; i++)
                lights[i].intensity = lightIntensity[i] * power * Mathf.Lerp(0.8f, 1f, pulse);
        }

        private static void SetAlpha(SpriteRenderer renderer, float alpha)
        {
            var color = renderer.color;
            color.a = alpha;
            renderer.color = color;
        }
    }
}
