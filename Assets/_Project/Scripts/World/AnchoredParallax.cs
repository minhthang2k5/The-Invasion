using UnityEngine;

namespace Invasion.World
{
    // ART-ENV-B4: lớp nền parallax cho khu nằm xa gốc (bên trong lâu đài). Khác ParallaxLayer ở chỗ lấy mốc là
    // vị trí camera lúc lớp khớp với thiết kế (anchor), không phải vị trí camera lúc vào game.
    // follow: 0 = đứng yên như vật trong màn, 1 = dính theo camera, âm = trôi nhanh hơn màn (tiền cảnh).
    public class AnchoredParallax : MonoBehaviour
    {
        [SerializeField] private Vector2 follow = new Vector2(0.5f, 0f);
        [SerializeField] private Vector2 anchor;
        [Tooltip("Lặp ngang theo bước này (unit). 0 = không lặp.")]
        [SerializeField] private float repeatWidth;

        private Transform cam;
        private Vector3 home;

        private void Start()
        {
            var main = Camera.main;
            if (main == null) { enabled = false; return; }
            cam = main.transform;
            home = transform.position;
        }

        private void LateUpdate()
        {
            Vector3 position = home + new Vector3((cam.position.x - anchor.x) * follow.x, (cam.position.y - anchor.y) * follow.y, 0f);
            if (repeatWidth > 0f) position.x += Mathf.Round((cam.position.x - position.x) / repeatWidth) * repeatWidth;
            transform.position = position;
        }
    }
}
