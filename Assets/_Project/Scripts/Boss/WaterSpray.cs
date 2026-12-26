using System.Collections.Generic;
using UnityEngine;

namespace Invasion.Boss
{
    // BOSS-01: giọt nước và bóng mờ của lưỡi liềm và đinh ba nước. Là object riêng để khi đòn vỡ, các giọt còn bay nốt rồi mới tan.
    public class WaterSpray : MonoBehaviour
    {
        private class Fleck
        {
            public SpriteRenderer sr;
            public Vector2 velocity;
            public Color color;
            public float age, life, size, gravity;
        }

        private readonly List<Fleck> live = new List<Fleck>();
        private readonly Stack<Fleck> spare = new Stack<Fleck>();
        private GameObject owner;

        /// <param name="owner">Khi object này mất và giọt cuối tan hết thì cụm nước tự hủy.</param>
        public static WaterSpray Create(GameObject owner)
        {
            var spray = new GameObject("WaterSpray").AddComponent<WaterSpray>();
            spray.owner = owner;
            return spray;
        }

        /// <summary>Một giọt nước: bay theo velocity, chậm dần trong nước, nhỏ lại rồi tan.</summary>
        public void Drop(Vector2 position, Vector2 velocity, float size, float life)
        {
            float blue = Random.value;
            Color color = Color.Lerp(new Color(0.85f, 0.98f, 1f, 0.95f), new Color(0.25f, 0.7f, 1f, 0.9f), blue);
            Emit(BossFx.Drop, position, Quaternion.identity, velocity, size, life, 1.5f, color, 17);
        }

        /// <summary>Bóng mờ đứng yên tại chỗ đòn vừa bay qua.</summary>
        public void Ghost(Sprite sprite, Transform source, float alpha, float life, bool flipY = false, int order = 15) =>
            Emit(sprite, source.position, source.rotation, Vector2.zero, source.localScale.x, life, 0f, new Color(0.45f, 0.8f, 1f, alpha), order, flipY);

        private void Emit(Sprite sprite, Vector2 position, Quaternion rotation, Vector2 velocity, float size, float life,
            float gravity, Color color, int order, bool flipY = false)
        {
            Fleck f;
            if (spare.Count > 0) f = spare.Pop();
            else
            {
                var go = new GameObject("Fleck");
                go.transform.SetParent(transform, false);
                f = new Fleck { sr = go.AddComponent<SpriteRenderer>() };
            }
            f.sr.enabled = true;
            f.sr.sprite = sprite;
            f.sr.flipY = flipY;
            f.sr.sortingOrder = order;
            f.sr.color = color;
            f.sr.transform.SetPositionAndRotation(position, rotation);
            f.sr.transform.localScale = Vector3.one * size;
            f.velocity = velocity;
            f.color = color;
            f.size = size;
            f.life = life;
            f.gravity = gravity;
            f.age = 0f;
            live.Add(f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float drag = Mathf.Exp(-3f * dt);
            for (int i = live.Count - 1; i >= 0; i--)
            {
                Fleck f = live[i];
                f.age += dt;
                if (f.age >= f.life)
                {
                    f.sr.enabled = false;
                    spare.Push(f);
                    live.RemoveAt(i);
                    continue;
                }
                float left = 1f - f.age / f.life;
                f.velocity = f.velocity * drag + Vector2.down * (f.gravity * dt);
                f.sr.transform.position += (Vector3)(f.velocity * dt);
                if (f.gravity > 0f) f.sr.transform.localScale = Vector3.one * (f.size * Mathf.Sqrt(left)); // giọt nhỏ dần; bóng mờ giữ cỡ
                f.sr.color = new Color(f.color.r, f.color.g, f.color.b, f.color.a * left);
            }
            if (live.Count == 0 && owner == null) Destroy(gameObject);
        }
    }
}
