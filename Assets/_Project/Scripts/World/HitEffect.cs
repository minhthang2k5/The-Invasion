using UnityEngine;

namespace Invasion.World
{
    // Chớp ngắn tại chỗ đạn/dao trúng (hoặc đạn tan khi hết tầm), tự hủy.
    public class HitEffect : MonoBehaviour
    {
        private const float Life = 0.14f;
        private SpriteRenderer sr;
        private float age, size, alpha;

        public static void Spawn(Sprite sprite, Vector2 position, float size, float alpha = 1f)
        {
            if (sprite == null) return;
            var go = new GameObject("HitEffect");
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 45f));
            var effect = go.AddComponent<HitEffect>();
            effect.sr = go.AddComponent<SpriteRenderer>();
            effect.sr.sprite = sprite;
            effect.sr.sortingOrder = 20;
            effect.size = size;
            effect.alpha = alpha;
            effect.Apply(0f);
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= Life) Destroy(gameObject);
            else Apply(age / Life);
        }

        private void Apply(float t)
        {
            transform.localScale = Vector3.one * (size * Mathf.Lerp(0.6f, 1.15f, t));
            sr.color = new Color(1f, 1f, 1f, alpha * (1f - t * t));
        }
    }
}
