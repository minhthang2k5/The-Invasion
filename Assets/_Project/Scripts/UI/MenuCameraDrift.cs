using UnityEngine;

namespace Invasion.UI
{
    /// <summary>
    /// UI-MENU-01: camera menu chính trôi chậm qua lại → các lớp nền ParallaxLayer lệch nhau, cảnh biển có chiều sâu.
    /// Chỉ dùng ở scene MainMenu.
    /// </summary>
    public class MenuCameraDrift : MonoBehaviour
    {
        [SerializeField] private Vector2 amplitude = new Vector2(1.6f, 0.35f);
        [Tooltip("Số giây cho một vòng qua lại theo X / Y.")]
        [SerializeField] private Vector2 period = new Vector2(34f, 13f);

        private Vector3 origin;

        private void Awake() => origin = transform.position;

        private void LateUpdate()
        {
            float t = Time.unscaledTime;
            transform.position = origin + new Vector3(
                Mathf.Sin(t * Mathf.PI * 2f / period.x) * amplitude.x,
                Mathf.Sin(t * Mathf.PI * 2f / period.y) * amplitude.y,
                0f);
        }
    }
}
