using UnityEngine;

namespace Invasion.World
{
    // ART-ENV-B1: phát lặp một chuỗi khung hình đã vẽ sẵn (hải quỳ phát sáng...). Mỗi vật lệch pha riêng để không nhấp nháy cùng lúc.
    // Chỉ là hình: không collider, không ảnh hưởng gameplay.
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteLoop : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float framesPerSecond = 9f;
        [Tooltip("Lệch pha 0..1 của vòng lặp.")]
        [Range(0f, 1f)] [SerializeField] private float offset;

        private SpriteRenderer sprite;

        private void Awake() => sprite = GetComponent<SpriteRenderer>();

        private void Update()
        {
            if (frames == null || frames.Length == 0) return;
            int index = (int)(Time.time * framesPerSecond + offset * frames.Length) % frames.Length;
            sprite.sprite = frames[index];
        }
    }
}
