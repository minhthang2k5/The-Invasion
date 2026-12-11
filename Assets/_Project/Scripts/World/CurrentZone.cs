using UnityEngine;

namespace Invasion.World
{
    // MEC-01 / Khu 3: dòng chảy đẩy mọi Rigidbody2D trong vùng theo một hướng.
    // Người chơi vẫn bơi ngược được nếu strength < lực bơi; dash để vượt qua nhanh.
    [RequireComponent(typeof(Collider2D))]
    public class CurrentZone : MonoBehaviour
    {
        [Tooltip("Hướng dòng chảy (local space của object, xoay object để đổi hướng).")]
        [SerializeField] private Vector2 direction = Vector2.left;
        [Tooltip("Gia tốc đẩy (unit/giây²).")]
        [SerializeField] private float strength = 20f;

        public Vector2 WorldDirection => ((Vector2)transform.TransformDirection(direction)).normalized;

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerStay2D(Collider2D other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null || rb.bodyType != RigidbodyType2D.Dynamic) return;
            rb.AddForce(WorldDirection * strength * rb.mass);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.8f);
            Vector3 p = transform.position;
            Vector3 d = (Vector3)WorldDirection;
            Gizmos.DrawLine(p - d, p + d);
            Gizmos.DrawLine(p + d, p + d * 0.6f + Quaternion.Euler(0, 0, 90) * d * 0.3f);
            Gizmos.DrawLine(p + d, p + d * 0.6f + Quaternion.Euler(0, 0, -90) * d * 0.3f);
        }
    }
}
