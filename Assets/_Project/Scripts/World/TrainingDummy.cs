using UnityEngine;

namespace Invasion.World
{
    // MEC-05 (test): bia tập bắn/chém. Có thanh máu, nháy khi trúng, hiện số sát thương, vỡ rồi tự hồi.
    public class TrainingDummy : MonoBehaviour, IDamageable
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float respawnDelay = 2f;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Transform healthFill;
        [SerializeField] private TextMesh label;

        private Collider2D col;
        private float flashTimer, respawnTimer, labelTimer, recentDamage;
        private Vector3 fillScale;

        public float Health { get; private set; }

        private void Awake()
        {
            col = GetComponent<Collider2D>();
            fillScale = healthFill.localScale;
            Restore();
        }

        public void TakeDamage(float amount, Vector2 hitPoint)
        {
            if (Health <= 0f) return;
            Health = Mathf.Max(0f, Health - amount);
            flashTimer = 0.1f;
            recentDamage = labelTimer > 0f ? recentDamage + amount : amount;
            labelTimer = 0.8f;
            label.text = "-" + Mathf.RoundToInt(recentDamage);
            UpdateBar();
            if (Health > 0f) return;

            label.text = "Vỡ!";
            body.enabled = false;
            col.enabled = false;
            respawnTimer = respawnDelay;
        }

        private void Update()
        {
            // Nháy đỏ và rung nhẹ khi vừa trúng.
            body.color = flashTimer > 0f ? new Color(1f, 0.45f, 0.45f) : Color.white;
            body.transform.localPosition = flashTimer > 0f ? (Vector3)(Random.insideUnitCircle * 0.05f) : Vector3.zero;
            flashTimer -= Time.deltaTime;

            if (labelTimer > 0f && (labelTimer -= Time.deltaTime) <= 0f) label.text = "";

            if (respawnTimer > 0f && (respawnTimer -= Time.deltaTime) <= 0f) Restore();
        }

        private void Restore()
        {
            Health = maxHealth;
            body.enabled = true;
            col.enabled = true;
            label.text = "";
            UpdateBar();
        }

        private void UpdateBar()
        {
            float t = Health / maxHealth;
            healthFill.localScale = new Vector3(fillScale.x * t, fillScale.y, 1f);
            // Thanh co về mép trái (sprite vuông 1x1 unit).
            Vector3 p = healthFill.localPosition;
            healthFill.localPosition = new Vector3(-fillScale.x * (1f - t) * 0.5f, p.y, p.z);
        }
    }
}
