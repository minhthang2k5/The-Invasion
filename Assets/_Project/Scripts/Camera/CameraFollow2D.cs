using UnityEngine;

namespace Invasion.CameraSystem
{
    /// <summary>
    /// Camera bám nhân vật đơn giản, có nhìn trước theo hướng bơi (GDD 9.4). Dùng cho sandbox.
    /// Scene thật nên thay bằng CinemachineCamera + Position Composer + Confiner 2D để khóa biên khu.
    /// </summary>
    public class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float smoothTime = 0.2f;
        [Tooltip("Độ nhìn trước theo vận tốc của người chơi.")]
        [SerializeField] private float lookAhead = 0.35f;
        [SerializeField] private float maxLookAhead = 3f;

        [Tooltip("Biên của màn (unit). Để trống (rộng 0) = không giới hạn.")]
        [SerializeField] private Rect bounds;

        private Vector3 velocity;
        private Rigidbody2D targetBody;

        public void SetTarget(Transform t)
        {
            target = t;
            targetBody = t != null ? t.GetComponent<Rigidbody2D>() : null;
        }

        private void Start() => SetTarget(target);

        private void LateUpdate()
        {
            if (target == null) return;
            Vector2 ahead = targetBody != null ? Vector2.ClampMagnitude(targetBody.linearVelocity * lookAhead, maxLookAhead) : Vector2.zero;
            Vector3 goal = new Vector3(target.position.x + ahead.x, target.position.y + ahead.y, transform.position.z);
            Vector3 next = Vector3.SmoothDamp(transform.position, goal, ref velocity, smoothTime);
            if (bounds.width > 0f && TryGetComponent(out Camera view))
            {
                float halfHeight = view.orthographicSize, halfWidth = halfHeight * view.aspect;
                next.x = Mathf.Clamp(next.x, bounds.xMin + halfWidth, bounds.xMax - halfWidth);
                next.y = Mathf.Clamp(next.y, bounds.yMin + halfHeight, bounds.yMax - halfHeight);
            }
            transform.position = next;
        }
    }
}
