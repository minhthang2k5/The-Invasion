using Invasion.Data;
using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // LVL-B1-01: bọt biển phun hơi nóng nằm ngang chắn lối. Nghỉ -> hít phồng (báo trước) -> phun.
    // Đang phun thì luồng hơi chặn hẳn lối: chạm vào là bị bật lại phía vừa bơi tới, kể cả đang dash.
    // Bất tử (đang dash, vừa trúng đòn) chỉ đỡ mất máu chứ không đi xuyên được.
    public class SteamVent : MonoBehaviour
    {
        private enum Phase { Rest, Warn, Fire }

        private struct Puff
        {
            public SpriteRenderer renderer;
            public float start, lane, size, spin;
        }

        private const float ReachTime = 0.25f;   // giây để luồng hơi vươn hết chiều dài
        private const float FadeTime = 0.45f;    // giây hơi tan sau khi ngừng phun

        [SerializeField] private SteamVentConfig config;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] warnFrames;
        [SerializeField] private Sprite[] fireFrames;
        [SerializeField] private Sprite[] puffSprites;
        [SerializeField] private Sprite bubble;
        [SerializeField] private Material material;
        [Tooltip("Miệng phun so với object này (unit).")]
        [SerializeField] private Vector2 mouth = new Vector2(1.45f, 0f);
        [Tooltip("Luồng hơi dài bao nhiêu unit tính từ miệng.")]
        [SerializeField] private float jetLength = 3.6f;

        private Puff[] puffs;
        private SpriteRenderer[] bubbles;
        private Phase phase;
        private float timer, sinceFire = 99f, age;
        private PlayerHealth player;
        private Rigidbody2D playerBody;
        private PlayerMovement playerMovement;
        private float playerSide = 1f;

        /// <summary>Đang phun (kể cả lúc mới vươn ra).</summary>
        public bool IsFiring => phase == Phase.Fire;

        private void Start()
        {
            player = FindAnyObjectByType<PlayerHealth>();
            if (player != null)
            {
                playerBody = player.GetComponent<Rigidbody2D>();
                playerMovement = player.GetComponent<PlayerMovement>();
            }

            var random = new System.Random(31);
            float Next() => (float)random.NextDouble();
            puffs = new Puff[110];
            for (int i = 0; i < puffs.Length; i++)
                puffs[i] = new Puff
                {
                    renderer = NewSprite("Steam", puffSprites[i % puffSprites.Length], 9),
                    start = Next(),
                    lane = (Next() + Next() - 1f) * 0.9f,
                    size = Mathf.Lerp(0.75f, 1.3f, Next()),
                    spin = Mathf.Lerp(-90f, 90f, Next()),
                };
            bubbles = new SpriteRenderer[34];
            for (int i = 0; i < bubbles.Length; i++) bubbles[i] = NewSprite("Bubble", bubble, 11);
        }

        private SpriteRenderer NewSprite(string name, Sprite sprite, int order)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            sr.sprite = sprite;
            sr.sharedMaterial = material;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            timer += dt;
            float length = phase == Phase.Rest ? config.restTime : phase == Phase.Warn ? config.warnTime : config.fireTime;
            if (timer >= length)
            {
                timer -= length;
                if (phase == Phase.Fire) sinceFire = 0f;
                phase = phase == Phase.Rest ? Phase.Warn : phase == Phase.Warn ? Phase.Fire : Phase.Rest;
            }
            if (phase != Phase.Fire) sinceFire += dt;

            Animate();
            float strength = phase == Phase.Fire ? 1f : Mathf.Clamp01(1f - sinceFire / FadeTime);
            float reach = phase == Phase.Fire ? Mathf.Clamp01(timer / ReachTime) : 1f;
            DrawSteam(strength, reach);
            DrawBubbles(strength);
        }

        // Chặn lối tính theo nhịp vật lý để dash nhanh cũng không lọt. Còn chặn thêm một chút lúc hơi vừa tắt.
        private void FixedUpdate() => Block(phase == Phase.Fire || sinceFire < FadeTime * 0.5f);

        private void Animate()
        {
            if (phase == Phase.Warn)
                body.sprite = warnFrames[Mathf.Min(warnFrames.Length - 1, (int)(timer / config.warnTime * warnFrames.Length))];
            else
            {
                Sprite[] frames = phase == Phase.Fire ? fireFrames : idleFrames;
                body.sprite = frames[(int)(age * 16f) % frames.Length];
            }
        }

        private void DrawSteam(float strength, float reach)
        {
            Vector2 origin = (Vector2)transform.position + mouth;
            foreach (Puff p in puffs)
            {
                float u = Mathf.Repeat(p.start + age * 1.35f, 1f);
                bool visible = strength > 0f && u <= reach;
                p.renderer.enabled = visible;
                if (!visible) continue;
                float x = u * jetLength + Mathf.Sin(age * 11f + p.spin) * 0.09f * u;
                float y = p.lane * (0.14f + 0.72f * u) + Mathf.Sin(age * 9f + p.spin * 2f) * 0.14f * u + 0.28f * u * u;
                float size = (0.46f + 1.1f * Mathf.Pow(u, 0.8f)) * p.size;
                Transform t = p.renderer.transform;
                t.position = origin + new Vector2(x, y);
                t.rotation = Quaternion.Euler(0f, 0f, p.spin * age);
                t.localScale = Vector3.one * (size / p.renderer.sprite.bounds.size.x);
                p.renderer.color = new Color(1f, 1f, 1f, strength * (0.85f - 0.38f * u) * Mathf.Clamp01(u * 12f + 0.3f));
            }
        }

        // Lúc báo trước xì bọt dày dần; đang phun thì bọt bay theo luồng hơi.
        private void DrawBubbles(float strength)
        {
            Vector2 origin = (Vector2)transform.position + mouth;
            float warn = phase == Phase.Warn ? timer / config.warnTime : 0f;
            for (int i = 0; i < bubbles.Length; i++)
            {
                float seed = i * 0.618f % 1f;
                bool on = strength > 0f || (i < 6 + warn * (bubbles.Length - 6));
                float u = Mathf.Repeat(seed + age * (0.9f + seed), 1f);
                bubbles[i].enabled = on;
                if (!on) continue;
                float reach = strength > 0f ? jetLength : 0.9f + 1.4f * warn;
                float y = (seed - 0.5f) * 0.35f + 0.5f * u * u * (strength > 0f ? 1f : 0.6f);
                bubbles[i].transform.position = origin + new Vector2(u * reach, y);
                bubbles[i].transform.localScale = Vector3.one * (Mathf.Lerp(0.05f, 0.13f, seed) / bubble.bounds.size.x);
                bubbles[i].color = new Color(1f, 1f, 1f, (1f - u) * (0.5f + 0.5f * Mathf.Max(warn, strength)));
            }
        }

        private void Block(bool blocking)
        {
            if (playerBody == null || player.IsDead) return;
            Vector2 origin = (Vector2)transform.position + mouth;
            Vector2 offset = playerBody.position - origin;
            // Luồng hơi loe dần và hơi bốc lên; tính cả thân người chơi (nửa cao khoảng 0,45).
            float along = Mathf.Clamp01(offset.x / jetLength);
            float rise = 0.28f * along * along;
            float half = 0.35f + 0.45f * along + 0.45f;
            bool inside = offset.x > -1.5f && offset.x < jetLength + 0.4f && Mathf.Abs(offset.y - rise) < half;

            // Nhớ người chơi đang ở phía trên hay dưới luồng; đang bị chặn thì giữ nguyên để không lọt sang bên kia.
            if (!blocking || !inside)
            {
                playerSide = offset.y >= rise ? 1f : -1f;
                return;
            }

            playerBody.position = new Vector2(playerBody.position.x, origin.y + rise + playerSide * half);
            playerMovement.Knockback(new Vector2(playerBody.linearVelocity.x * 0.3f, playerSide * config.pushSpeed));
            player.TakeDamage(config.damage); // tự bỏ qua khi đang bất tử
        }
    }
}
