using UnityEngine;

namespace Invasion.World
{
    // ART-ENV-B1 (GDD 6.6): một lớp nền parallax. Lớp càng xa thì factor càng gần 1 (gần như dính theo camera).
    // SpriteRenderer để Draw Mode = Tiled, rộng gấp 3 ảnh: lớp tự dời theo bội số độ rộng ảnh nên lặp ngang vô tận.
    // Chỉ là hình: không có collider, không ảnh hưởng gameplay.
    [RequireComponent(typeof(SpriteRenderer))]
    public class ParallaxLayer : MonoBehaviour
    {
        [Tooltip("0 = đứng yên như vật thể trong màn, 1 = đi theo camera. X: ngang, Y: dọc.")]
        [SerializeField] private Vector2 factor = new Vector2(0.5f, 0.7f);
        [Tooltip("Lặp ảnh theo chiều ngang (ảnh phải liền mạch hai mép trái/phải).")]
        [SerializeField] private bool repeatX = true;

        private Transform cam;
        private Vector3 startPos, camStart;
        private float width;

        private void Start()
        {
            var main = Camera.main;
            if (main == null)
            {
                enabled = false;
                return;
            }
            cam = main.transform;
            startPos = transform.position;
            camStart = cam.position;
            var sr = GetComponent<SpriteRenderer>();
            width = sr.sprite != null ? sr.sprite.bounds.size.x * transform.lossyScale.x : 0f;
        }

        private void LateUpdate()
        {
            Vector3 moved = cam.position - camStart;
            Vector3 pos = new Vector3(startPos.x + moved.x * factor.x, startPos.y + moved.y * factor.y, startPos.z);
            if (repeatX && width > 0f)
                pos.x += Mathf.Round((cam.position.x - pos.x) / width) * width; // giữ một bản ảnh ngay dưới camera
            transform.position = pos;
        }
    }
}
