using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // LVL-B4-01: hàm kẹp đá có đinh nhọn từ trần và sàn, phủ kín chiều cao hành lang khi khép lại.
    // Chỉ lách qua được lúc hàm mở. Hàm dưới lệch nửa bước đinh để các đinh cài vào nhau.
    public class JawTrap : MonoBehaviour
    {
        private enum Phase { Open, Warn, Slam, Held, Reopen, Rest }

        [SerializeField] private JawTrapConfig config;
        [SerializeField] private SpriteRenderer upper, lower, upperRod, lowerRod, lampTop, lampBottom;
        [SerializeField] private float ceilingY, floorY;
        [Tooltip("Lệch nhịp so với bẫy khác (giây).")]
        [SerializeField] private float delay;
        [Tooltip("Lệch ngang hàm dưới (nửa bước đinh).")]
        [SerializeField] private float lowerShift = 0.21f;

        private PlayerHealth player;
        private PlayerMovement playerMovement;
        private float time;
        private AudioSource sound;
        private Phase lastPhase = Phase.Rest;

        private void Start()
        {
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0f;
            player = FindAnyObjectByType<PlayerHealth>();
            if (player != null) playerMovement = player.GetComponent<PlayerMovement>();
            time = -delay;
        }

        private void PlayNear(AudioClip clip, float volume)
        {
            Camera view = Camera.main;
            if (clip == null || view == null) return;
            float distance = Vector2.Distance(view.transform.position, transform.position);
            float near = 1f - Mathf.InverseLerp(6f, 16f, distance);
            if (near > 0f) sound.PlayOneShot(clip, volume * near * Settings.Volume(AudioChannel.Sfx));
        }

        private static float Ease(float u) => u * u * (3f - 2f * u);

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;
            time += Time.deltaTime;
            float t = time < 0f ? 0f : time % config.Cycle;

            Phase phase;
            float close, warn = 0f, u;
            if (t < config.openTime) { phase = Phase.Open; close = 0f; }
            else if ((t -= config.openTime) < config.warnTime) { phase = Phase.Warn; close = 0f; warn = t / config.warnTime; }
            else if ((t -= config.warnTime) < config.slamTime) { phase = Phase.Slam; u = t / config.slamTime; close = Ease(u); }
            else if ((t -= config.slamTime) < config.heldTime) { phase = Phase.Held; close = 1f; }
            else if ((t -= config.heldTime) < config.reopenTime) { phase = Phase.Reopen; close = 1f - Ease(t / config.reopenTime); }
            else { phase = Phase.Rest; close = 0f; }

            if (phase == Phase.Slam && lastPhase != Phase.Slam) PlayNear(config.slamSound, 0.9f);
            lastPhase = phase;

            float shake = (phase == Phase.Warn || phase == Phase.Held) ? Mathf.Sin(Time.time * 200f) * 0.045f : 0f;
            float travel = (ceilingY - floorY) * 0.5f - config.openOffset + 0.07f;
            float cx = transform.position.x;
            float upBase = ceilingY - config.openOffset - close * travel + shake;
            float dnBase = floorY + config.openOffset + close * travel - shake;

            upper.transform.position = new Vector3(cx, upBase, 0f);
            lower.transform.position = new Vector3(cx + lowerShift, dnBase, 0f);
            Rod(upperRod, cx, ceilingY, upBase + config.bodyHeight, true);
            Rod(lowerRod, cx, floorY, dnBase - config.bodyHeight, false);

            bool red = phase == Phase.Slam || phase == Phase.Held || (phase == Phase.Warn && (int)(Time.time * 20f) % 2 == 0);
            Color lamp = red ? new Color(1f, 0.28f, 0.24f) : new Color(0.47f, 0.94f, 0.88f);
            lampTop.color = lamp;
            lampBottom.color = lamp;

            Hit(cx, upBase, dnBase);
        }

        private void Rod(SpriteRenderer rod, float x, float anchorY, float endY, bool fromTop)
        {
            float length = Mathf.Max(0.01f, fromTop ? anchorY - endY : endY - anchorY);
            rod.transform.position = new Vector3(x, anchorY, 0f);
            rod.size = new Vector2(rod.size.x, length);
        }

        // Thân hàm + đinh là một hộp chữ nhật quanh mỗi hàm: chạm là mất máu rồi bị hất ra hai bên.
        private void Hit(float cx, float upBase, float dnBase)
        {
            if (player == null || player.IsDead || player.IsInvulnerable) return;
            float w = config.halfWidth * 0.94f, h = config.bodyHeight + config.spikeLength;
            Vector2 upperCenter = new Vector2(cx, upBase + (config.bodyHeight - config.spikeLength) * 0.5f);
            Vector2 lowerCenter = new Vector2(cx + lowerShift, dnBase - (config.bodyHeight - config.spikeLength) * 0.5f);
            if (!Touches(upperCenter, new Vector2(w * 2f, h)) && !Touches(lowerCenter, new Vector2(w * 2f, h))) return;

            player.TakeDamage(config.damage);
            float side = player.transform.position.x >= cx ? 1f : -1f;
            if (playerMovement != null) playerMovement.Knockback(new Vector2(side * config.knockback, 0f));
        }

        private bool Touches(Vector2 center, Vector2 size)
        {
            foreach (var other in Physics2D.OverlapBoxAll(center, size, 0f))
                if (other.transform.IsChildOf(player.transform)) return true;
            return false;
        }
    }
}
