using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // LVL-B4-02: lỗ thông hơi dưới sàn phun cột hơi nóng thẳng lên trần, phủ kín chiều cao hành lang.
    // Nghỉ -> báo trước (khe sáng cam, xì bọt) -> phun. Đang phun thì cột hơi chặn hẳn lối: chạm vào là bị bật lại
    // phía vừa bơi tới, kể cả đang dash (bất tử chỉ đỡ mất máu).
    public class FloorSteamVent : MonoBehaviour
    {
        private enum Phase { Rest, Warn, Fire }

        private struct Puff { public SpriteRenderer renderer; public float start, lane, size, spin; }

        private const float ReachTime = 0.22f, FadeTime = 0.4f;

        [SerializeField] private SteamVentConfig config;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite grateOff, grateOn;
        [SerializeField] private Sprite[] puffSprites;
        [SerializeField] private Sprite bubble;
        [SerializeField] private SpriteRenderer glow;
        [SerializeField] private Material material;
        [Tooltip("Cột hơi cao bao nhiêu unit tính từ miệng.")]
        [SerializeField] private float jetHeight = 7.6f;
        [Tooltip("Lệch nhịp (giây).")]
        [SerializeField] private float delay;

        private Puff[] puffs;
        private SpriteRenderer[] bubbles;
        private Phase phase;
        private float timer, sinceFire = 99f, age;
        private PlayerHealth player;
        private Rigidbody2D playerBody;
        private PlayerMovement playerMovement;
        private float playerSide = 1f;
        private AudioSource sound;

        public bool IsFiring => phase == Phase.Fire;

        private void Start()
        {
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0f;
            player = FindAnyObjectByType<PlayerHealth>();
            if (player != null)
            {
                playerBody = player.GetComponent<Rigidbody2D>();
                playerMovement = player.GetComponent<PlayerMovement>();
            }
            timer = -delay;
            var random = new System.Random(77);
            float Next() => (float)random.NextDouble();
            puffs = new Puff[90];
            for (int i = 0; i < puffs.Length; i++)
                puffs[i] = new Puff
                {
                    renderer = NewSprite("Steam", puffSprites[i % puffSprites.Length], 9),
                    start = Next(),
                    lane = (Next() + Next() - 1f) * 0.9f,
                    size = Mathf.Lerp(0.8f, 1.3f, Next()),
                    spin = Mathf.Lerp(-90f, 90f, Next()),
                };
            bubbles = new SpriteRenderer[26];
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
            if (timer < 0f) return;
            float length = phase == Phase.Rest ? config.restTime : phase == Phase.Warn ? config.warnTime : config.fireTime;
            if (timer >= length)
            {
                timer -= length;
                if (phase == Phase.Fire) sinceFire = 0f;
                phase = phase == Phase.Rest ? Phase.Warn : phase == Phase.Warn ? Phase.Fire : Phase.Rest;
                if (phase == Phase.Fire) PlayNear(config.fireSound, 0.8f);
            }
            if (phase != Phase.Fire) sinceFire += dt;

            bool lit = phase == Phase.Fire || (phase == Phase.Warn && (int)(age * 10f) % 2 == 0);
            body.sprite = lit ? grateOn : grateOff;
            if (glow != null) glow.color = new Color(1f, 0.6f, 0.25f, lit ? 0.85f : 0f);

            float strength = phase == Phase.Fire ? 1f : Mathf.Clamp01(1f - sinceFire / FadeTime);
            float reach = phase == Phase.Fire ? Mathf.Clamp01(timer / ReachTime) : 1f;
            DrawSteam(strength, reach);
            DrawBubbles(strength);
        }

        private void PlayNear(AudioClip clip, float volume)
        {
            Camera view = Camera.main;
            if (clip == null || view == null) return;
            float distance = Vector2.Distance(view.transform.position, transform.position);
            float near = 1f - Mathf.InverseLerp(6f, 16f, distance);
            if (near > 0f) sound.PlayOneShot(clip, volume * near * Settings.Volume(AudioChannel.Sfx));
        }

        private void FixedUpdate() => Block(phase == Phase.Fire || sinceFire < FadeTime * 0.5f);

        private void DrawSteam(float strength, float reach)
        {
            Vector2 origin = (Vector2)transform.position + Vector2.up * 0.15f;
            foreach (Puff p in puffs)
            {
                float u = Mathf.Repeat(p.start + age * 1.4f, 1f);
                bool visible = strength > 0f && u <= reach;
                p.renderer.enabled = visible;
                if (!visible) continue;
                float spread = 0.25f + 0.85f * u;
                float x = p.lane * spread + Mathf.Sin(age * 9f + p.spin) * 0.1f * u;
                float y = u * jetHeight;
                float size = (0.55f + 1.15f * Mathf.Pow(u, 0.8f)) * p.size;
                Transform t = p.renderer.transform;
                t.position = origin + new Vector2(x, y);
                t.rotation = Quaternion.Euler(0f, 0f, p.spin * age);
                t.localScale = Vector3.one * (size / p.renderer.sprite.bounds.size.x);
                p.renderer.color = new Color(1f, 1f, 1f, strength * (0.85f - 0.4f * u) * Mathf.Clamp01(u * 12f + 0.3f));
            }
        }

        private void DrawBubbles(float strength)
        {
            Vector2 origin = (Vector2)transform.position + Vector2.up * 0.15f;
            float warn = phase == Phase.Warn ? timer / config.warnTime : 0f;
            for (int i = 0; i < bubbles.Length; i++)
            {
                float seed = i * 0.618f % 1f;
                bool on = strength > 0f || i < 4 + warn * (bubbles.Length - 4);
                float u = Mathf.Repeat(seed + age * (0.9f + seed), 1f);
                bubbles[i].enabled = on;
                if (!on) continue;
                float height = strength > 0f ? jetHeight : 1f + 2f * warn;
                bubbles[i].transform.position = origin + new Vector2((seed - 0.5f) * 0.7f, u * height);
                bubbles[i].transform.localScale = Vector3.one * (Mathf.Lerp(0.05f, 0.13f, seed) / bubble.bounds.size.x);
                bubbles[i].color = new Color(1f, 1f, 1f, (1f - u) * (0.5f + 0.5f * Mathf.Max(warn, strength)));
            }
        }

        // Cột hơi loe dần từ miệng lên trần. Chặn tính theo nhịp vật lý để dash nhanh cũng không lọt.
        private void Block(bool blocking)
        {
            if (playerBody == null || player.IsDead) return;
            Vector2 origin = (Vector2)transform.position;
            Vector2 offset = playerBody.position - origin;
            float along = Mathf.Clamp01(offset.y / jetHeight);
            float half = 0.55f + 0.85f * along + 0.5f; // nửa bề rộng luồng + nửa thân người chơi
            bool inside = offset.y > -0.6f && offset.y < jetHeight + 0.4f && Mathf.Abs(offset.x) < half;

            if (!blocking || !inside)
            {
                playerSide = offset.x >= 0f ? 1f : -1f;
                return;
            }
            playerBody.position = new Vector2(origin.x + playerSide * half, playerBody.position.y);
            playerMovement.Knockback(new Vector2(playerSide * config.pushSpeed, playerBody.linearVelocity.y * 0.3f));
            player.TakeDamage(config.damage);
        }
    }
}
