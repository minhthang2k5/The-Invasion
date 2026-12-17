using UnityEngine;

namespace Invasion.World
{
    // ART-ENV-B1: đèn, tinh thể và cửa sổ lâu đài nhấp nháy nhẹ bằng cách đổi độ trong suốt của quầng sáng.
    // Chỉ là hình: không collider, không ảnh hưởng gameplay.
    [RequireComponent(typeof(SpriteRenderer))]
    public class GlowFlicker : MonoBehaviour
    {
        [Range(0f, 1f)] [SerializeField] private float baseAlpha = 0.5f;
        [Tooltip("Mức dao động quanh độ sáng gốc (0..1).")]
        [Range(0f, 1f)] [SerializeField] private float amount = 0.3f;
        [SerializeField] private float speed = 1f;
        [Tooltip("Bật = nhịp thở chậm (ngọc trai). Tắt = chập chờn (đèn).")]
        [SerializeField] private bool pulse;
        [SerializeField] private float phase;

        private SpriteRenderer sprite;

        private void Awake() => sprite = GetComponent<SpriteRenderer>();

        private void Update()
        {
            float t = Time.time * speed + phase;
            float wave = pulse ? Mathf.Sin(t * 1.3f) : 0.55f * Mathf.Sin(t * 2.1f) + 0.45f * Mathf.Sin(t * 5.3f + 1.7f);
            Color color = sprite.color;
            color.a = Mathf.Clamp01(baseAlpha * (1f + amount * wave));
            sprite.color = color;
        }
    }
}
