using UnityEngine;

namespace Invasion.World
{
    // Hiệu ứng nhiều frame chạy một lần tại chỗ rồi tự hủy (vết cắn...).
    public class SpriteBurst : MonoBehaviour
    {
        private Sprite[] frames;
        private SpriteRenderer sr;
        private float fps, age;

        public static void Spawn(Sprite[] frames, Vector2 position, float fps)
        {
            if (frames == null || frames.Length == 0) return;
            var go = new GameObject("SpriteBurst");
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 1.3f;
            var burst = go.AddComponent<SpriteBurst>();
            burst.sr = go.AddComponent<SpriteRenderer>();
            burst.sr.sortingOrder = 30;
            burst.frames = frames;
            burst.fps = fps;
            burst.sr.sprite = frames[0];
        }

        private void Update()
        {
            age += Time.deltaTime;
            int i = (int)(age * fps);
            if (i >= frames.Length) Destroy(gameObject);
            else sr.sprite = frames[i];
        }
    }
}
