using System.Collections.Generic;
using UnityEngine;

namespace Invasion.World
{
    // ART-ENV-B1: rong, dây leo, san hô đung đưa theo dòng nước. Một script lo mọi cây con (pivot ở gốc).
    public class SwayDecor : MonoBehaviour
    {
        [Tooltip("Góc đung đưa tối đa (độ).")]
        [SerializeField] private float angle = 7f;
        [SerializeField] private float speed = 1.3f;

        private readonly List<Transform> plants = new List<Transform>();

        private void Start()
        {
            foreach (Transform child in transform) plants.Add(child);
        }

        private void Update()
        {
            float t = Time.time * speed;
            foreach (Transform plant in plants)
            {
                Vector3 p = plant.position;
                // Pha theo vị trí: cả bụi lượn thành sóng chứ không lắc cùng lúc.
                float bend = Mathf.Sin(t + p.x * 0.7f + p.y * 0.4f) + 0.4f * Mathf.Sin(t * 2.3f + p.x * 1.9f);
                plant.localRotation = Quaternion.Euler(0f, 0f, bend * angle * 0.7f);
            }
        }
    }
}
