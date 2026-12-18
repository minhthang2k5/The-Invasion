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
        [Tooltip("Nhiều khu nối nhau: mỗi khu một khung. Có khung thì bỏ qua 'bounds'.")]
        [SerializeField] private Rect[] rooms;

        private Vector3 velocity;
        private Rigidbody2D targetBody;
        private Rect? overrideRoom;

        /// <summary>Khóa máy quay trong một khung riêng (vd bên trong trạm); null = trở lại khung của màn.</summary>
        public void SetOverrideRoom(Rect? room) => overrideRoom = room;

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
            if (overrideRoom.HasValue && TryGetComponent(out Camera inside)) next = Clamp(next, overrideRoom.Value, inside);
            else if (rooms != null && rooms.Length > 0 && TryGetComponent(out Camera lens)) next = ClampToRooms(next, lens);
            else if (bounds.width > 0f && TryGetComponent(out Camera view))
            {
                float halfHeight = view.orthographicSize, halfWidth = halfHeight * view.aspect;
                next.x = Mathf.Clamp(next.x, bounds.xMin + halfWidth, bounds.xMax - halfWidth);
                next.y = Mathf.Clamp(next.y, bounds.yMin + halfHeight, bounds.yMax - halfHeight);
            }
            transform.position = next;
        }

        // Các khu nằm tách nhau: giữ máy quay trong khung của khu người chơi đang đứng.
        // Nếu người chơi nằm trong nhiều khung chồng nhau (Khu 3: hang và bể nước), chọn khung mà máy quay ít bị ép nhất,
        // nên lúc đổi khung máy quay không bị giật.
        private Vector3 ClampToRooms(Vector3 next, Camera lens)
        {
            Vector2 at = target.position;
            float halfHeight = lens.orthographicSize, halfWidth = halfHeight * lens.aspect;
            Rect best = rooms[0];
            float bestOutside = float.MaxValue, bestPush = float.MaxValue;
            foreach (Rect candidate in rooms)
            {
                var nearest = new Vector2(Mathf.Clamp(at.x, candidate.xMin, candidate.xMax), Mathf.Clamp(at.y, candidate.yMin, candidate.yMax));
                float outside = (nearest - at).sqrMagnitude;
                float push = (ClampInto(next, candidate, halfWidth, halfHeight) - next).sqrMagnitude;
                bool better = outside < bestOutside - 1e-4f || (Mathf.Abs(outside - bestOutside) <= 1e-4f && push < bestPush - 1e-6f);
                if (!better) continue;
                bestOutside = outside;
                bestPush = push;
                best = candidate;
            }
            return ClampInto(next, best, halfWidth, halfHeight);
        }

        private static Vector3 Clamp(Vector3 next, Rect room, Camera lens)
        {
            float halfHeight = lens.orthographicSize, halfWidth = halfHeight * lens.aspect;
            return ClampInto(next, room, halfWidth, halfHeight);
        }

        // Khung nhỏ hơn màn hình theo chiều nào thì canh giữa theo chiều đó.
        private static Vector3 ClampInto(Vector3 position, Rect room, float halfWidth, float halfHeight)
        {
            position.x = room.width <= halfWidth * 2f ? room.center.x : Mathf.Clamp(position.x, room.xMin + halfWidth, room.xMax - halfWidth);
            position.y = room.height <= halfHeight * 2f ? room.center.y : Mathf.Clamp(position.y, room.yMin + halfHeight, room.yMax - halfHeight);
            return position;
        }

        /// <summary>Nhảy thẳng tới người chơi (sau khi chuyển khu), không lướt qua khoảng giữa.</summary>
        public void Snap()
        {
            if (target == null) return;
            velocity = Vector3.zero;
            var goal = new Vector3(target.position.x, target.position.y, transform.position.z);
            if (overrideRoom.HasValue && TryGetComponent(out Camera inside)) goal = Clamp(goal, overrideRoom.Value, inside);
            else if (rooms != null && rooms.Length > 0 && TryGetComponent(out Camera lens)) goal = ClampToRooms(goal, lens);
            transform.position = goal;
        }
    }
}
