using System.Collections;
using Invasion.Core;
using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // LVL-B1-03: cổng lâu đài người cá. Nhấn E: song sắt đen kéo lên (khuất trong vòm), cổng mở, nhân vật tự bơi vào
    // trong cổng rồi sang Khu 4 (ZoneTransition ở passage). Quay ra từ Khu 4 thì cổng lại đóng, còn nguyên song sắt.
    public class CastleGate : InteractableBase
    {
        [Tooltip("Song sắt (sprite bị cắt trong vòm bằng SpriteMask).")]
        [SerializeField] private Transform bars;
        [Tooltip("Quãng kéo lên (unit): bằng chiều cao song sắt để khuất hẳn.")]
        [SerializeField] private float lift = 4f;
        [SerializeField] private float openTime = 2.4f;
        [Tooltip("Trigger chuyển sang Khu 4, chỉ bật khi cổng đã mở.")]
        [SerializeField] private Collider2D passage;
        [SerializeField] private AudioClip openSound;
        [Tooltip("Cổng mở được bao nhiêu phần thì nhân vật bắt đầu bơi vào.")]
        [Range(0.3f, 1f)] [SerializeField] private float swimStart = 0.7f;
        [Tooltip("Tốc độ bơi vào (0..1 so với tốc độ thường).")]
        [Range(0.2f, 1f)] [SerializeField] private float swimSpeed = 0.6f;
        [Tooltip("Người chơi đi xa hơn mức này (unit) thì cổng tự đóng lại.")]
        [SerializeField] private float closeDistance = 10f;

        private Vector3 closedPosition;
        private bool open, busy;
        private AudioSource sound;
        private PlayerMovement player;
        private PlayerInputReader input;

        public override string Prompt => "[E] Mở cổng lâu đài";
        public override bool IsAvailable => !open && !busy;

        private void Start()
        {
            closedPosition = bars.position;
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0f;
            passage.enabled = false;
            player = FindAnyObjectByType<PlayerMovement>();
            if (player != null) input = player.GetComponent<PlayerInputReader>();
        }

        public override void Interact(PlayerInteractor who)
        {
            if (open || busy) return;
            busy = true;
            StartCoroutine(OpenAndEnter());
        }

        private void Update()
        {
            // Đi xa khỏi cổng (hoặc sang Khu 4 rồi quay ra) thì cổng đóng lại như ban đầu.
            if (!open || busy || player == null) return;
            if (Vector2.Distance(player.transform.position, transform.position) > closeDistance) StartCoroutine(Close());
        }

        private void OnDisable()
        {
            if (input != null) input.ForcedMove = null;
        }

        private IEnumerator OpenAndEnter()
        {
            if (openSound != null) sound.PlayOneShot(openSound, 0.9f * Settings.Volume(AudioChannel.Sfx));
            GameEvents.RaiseToast("Cổng lâu đài đang mở...");
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                bars.position = closedPosition + new Vector3(Mathf.Sin(t * 90f) * 0.03f, 0f, 0f);
                yield return null;
            }

            bool swimming = false;
            for (float t = 0f; t < openTime; t += Time.deltaTime)
            {
                float u = t / openTime;
                float eased = u * u * (3f - 2f * u);
                float notch = Mathf.Sin(u * 22f * Mathf.PI) * 0.025f * (1f - u);
                bars.position = closedPosition + new Vector3(Mathf.Sin(t * 70f) * 0.012f * (1f - u), eased * lift + notch, 0f);
                if (!swimming && u >= swimStart) swimming = true;
                if (swimming) Swim();
                yield return null;
            }
            bars.position = closedPosition + Vector3.up * lift;
            open = true;
            passage.enabled = true;

            // Bơi tiếp vào trong cổng cho tới khi ZoneTransition đưa sang Khu 4 (người chơi bị dịch đi xa thì dừng).
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                if (!Swim()) break;
                yield return null;
            }
            if (input != null) input.ForcedMove = null;
            busy = false;
        }

        // Hướng bơi vào tâm cổng. Trả false khi không còn cần điều khiển (đã tới nơi hoặc bị đưa đi khỏi chỗ này).
        private bool Swim()
        {
            if (player == null || input == null) return false;
            Vector2 target = new Vector2(transform.position.x, transform.position.y - 0.3f);
            Vector2 offset = target - (Vector2)player.transform.position;
            if (offset.magnitude > closeDistance) { input.ForcedMove = null; return false; }
            input.ForcedMove = offset.magnitude < 0.2f ? Vector2.zero : offset.normalized * swimSpeed;
            return true;
        }

        private IEnumerator Close()
        {
            busy = true;
            open = false;
            passage.enabled = false;
            Vector3 from = bars.position;
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                bars.position = Vector3.Lerp(from, closedPosition, t / 0.8f);
                yield return null;
            }
            bars.position = closedPosition;
            busy = false;
        }
    }
}
