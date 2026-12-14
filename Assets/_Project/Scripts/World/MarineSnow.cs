using UnityEngine;

namespace Invasion.World
{
    // ART-ENV-B1: bụi nước trôi lững lờ, luôn phủ khung nhìn.
    public class MarineSnow : MonoBehaviour
    {
        [SerializeField] private Sprite mote;
        [SerializeField] private Material material;
        [SerializeField] private int count = 140;
        [SerializeField] private Vector2 drift = new Vector2(-0.12f, -0.08f);
        [SerializeField] private int sortingOrder = 22;

        private SpriteRenderer[] items;
        private Vector3[] seeds;
        private Camera view;

        private void Start()
        {
            view = Camera.main;
            if (view == null) { enabled = false; return; }
            items = new SpriteRenderer[count];
            seeds = new Vector3[count];
            var random = new System.Random(5);
            float Next() => (float)random.NextDouble();
            for (int i = 0; i < count; i++)
            {
                var sr = new GameObject("Mote").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(transform, false);
                sr.sprite = mote;
                sr.sharedMaterial = material;
                sr.sortingOrder = sortingOrder;
                sr.color = new Color(1f, 1f, 1f, 0.2f + Next() * 0.4f);
                sr.transform.localScale = Vector3.one * (Mathf.Lerp(0.03f, 0.09f, Next() * Next()) / mote.bounds.size.x);
                items[i] = sr;
                seeds[i] = new Vector3(Next() * 40f, Next() * 30f, Next() * 6.28f);
            }
        }

        private void LateUpdate()
        {
            float time = Time.time;
            float width = view.orthographicSize * view.aspect * 2f + 2f;
            float height = view.orthographicSize * 2f + 2f;
            Vector3 corner = view.transform.position - new Vector3(width, height, 0f) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                Vector3 s = seeds[i];
                float x = s.x + drift.x * time + Mathf.Sin(time * 0.7f + s.z) * 0.25f;
                float y = s.y + drift.y * time + Mathf.Cos(time * 0.5f + s.z) * 0.15f;
                // Gắn với thế giới, ra khỏi khung thì vòng lại phía bên kia.
                items[i].transform.position = new Vector3(corner.x + Mathf.Repeat(x - corner.x, width),
                    corner.y + Mathf.Repeat(y - corner.y, height), 0f);
            }
        }
    }
}
