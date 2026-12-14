using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// UI-MENU-01: tia sáng mặt nước chiếu xuống, lắc nhẹ và sáng tối lệch nhịp nhau; tùy chọn ánh sáng nhịp thở sau tiêu đề.
    /// </summary>
    public class MenuLightRays : MonoBehaviour
    {
        [SerializeField] private Image[] rays;
        [SerializeField] private float swayDegrees = 4f;
        [SerializeField] private float swayPeriod = 9f;
        [SerializeField] private Vector2 alphaRange = new Vector2(0.05f, 0.2f);
        [SerializeField] private float pulsePeriod = 5f;

        [Header("Ánh sáng sau tiêu đề")]
        [SerializeField] private Image titleGlow;
        [SerializeField] private Vector2 glowAlpha = new Vector2(0.12f, 0.28f);

        private float[] baseAngles;

        private void Awake()
        {
            baseAngles = new float[rays.Length];
            for (int i = 0; i < rays.Length; i++)
                if (rays[i] != null) baseAngles[i] = rays[i].rectTransform.localEulerAngles.z;
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            for (int i = 0; i < rays.Length; i++)
            {
                var ray = rays[i];
                if (ray == null) continue;
                float offset = i * 1.7f;
                ray.rectTransform.localRotation = Quaternion.Euler(0f, 0f,
                    baseAngles[i] + Mathf.Sin((t + offset) * Mathf.PI * 2f / swayPeriod) * swayDegrees);
                var c = ray.color;
                c.a = Mathf.Lerp(alphaRange.x, alphaRange.y, 0.5f + 0.5f * Mathf.Sin((t + offset * 1.3f) * Mathf.PI * 2f / pulsePeriod));
                ray.color = c;
            }
            if (titleGlow != null)
            {
                var c = titleGlow.color;
                c.a = Mathf.Lerp(glowAlpha.x, glowAlpha.y, 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f / 4f));
                titleGlow.color = c;
            }
        }
    }
}
