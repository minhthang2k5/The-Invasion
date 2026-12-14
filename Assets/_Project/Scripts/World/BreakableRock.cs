using Invasion.Core;
using UnityEngine;

namespace Invasion.World
{
    // LVL-B1-02: tảng đá nứt xanh chắn lối. Đạn và dao chỉ kêu "cốc"; chỉ kỹ năng súng (cá mập) phá được.
    [RequireComponent(typeof(Collider2D), typeof(AudioSource))]
    public class BreakableRock : MonoBehaviour, IMeleeTarget, ISkillTarget
    {
        private const float DebrisTime = 1.6f;

        [Tooltip("Id để lưu trạng thái đã phá.")]
        [SerializeField] private string id = "b1_z2_rock";
        [SerializeField] private SpriteRenderer body;
        [Tooltip("Frame vết nứt sáng nhấp nhịp.")]
        [SerializeField] private Sprite[] frames;
        [SerializeField] private Sprite[] pieces;
        [Tooltip("Chỗ của từng mảnh so với tâm tảng đá.")]
        [SerializeField] private Vector2[] pieceOffsets;
        [SerializeField] private Sprite bubble;
        [SerializeField] private Material material;
        [SerializeField] private AudioClip knockSound;
        [SerializeField] private AudioClip breakSound;

        private SpriteRenderer[] debris;
        private Vector2[] velocities;
        private float[] spins;
        private float age = -1f, jolt;
        private Vector3 home;

        private void Start()
        {
            home = body.transform.localPosition;
            GetComponent<AudioSource>().spatialBlend = 0f;
            gameObject.AddComponent<Invasion.Audio.AudioChannelVolume>(); // theo thanh Tiếng game
            if (GameProgress.HasFlag(id)) gameObject.SetActive(false);
        }

        /// <summary>Đạn thường: không vỡ.</summary>
        public void TakeDamage(float amount, Vector2 hitPoint) => Knock();

        /// <summary>Dao: cũng không vỡ.</summary>
        public void TakeMelee(float amount, Vector2 hitPoint) => Knock();

        private void Knock()
        {
            if (age >= 0f) return;
            jolt = 0.12f;
            if (knockSound != null) GetComponent<AudioSource>().PlayOneShot(knockSound, 0.95f);
        }

        /// <summary>Kỹ năng cá mập: vỡ tung, mở đường.</summary>
        public void TakeSkill(float amount, Vector2 hitPoint)
        {
            if (age >= 0f) return;
            age = 0f;
            GetComponent<Collider2D>().enabled = false;
            body.enabled = false;
            GameProgress.SetFlag(id);
            GameEvents.RaiseToast("Đường đã mở!");
            if (breakSound != null) GetComponent<AudioSource>().PlayOneShot(breakSound, 1f);

            int count = pieces.Length + 30;
            debris = new SpriteRenderer[count];
            velocities = new Vector2[count];
            spins = new float[count];
            float away = hitPoint.x <= transform.position.x ? 1f : -1f; // văng theo hướng cá mập lao tới
            for (int i = 0; i < count; i++)
            {
                bool stone = i < pieces.Length;
                var sr = new GameObject(stone ? "Piece" : "Bubble").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(transform, false);
                sr.sprite = stone ? pieces[i] : bubble;
                sr.sharedMaterial = material;
                sr.sortingOrder = stone ? 16 : 17;
                Vector2 offset = stone ? pieceOffsets[i] : Random.insideUnitCircle * 1.2f;
                sr.transform.localPosition = offset;
                if (!stone) sr.transform.localScale = Vector3.one * Random.Range(0.1f, 0.35f);
                debris[i] = sr;
                velocities[i] = stone
                    ? new Vector2(away * Random.Range(2f, 7f) + offset.x * 2f, offset.y * 2.6f + Random.Range(-1f, 2f))
                    : Random.insideUnitCircle * 4f + Vector2.up;
                spins[i] = stone ? Random.Range(-220f, 220f) : 0f;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (age < 0f)
            {
                body.sprite = frames[(int)(Time.time * 10f) % frames.Length];
                jolt = Mathf.Max(0f, jolt - dt);
                body.transform.localPosition = home + new Vector3(jolt > 0f ? Mathf.Sin(Time.time * 90f) * 0.05f : 0f, 0f, 0f);
                return;
            }

            age += dt;
            for (int i = 0; i < debris.Length; i++)
            {
                velocities[i] += Vector2.down * ((i < pieces.Length ? 5f : -3f) * dt);
                velocities[i] *= 1f - 1.2f * dt; // nước cản
                debris[i].transform.localPosition += (Vector3)(velocities[i] * dt);
                debris[i].transform.Rotate(0f, 0f, spins[i] * dt);
                debris[i].color = new Color(1f, 1f, 1f, Mathf.Clamp01((DebrisTime - age) * 1.8f));
            }
            // Mảnh vỡ tan xong vẫn giữ object tới khi hết tiếng, tắt sớm sẽ cụt tiếng.
            if (age >= Mathf.Max(DebrisTime, breakSound != null ? breakSound.length : 0f)) gameObject.SetActive(false);
        }
    }
}
