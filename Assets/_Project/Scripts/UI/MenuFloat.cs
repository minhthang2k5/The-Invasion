using UnityEngine;

namespace Invasion.UI
{
    /// <summary>
    /// UI-MENU-01: làm vật nổi bồng bềnh (lên xuống + nghiêng nhẹ) và tùy chọn chạy chuỗi khung hình (người thợ lặn ở menu).
    /// Dùng thời gian thực nên vẫn chạy khi timeScale = 0.
    /// </summary>
    public class MenuFloat : MonoBehaviour
    {
        [SerializeField] private float bobHeight = 0.18f;
        [SerializeField] private float bobPeriod = 4.5f;
        [SerializeField] private float tiltDegrees = 3f;
        [SerializeField] private float tiltPeriod = 6.5f;

        [Header("Chuỗi khung hình (tùy chọn)")]
        [SerializeField] private SpriteRenderer target;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float framesPerSecond = 8f;

        private Vector3 origin;
        private float phase;

        private void Awake()
        {
            origin = transform.localPosition;
            phase = Random.value * 10f;
        }

        private void LateUpdate()
        {
            float t = Time.unscaledTime + phase;
            transform.localPosition = origin + Vector3.up * (Mathf.Sin(t * Mathf.PI * 2f / bobPeriod) * bobHeight);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 2f / tiltPeriod) * tiltDegrees);
            if (target != null && frames != null && frames.Length > 0)
                target.sprite = frames[(int)(Time.unscaledTime * framesPerSecond) % frames.Length];
        }
    }
}
