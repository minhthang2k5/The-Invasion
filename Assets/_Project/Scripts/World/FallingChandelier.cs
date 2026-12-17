using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // LVL-B4-03: đèn chùm pha lê trên trần. Treo -> xích rung, vòng đỏ hiện dưới sàn -> rơi thẳng từ trần xuống sàn
    // -> vỡ tung -> đèn mới hạ xuống. Rơi hết chiều cao hành lang nên không bơi lên trên để né được, chỉ có cách ra khỏi vòng đỏ.
    public class FallingChandelier : MonoBehaviour
    {
        private const float FirstDelay = 1f;

        [SerializeField] private FallingQuartzConfig config;
        [SerializeField] private SpriteRenderer lamp, chain, ring;
        [SerializeField] private Sprite[] shards;
        [SerializeField] private Material material;
        [SerializeField] private float ceilingY, floorY;
        [Tooltip("Tâm đèn lúc treo cách trần chừng này.")]
        [SerializeField] private float hangDrop = 1.9f;
        [Tooltip("Nửa bề rộng vòng đỏ dưới sàn (unit).")]
        [SerializeField] private float ringHalfWidth = 2.45f;
        [SerializeField] private float delay;

        private struct Shard { public SpriteRenderer renderer; public Vector2 velocity; public float spin, age; }

        private readonly Shard[] pieces = new Shard[34];
        private float time, fallen, speed, broken = -1f;
        private bool falling, hurt;
        private PlayerHealth player;
        private AudioSource sound;
        private float HangY => ceilingY - hangDrop;
        private float LampHalf => lamp.sprite.bounds.extents.y;

        private void Start()
        {
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0f;
            player = FindAnyObjectByType<PlayerHealth>();
            time = -delay - FirstDelay;
            for (int i = 0; i < pieces.Length; i++)
            {
                var sr = new GameObject("Shard").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(transform, false);
                sr.sprite = shards[i % shards.Length];
                sr.sharedMaterial = material;
                sr.sortingOrder = 23;
                sr.enabled = false;
                pieces[i].renderer = sr;
                pieces[i].age = 99f;
            }
            Place(0f, 1f);
            ring.color = new Color(1f, 1f, 1f, 0f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            time += dt;
            UpdateShards(dt);

            if (falling) { Fall(dt); return; }

            if (broken >= 0f) // đèn mới hạ xuống từ trần
            {
                broken += dt;
                float grow = Mathf.Clamp01((broken - 0.4f) / config.regrowTime);
                float eased = 1f - (1f - grow) * (1f - grow) * (1f - grow);
                lamp.enabled = grow > 0.01f;
                lamp.transform.position = new Vector3(transform.position.x, Mathf.Lerp(ceilingY + LampHalf, HangY, eased), 0f);
                lamp.color = new Color(1f, 1f, 1f, eased);
                UpdateChain();
                if (grow >= 1f) broken = -1f;
                return;
            }

            if (time < 0f) return;
            float phase = time % config.cycle;
            if (phase < config.warnTime)
            {
                float u = phase / config.warnTime;
                Place(Mathf.Sin(time * 70f) * (0.03f + 0.07f * u), 1f);
                ring.color = new Color(1f, 1f, 1f, Mathf.Clamp01(u * 1.4f) * (0.7f + 0.3f * Mathf.Sin(time * 26f)));
                if (Random.value < dt * 16f) SpawnDust();
            }
            else if (phase - dt < config.warnTime)
            {
                falling = true;
                hurt = false;
                speed = fallen = 0f;
                Play(config.fallSound, 0.9f);
            }
            else { Place(0f, 1f); ring.color = new Color(1f, 1f, 1f, 0f); }
        }

        private void Place(float jitter, float scale)
        {
            lamp.enabled = true;
            lamp.color = Color.white;
            lamp.transform.position = new Vector3(transform.position.x + jitter, HangY - fallen, 0f);
            lamp.transform.localScale = new Vector3(scale, scale, 1f);
            UpdateChain();
        }

        // Xích kéo từ trần xuống đỉnh đèn; đèn rơi thì xích đứt, chỉ còn đoạn ngắn đung đưa.
        private void UpdateChain()
        {
            float topOfLamp = lamp.transform.position.y + LampHalf * 0.55f;
            float length = falling || broken >= 0f && broken < 0.4f ? 0.9f : Mathf.Max(0.05f, ceilingY - topOfLamp);
            chain.transform.position = new Vector3(transform.position.x, ceilingY, 0f);
            chain.size = new Vector2(chain.size.x, length);
        }

        private void Fall(float dt)
        {
            speed += config.gravity * dt;
            fallen += speed * dt;
            Place(0f, 1f);
            ring.color = new Color(1f, 1f, 1f, 1f);
            float bottom = lamp.transform.position.y - LampHalf;
            if (player != null && !hurt && !player.IsDead)
            {
                Bounds b = lamp.bounds;
                foreach (var other in Physics2D.OverlapBoxAll(b.center, new Vector2(b.size.x * 0.8f, b.size.y * 0.85f), 0f))
                {
                    if (!other.transform.IsChildOf(player.transform)) continue;
                    hurt = true;
                    player.TakeDamage(config.damage);
                    break;
                }
            }
            if (bottom > floorY) return;

            // Chạm sàn: ai còn trong vòng đỏ thì dính sóng xung kích.
            if (player != null && !hurt && !player.IsDead)
            {
                Vector2 p = player.transform.position;
                if (Mathf.Abs(p.x - transform.position.x) < ringHalfWidth && p.y < floorY + 2.2f) { hurt = true; player.TakeDamage(config.damage); }
            }
            var at = new Vector2(transform.position.x, floorY + 0.3f);
            for (int i = 0; i < pieces.Length; i++)
            {
                float angle = Random.Range(0.08f, 0.92f) * Mathf.PI;
                Vector2 velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(2f, 6.5f);
                Spawn(at + new Vector2(Random.Range(-1.2f, 1.2f), 0f), velocity, Random.Range(0.8f, 1.2f));
            }
            Play(config.smashSound, 0.9f);
            falling = false;
            broken = 0f;
            fallen = 0f;
            lamp.enabled = false;
            ring.color = new Color(1f, 1f, 1f, 0f);
        }

        private void SpawnDust() => Spawn(new Vector2(transform.position.x + Random.Range(-1.2f, 1.2f), ceilingY - 0.1f), new Vector2(0f, -1.5f), 0.4f);

        private void Play(AudioClip clip, float volume)
        {
            Camera view = Camera.main;
            if (clip == null || view == null) return;
            float distance = Vector2.Distance(view.transform.position, transform.position);
            float near = 1f - Mathf.InverseLerp(6f, 16f, distance);
            if (near > 0f) sound.PlayOneShot(clip, volume * near * Settings.Volume(AudioChannel.Sfx));
        }

        private void Spawn(Vector2 position, Vector2 velocity, float life)
        {
            for (int i = 0; i < pieces.Length; i++)
            {
                if (pieces[i].age < 1f) continue;
                pieces[i].age = 1f - life;
                pieces[i].velocity = velocity;
                pieces[i].spin = Random.Range(-500f, 500f);
                pieces[i].renderer.enabled = true;
                pieces[i].renderer.transform.position = position;
                pieces[i].renderer.transform.localScale = Vector3.one * Random.Range(0.3f, 0.7f);
                return;
            }
        }

        private void UpdateShards(float dt)
        {
            for (int i = 0; i < pieces.Length; i++)
            {
                if (pieces[i].age >= 1f) continue;
                pieces[i].age += dt * 1.2f;
                pieces[i].velocity += Vector2.down * (9f * dt);
                Transform t = pieces[i].renderer.transform;
                Vector3 next = t.position + (Vector3)(pieces[i].velocity * dt);
                if (next.y < floorY + 0.1f) { next.y = floorY + 0.1f; pieces[i].velocity = Vector2.zero; pieces[i].spin = 0f; }
                t.position = next;
                t.Rotate(0f, 0f, pieces[i].spin * dt);
                pieces[i].renderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - pieces[i].age) * 2f));
                if (pieces[i].age >= 1f) pieces[i].renderer.enabled = false;
            }
        }
    }
}
