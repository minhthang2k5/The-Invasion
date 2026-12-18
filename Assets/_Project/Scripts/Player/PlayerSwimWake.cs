using Invasion.Data;
using UnityEngine;

namespace Invasion.Player
{
    // MEC-01: nước động nhẹ quanh nhân vật khi bơi. Sinh hình theo quãng đường đã bơi nên đứng yên thì không có,
    // bơi nhanh / dash thì dày hơn. Hình nằm ngoài Player (ở lại trong nước, không bay theo người) và dùng lại, không tạo mới liên tục.
    // Trong trạm (PlayerWalkMode tắt PlayerMovement) thì tắt hẳn.
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerSwimWake : MonoBehaviour
    {
        private const float FadeIn = 0.1f;     // phần đầu đời dùng để hiện dần
        private const float DragDecay = 2f;    // nước bị kéo theo chậm dần nhanh cỡ nào
        private const int StrandPoints = 48;   // số điểm tối đa của một dải nước
        private const float PointStep = 0.08f; // khoảng cách giữa hai điểm (unit)
        private const float JumpDistance = 1.5f; // một khung hình đi xa hơn mức này là dịch chuyển tức thời

        // Dải nước: đang kéo (growing) thì đầu dải bám theo thân, đủ dài thì thả ra cho lượn theo dòng và tan.
        private class Strand
        {
            public LineRenderer line;
            public readonly Vector3[] points = new Vector3[StrandPoints];
            public readonly float[] ages = new float[StrandPoints];
            public int count;
            public bool active, growing;
            public float run, length, age, width, alpha, along, side, waveHeight, waveLength, phase;
        }

        private struct Particle
        {
            public SwimWakeConfig.Layer layer;
            public Vector2 position, pull, drift;
            public float age, size, alpha, flip;
        }

        [SerializeField] private SwimWakeConfig config;

        private PlayerMovement movement;
        private Transform root;
        private SpriteRenderer[] renderers;
        private Particle[] particles;
        private int next;
        private Strand[] strands;
        private Vector2 heading;
        private Vector2 lastPosition;
        private float strandSide = 1f;
        private float strandMeter, rippleMeter, bubbleMeter;
        private bool wasSwimming;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            if (config == null)
            {
                enabled = false;
                return;
            }
            root = new GameObject("SwimWake").transform;
            renderers = new SpriteRenderer[config.maxSprites];
            particles = new Particle[config.maxSprites];
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i] = new GameObject("Wake").AddComponent<SpriteRenderer>();
                renderers[i].transform.SetParent(root, false);
                renderers[i].enabled = false;
            }
            strands = new Strand[config.strand.material != null ? config.strand.max : 0];
            for (int i = 0; i < strands.Length; i++)
            {
                var line = new GameObject("Strand").AddComponent<LineRenderer>();
                line.transform.SetParent(root, false);
                line.sharedMaterial = config.strand.material;
                line.textureMode = LineTextureMode.Stretch; // ảnh kéo giãn cả dải: hai đầu luôn tan mềm
                line.sortingOrder = config.strand.sortingOrder;
                line.numCornerVertices = 2;
                line.enabled = false;
                strands[i] = new Strand { line = line };
            }
        }

        private void OnEnable()
        {
            movement.Dashed += OnDashed;
            lastPosition = transform.position;
        }

        private void OnDisable()
        {
            movement.Dashed -= OnDashed;
            Clear();
        }

        private void OnDestroy()
        {
            if (root != null) Destroy(root.gameObject);
        }

        private void LateUpdate()
        {
            if (!movement.enabled) // đang đi bộ trong trạm: không có nước
            {
                if (wasSwimming) Clear();
                wasSwimming = false;
                return;
            }
            wasSwimming = true;
            if (Time.deltaTime <= 0f) return;

            Vector2 position = transform.position;
            if ((position - lastPosition).sqrMagnitude > JumpDistance * JumpDistance) Clear(); // hồi sinh, tải game
            lastPosition = position;

            Vector2 velocity = movement.Velocity;
            float speed = velocity.magnitude;
            if (speed > config.minSpeed)
            {
                float strength = movement.IsDashing ? config.dashBoost : Mathf.Clamp01(speed / movement.Config.moveSpeed);
                float distance = speed * Time.deltaTime;
                PullStrands(position, velocity / speed, distance, strength);
                Emit(config.ripple, ref rippleMeter, distance, velocity, strength);
                Emit(config.bubble, ref bubbleMeter, distance, velocity, strength);
            }
            else ReleaseStrands();
            Animate(Time.deltaTime);
            AnimateStrands(Time.deltaTime);
        }

        private void PullStrands(Vector2 position, Vector2 direction, float distance, float strength)
        {
            // Đổi hướng gấp thì thả dải cũ; rẽ từ từ thì hướng xoay mượt để dải uốn cong chứ không gãy góc.
            if (Vector2.Dot(heading, direction) < 0.2f)
            {
                ReleaseStrands();
                heading = direction;
            }
            else heading = Vector2.Lerp(heading, direction, 1f - Mathf.Exp(-12f * Time.deltaTime)).normalized;

            var c = config.strand;
            strandMeter += distance;
            if (strandMeter >= c.spacing)
            {
                strandMeter %= c.spacing;
                StartStrand(strength);
            }

            Vector2 left = new Vector2(-heading.y, heading.x);
            foreach (var s in strands)
            {
                if (!s.growing) continue;
                s.run += distance;
                float offset = s.side + s.waveHeight * Mathf.Sin(s.run / s.waveLength * Mathf.PI * 2f + s.phase);
                Vector3 head = position + heading * s.along + left * offset;
                // Điểm cuối luôn là đầu dải; đi đủ một bước mới chốt lại thành điểm mới.
                bool add = s.count < 2 || (s.points[s.count - 1] - s.points[s.count - 2]).sqrMagnitude >= PointStep * PointStep;
                if (add && s.count < StrandPoints) s.count++;
                s.points[s.count - 1] = head;
                s.ages[s.count - 1] = 0f;
                if (s.run >= s.length || s.count == StrandPoints) s.growing = false;
            }
        }

        private void StartStrand(float strength)
        {
            var c = config.strand;
            foreach (var s in strands)
            {
                if (s.active) continue;
                strandSide = -strandSide; // luân phiên hai bên thân
                s.active = s.growing = true;
                s.count = 0;
                s.run = s.age = 0f;
                s.length = Random.Range(c.length.x, c.length.y);
                s.width = Random.Range(c.width.x, c.width.y);
                s.alpha = Mathf.Min(1f, c.alpha * strength * Random.Range(0.55f, 1f));
                s.along = Random.Range(c.along.x, c.along.y);
                s.side = strandSide * Random.Range(c.side.x, c.side.y);
                s.waveHeight = Random.Range(c.waveHeight.x, c.waveHeight.y);
                s.waveLength = Mathf.Max(0.1f, Random.Range(c.waveLength.x, c.waveLength.y));
                s.phase = Random.value * Mathf.PI * 2f;
                return;
            }
        }

        private void ReleaseStrands()
        {
            foreach (var s in strands) s.growing = false;
        }

        private void AnimateStrands(float dt)
        {
            var c = config.strand;
            float time = Time.time;
            foreach (var s in strands)
            {
                if (!s.active) continue;
                if (!s.growing) s.age += dt;
                float t = s.age / c.fadeTime;
                if (t >= 1f)
                {
                    s.active = false;
                    s.line.enabled = false;
                    continue;
                }
                for (int i = 0; i < s.count; i++)
                {
                    s.ages[i] += dt;
                    // Vừa rời thân thì còn thẳng, sau đó mới bị dòng nước uốn dần.
                    Vector2 move = Flow(s.points[i], time) * (c.flow * Mathf.Min(1f, s.ages[i] / 0.3f) * dt);
                    s.points[i] += (Vector3)move;
                }
                s.line.enabled = s.count >= 3;
                if (!s.line.enabled) continue;
                s.line.positionCount = s.count;
                s.line.SetPositions(s.points);
                s.line.widthMultiplier = s.width * Mathf.Lerp(1f, c.grow, t);
                Color color = config.tint;
                color.a *= s.alpha * Mathf.Min(1f, s.run / 0.5f) * Mathf.Pow(1f - t, 1.5f);
                s.line.startColor = color;
                s.line.endColor = color;
            }
        }

        /// <summary>Dòng nước xoáy nhẹ, trơn theo vị trí và thời gian: điểm gần nhau trôi gần giống nhau nên dải không bị gãy.</summary>
        private static Vector2 Flow(Vector2 p, float t) => new Vector2(
            Mathf.Sin(p.y * 2.3f + t * 1.3f) + 0.5f * Mathf.Sin(p.y * 4.1f - p.x * 1.7f + t * 0.9f),
            Mathf.Sin(p.x * 2.1f - t * 1.1f) + 0.5f * Mathf.Sin(p.x * 3.7f + p.y * 1.9f + t * 1.6f));

        private void OnDashed()
        {
            // Vận tốc dash chỉ có từ FixedUpdate kế tiếp nên bọt bung tròn quanh người, không cần hướng.
            for (int i = 0; i < config.dashBubbles; i++)
                Spawn(config.bubble, transform.position, Random.insideUnitCircle.normalized * movement.Config.moveSpeed, 1f);
        }

        private void Emit(SwimWakeConfig.Layer layer, ref float meter, float distance, Vector2 velocity, float strength)
        {
            meter += distance;
            Vector2 back = -velocity.normalized;
            while (meter >= layer.spacing)
            {
                meter -= layer.spacing;
                // Lùi lại đúng chỗ đã bơi qua để dash (nhiều hình trong một khung hình) vẫn rải đều.
                Spawn(layer, (Vector2)transform.position + back * Mathf.Min(meter, distance), velocity, strength);
            }
        }

        private void Spawn(SwimWakeConfig.Layer layer, Vector2 center, Vector2 velocity, float strength)
        {
            if (layer.sprite == null) return;
            Vector2 forward = velocity.normalized;
            float flip = Random.value < 0.5f ? -1f : 1f;
            Vector2 outward = new Vector2(-forward.y, forward.x) * flip;

            int i = next;
            next = (next + 1) % particles.Length;
            particles[i] = new Particle
            {
                layer = layer,
                position = center + forward * Random.Range(layer.along.x, layer.along.y) + outward * Random.Range(layer.side.x, layer.side.y),
                pull = velocity * config.drag,
                drift = outward * layer.spread + Vector2.up * layer.rise,
                size = Random.Range(layer.size.x, layer.size.y) / layer.sprite.bounds.size.x,
                alpha = Mathf.Min(1f, layer.alpha * strength),
                flip = flip,
            };

            var sr = renderers[i];
            sr.sprite = layer.sprite;
            sr.sortingOrder = layer.sortingOrder;
            float angle = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg + Random.Range(-layer.tilt, layer.tilt);
            // Bọt khí giữ thẳng để đốm sáng luôn ở phía trên.
            sr.transform.rotation = Quaternion.Euler(0f, 0f, layer.rise > 0f ? 0f : angle);
            if (layer.rise > 0f) particles[i].flip = 1f;
            sr.enabled = true;
        }

        private void Animate(float dt)
        {
            for (int i = 0; i < particles.Length; i++)
            {
                var layer = particles[i].layer;
                if (layer == null) continue;
                ref Particle p = ref particles[i];
                p.age += dt;
                float t = p.age / layer.life;
                if (t >= 1f)
                {
                    p.layer = null;
                    renderers[i].enabled = false;
                    continue;
                }
                p.position += (p.pull * Mathf.Exp(-DragDecay * p.age) + p.drift) * dt;
                float scale = p.size * Mathf.Lerp(1f, layer.grow, t);
                Transform tr = renderers[i].transform;
                tr.position = p.position;
                tr.localScale = new Vector3(scale, scale * p.flip, 1f);
                Color c = config.tint;
                c.a *= p.alpha * Mathf.Min(1f, t / FadeIn) * Mathf.Pow(1f - t, 1.2f);
                renderers[i].color = c;
            }
        }

        private void Clear()
        {
            if (particles == null) return;
            for (int i = 0; i < particles.Length; i++)
            {
                particles[i].layer = null;
                if (renderers[i] != null) renderers[i].enabled = false;
            }
            foreach (var s in strands)
            {
                s.active = s.growing = false;
                if (s.line != null) s.line.enabled = false;
            }
            strandMeter = rippleMeter = bubbleMeter = 0f;
        }
    }
}
