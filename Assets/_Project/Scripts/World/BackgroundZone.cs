using UnityEngine;

namespace Invasion.World
{
    // Nền parallax của một khu luôn bám theo camera nên sẽ lộ ra ở khu khác. Bật nền chỉ khi camera nằm trong [minX, maxX].
    public class BackgroundZone : MonoBehaviour
    {
        [SerializeField] private Transform background;
        [SerializeField] private float minX, maxX;

        private Camera view;

        private void LateUpdate()
        {
            if (view == null) view = Camera.main;
            if (view == null || background == null) return;
            float x = view.transform.position.x;
            bool inside = x >= minX && x <= maxX;
            if (background.gameObject.activeSelf != inside) background.gameObject.SetActive(inside);
        }
    }
}
