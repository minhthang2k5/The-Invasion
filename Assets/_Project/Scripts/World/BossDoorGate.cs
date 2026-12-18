using System.Collections;
using Invasion.Core;
using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // LVL-B4-05: cửa đại sảnh boss. Nhấn E: vòng huy hiệu đinh ba xoay trọn một vòng (phát sáng dần), loé sáng,
    // hai cánh cửa mở ra (thu hẹp về bản lề), ánh teal rọi ra từ trong đại sảnh, nhân vật tự bơi vào rồi sang đại sảnh
    // (ZoneTransition ở passage). Đi xa khỏi cửa thì cửa tự đóng lại như ban đầu.
    public class BossDoorGate : InteractableBase
    {
        [Header("Hình")]
        [Tooltip("Vòng huy hiệu đinh ba ở giữa hai cánh (xoay quanh tâm).")]
        [SerializeField] private Transform medal;
        [SerializeField] private SpriteRenderer medalRenderer;
        [Tooltip("Vầng sáng teal sau huy hiệu.")]
        [SerializeField] private SpriteRenderer medalGlow;
        [Tooltip("Hai cánh cửa: gốc (pivot) đặt ở bản lề, mở ra bằng cách thu scale X.")]
        [SerializeField] private Transform leafLeft;
        [SerializeField] private Transform leafRight;
        [SerializeField] private SpriteRenderer[] leafRenderers;
        [Tooltip("Ánh sáng rọi ra từ hốc cửa khi mở.")]
        [SerializeField] private SpriteRenderer doorLight;

        [Header("Nhịp")]
        [SerializeField] private float spinTime = 1.6f;
        [SerializeField] private float flashTime = 0.18f;
        [SerializeField] private float openTime = 1.9f;
        [Tooltip("Cánh cửa mở hết cỡ thì còn lại chừng này bề rộng (0 = biến mất).")]
        [Range(0f, 0.4f)] [SerializeField] private float openScale = 0.07f;
        [Tooltip("Số vòng xoay của huy hiệu trước khi mở.")]
        [SerializeField] private float turns = 1f;

        [Header("Đi vào")]
        [Tooltip("Lối sang đại sảnh, chỉ bật khi cửa đã mở.")]
        [SerializeField] private Collider2D passage;
        [Range(0.3f, 1f)] [SerializeField] private float swimStart = 0.6f;
        [Range(0.2f, 1f)] [SerializeField] private float swimSpeed = 0.6f;
        [Tooltip("Người chơi đi xa hơn mức này (unit) thì cửa tự đóng lại.")]
        [SerializeField] private float closeDistance = 12f;

        [Header("Âm thanh (tuỳ chọn)")]
        [SerializeField] private AudioClip spinSound;
        [SerializeField] private AudioClip openSound;

        private static readonly Color TealGlow = new Color(0.55f, 0.97f, 0.9f);

        private bool open, busy;
        private AudioSource sound;
        private PlayerMovement player;
        private PlayerInputReader input;

        [Header("Gợi ý")]
        [SerializeField] private string prompt = "[E] Mở cửa đại sảnh";

        public override string Prompt => prompt;
        public override bool IsAvailable => !open && !busy;

        private void Start()
        {
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0f;
            if (passage != null) passage.enabled = false;
            player = FindAnyObjectByType<PlayerMovement>();
            if (player != null) input = player.GetComponent<PlayerInputReader>();
            Pose(0f, 0f, 1f);
        }

        public override void Interact(PlayerInteractor who)
        {
            if (open || busy) return;
            busy = true;
            StartCoroutine(OpenAndEnter());
        }

        private void Update()
        {
            if (!open || busy || player == null) return;
            if (Vector2.Distance(player.transform.position, transform.position) > closeDistance) StartCoroutine(Close());
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (input != null) input.ForcedMove = null;
        }

        private IEnumerator OpenAndEnter()
        {
            Play(spinSound, 0.8f);

            // 1) Huy hiệu xoay trọn vòng, nhanh dần rồi chậm lại, vầng sáng teal sáng dần và huy hiệu phồng nhẹ.
            for (float t = 0f; t < spinTime; t += Time.deltaTime)
            {
                float u = t / spinTime;
                float eased = u * u * (3f - 2f * u);
                SetMedal(-360f * turns * eased, 1f + 0.1f * Mathf.Sin(u * Mathf.PI), 1f, 0.15f + 0.6f * eased);
                yield return null;
            }
            SetMedal(-360f * turns, 1f, 1f, 0.85f);

            // 2) Loé sáng: huy hiệu bừng lên một nhịp.
            for (float t = 0f; t < flashTime; t += Time.deltaTime)
            {
                float u = t / flashTime;
                SetMedal(-360f * turns, 1f + 0.25f * u, 1f, Mathf.Lerp(0.85f, 1f, u));
                yield return null;
            }

            // 3) Hai cánh cửa mở ra; huy hiệu mờ đi theo; ánh sáng rọi ra từ hốc cửa.
            Play(openSound, 0.9f);
            bool swimming = false;
            for (float t = 0f; t < openTime; t += Time.deltaTime)
            {
                float u = t / openTime;
                float eased = u * u * (3f - 2f * u);
                Pose(eased, eased, 1f - Mathf.Clamp01(u * 2.2f));
                if (!swimming && u >= swimStart) swimming = true;
                if (swimming) Swim();
                yield return null;
            }
            Pose(1f, 1f, 0f);
            open = true;
            if (passage != null) passage.enabled = true;

            // Bơi tiếp vào trong cho tới khi ZoneTransition đưa sang đại sảnh.
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                if (!Swim()) break;
                yield return null;
            }
            if (input != null) input.ForcedMove = null;
            busy = false;
        }

        private IEnumerator Close()
        {
            busy = true;
            open = false;
            if (passage != null) passage.enabled = false;
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                float u = 1f - t / 0.8f;
                Pose(u, u, 1f - u);
                yield return null;
            }
            Pose(0f, 0f, 1f);
            busy = false;
        }

        /// <summary>Đặt trạng thái: mở (0 đóng .. 1 mở hết), ánh sáng (0..1), độ hiện của huy hiệu (1 đủ, 0 mờ hẳn).</summary>
        private void Pose(float opened, float light, float medalAlpha)
        {
            float scale = Mathf.Lerp(1f, openScale, opened);
            if (leafLeft != null) leafLeft.localScale = new Vector3(scale, 1f, 1f);
            if (leafRight != null) leafRight.localScale = new Vector3(scale, 1f, 1f);
            Color shade = Color.Lerp(Color.white, new Color(0.55f, 0.58f, 0.62f), opened);   // cánh mở ra thì tối đi, như nghiêng khỏi ánh sáng
            if (leafRenderers != null) foreach (var r in leafRenderers) if (r != null) r.color = shade;
            if (doorLight != null) doorLight.color = new Color(TealGlow.r, TealGlow.g, TealGlow.b, 0.9f * light);
            SetMedal(0f, 1f + 0.15f * opened, medalAlpha, 0.4f * medalAlpha * opened);
        }

        private void SetMedal(float angle, float scale, float alpha, float glow)
        {
            if (medal != null)
            {
                medal.localRotation = Quaternion.Euler(0f, 0f, angle);
                medal.localScale = Vector3.one * scale;
            }
            if (medalRenderer != null) medalRenderer.color = new Color(1f, 1f, 1f, alpha);
            if (medalGlow != null)
            {
                medalGlow.color = new Color(TealGlow.r, TealGlow.g, TealGlow.b, Mathf.Clamp01(glow) * alpha);
                medalGlow.transform.localScale = Vector3.one * (1.6f * scale);
            }
        }

        private void Play(AudioClip clip, float volume)
        {
            if (clip != null) sound.PlayOneShot(clip, volume * Settings.Volume(AudioChannel.Sfx));
        }

        // Hướng bơi vào tâm cửa. Trả false khi không còn cần điều khiển (tới nơi hoặc bị đưa đi chỗ khác).
        private bool Swim()
        {
            if (player == null || input == null) return false;
            Vector2 target = new Vector2(transform.position.x, transform.position.y - 0.3f);
            Vector2 offset = target - (Vector2)player.transform.position;
            if (offset.magnitude > closeDistance) { input.ForcedMove = null; return false; }
            input.ForcedMove = offset.magnitude < 0.2f ? Vector2.zero : offset.normalized * swimSpeed;
            return true;
        }
    }
}
