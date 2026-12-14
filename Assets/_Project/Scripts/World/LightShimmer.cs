using UnityEngine;

namespace Invasion.World
{
    // ART-ENV-B1: tia nắng rọi xuống, đậm nhạt và lắc nhẹ theo mặt nước.
    public class LightShimmer : MonoBehaviour
    {
        private SpriteRenderer[] rays;
        private float[] angles;

        private void Start()
        {
            rays = GetComponentsInChildren<SpriteRenderer>();
            angles = new float[rays.Length];
            for (int i = 0; i < rays.Length; i++) angles[i] = rays[i].transform.localEulerAngles.z;
        }

        private void Update()
        {
            float time = Time.time;
            for (int i = 0; i < rays.Length; i++)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(time * (0.5f + 0.13f * (i % 4)) + i * 1.7f);
                rays[i].color = new Color(1f, 1f, 1f, 0.18f + 0.35f * wave);
                rays[i].transform.localRotation = Quaternion.Euler(0f, 0f, angles[i] + Mathf.Sin(time * 0.3f + i) * 2.5f);
            }
        }
    }
}
