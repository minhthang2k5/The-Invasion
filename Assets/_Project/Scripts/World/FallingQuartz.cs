using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // LVL-B1-02: một mũi thạch anh trên trần. Rung và rụng vụn -> rơi -> vỡ -> mọc lại.
    public class FallingQuartz : MonoBehaviour
    {
        private const float FirstDelay = 1f; // để người chơi kịp nhìn thấy trước viên đầu

        [SerializeField] private FallingQuartzConfig config;
        [SerializeField] private SpriteRenderer crystal;
        [SerializeField] private Sprite[] shards;
        [SerializeField] private Material material;
        [Tooltip("Cao độ đáy hang (world) ngay dưới viên này.")]
        [SerializeField] private float floorY;
        [Tooltip("Lệch nhịp so với các viên khác (giây).")]
        [SerializeField] private float delay;

        private struct Shard { public SpriteRenderer renderer; public Vector2 velocity; public float spin, age; }

        private readonly Shard[] pieces = new Shard[14];
        private Vector3 home;
        private float time, fallen, speed, broken = -1f;
        private bool falling, hurt;
        private PlayerHealth player;
        private AudioSource sound;

        private void Start()
        {
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0f;
            home = crystal.transform.localPosition;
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
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            time += dt;
            UpdateShards(dt);

            if (falling) { Fall(dt); return; }

            if (broken >= 0f) // đang mọc lại
            {
                broken += dt;
                float grow = Mathf.Clamp01((broken - 0.4f) / config.regrowTime);
                Place(0f, grow);
                if (grow >= 1f) broken = -1f;
                return;
            }

            if (time < 0f) return;
            float phase = time % config.cycle;
            if (phase < config.warnTime)
            {
                Place(Mathf.Sin(time * 70f) * 0.04f, 1f);
                if (Random.value < dt * 14f) Spawn(new Vector2(Random.Range(-0.3f, 0.3f), -0.1f), new Vector2(0f, -1.2f), 0.4f);
            }
            else if (phase - dt < config.warnTime)
            {
                falling = true;
                hurt = false;
                speed = fallen = 0f;
                Play(config.fallSound, 0.5f);
            }
            else Place(0f, 1f);
        }

        // Gốc của viên pha lê ở mép trên nên thu phóng là mọc từ trần xuống.
        private void Place(float jitter, float scale)
        {
            crystal.enabled = scale > 0.03f;
            crystal.transform.localPosition = home + new Vector3(jitter, -fallen, 0f);
            crystal.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private void Fall(float dt)
        {
            speed += config.gravity * dt;
            fallen += speed * dt;
            Place(0f, 1f);
            Bounds bounds = crystal.bounds;
            if (player != null && !hurt && !player.IsDead)
            {
                foreach (var other in Physics2D.OverlapBoxAll(bounds.center, new Vector2(bounds.size.x * 0.55f, bounds.size.y * 0.8f), 0f))
                {
                    if (!other.transform.IsChildOf(player.transform)) continue;
                    hurt = true;
                    player.TakeDamage(config.damage); // đang bất tử (dash) thì không mất máu
                    break;
                }
            }
            if (bounds.min.y > floorY && !hurt) return;

            var at = new Vector2(bounds.center.x, Mathf.Max(floorY, bounds.min.y));
            for (int i = 0; i < pieces.Length; i++)
            {
                float angle = Random.Range(0.1f, 0.9f) * Mathf.PI;
                Vector2 velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(1.2f, 3.6f);
                Spawn(at - (Vector2)transform.position, velocity, Random.Range(0.7f, 1f));
            }
            Play(config.smashSound, 0.8f);
            falling = false;
            broken = 0f;
            fallen = 0f;
            crystal.enabled = false;
        }

        // Ở gần thì nghe rõ, xa dần thì nhỏ; đi khỏi hang thì không nghe đá rơi nữa.
        private void Play(AudioClip clip, float volume)
        {
            Camera view = Camera.main;
            if (clip == null || view == null) return;
            float distance = Vector2.Distance(view.transform.position, transform.position);
            float near = 1f - Mathf.InverseLerp(5f, 13f, distance);
            if (near > 0f) sound.PlayOneShot(clip, volume * near * Settings.Volume(AudioChannel.Sfx));
        }

        private void Spawn(Vector2 offset, Vector2 velocity, float life)
        {
            for (int i = 0; i < pieces.Length; i++)
            {
                if (pieces[i].age < 1f) continue;
                pieces[i].age = 1f - life;
                pieces[i].velocity = velocity;
                pieces[i].spin = Random.Range(-500f, 500f);
                pieces[i].renderer.enabled = true;
                pieces[i].renderer.transform.position = (Vector2)transform.position + offset;
                pieces[i].renderer.transform.localScale = Vector3.one * Random.Range(0.25f, 0.55f);
                return;
            }
        }

        private void UpdateShards(float dt)
        {
            for (int i = 0; i < pieces.Length; i++)
            {
                if (pieces[i].age >= 1f) continue;
                pieces[i].age += dt * 1.2f;
                pieces[i].velocity += Vector2.down * (6f * dt);
                Transform t = pieces[i].renderer.transform;
                Vector3 next = t.position + (Vector3)(pieces[i].velocity * dt);
                if (next.y < floorY) { next.y = floorY; pieces[i].velocity = Vector2.zero; pieces[i].spin = 0f; }
                t.position = next;
                t.Rotate(0f, 0f, pieces[i].spin * dt);
                pieces[i].renderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - pieces[i].age) * 2f));
                if (pieces[i].age >= 1f) pieces[i].renderer.enabled = false;
            }
        }
    }
}
