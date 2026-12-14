using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // LVL-B1-02: đường hầm và hang thạch anh tối đen, chỉ sáng quanh tinh thể, rương và người chơi.
    [RequireComponent(typeof(SpriteRenderer))]
    public class DarknessOverlay : MonoBehaviour
    {
        private const int MaxLights = 32; // khớp MAX_LIGHTS trong shader

        [Tooltip("Tinh thể phát sáng cố định: xy vị trí, z bán kính.")]
        [SerializeField] private Vector3[] lamps;
        [SerializeField] private Color[] colors;
        [Tooltip("Quầng sáng của từng tinh thể, phập phồng theo đèn.")]
        [SerializeField] private SpriteRenderer[] halos;
        [SerializeField] private Transform chest;
        [SerializeField] private float playerRadius = 2.1f;

        private readonly Vector4[] positions = new Vector4[MaxLights];
        private readonly Vector4[] tints = new Vector4[MaxLights];
        private SpriteRenderer overlay;
        private MaterialPropertyBlock block;
        private Transform player;

        private void Start()
        {
            overlay = GetComponent<SpriteRenderer>();
            block = new MaterialPropertyBlock();
            var movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null) player = movement.transform;
        }

        private void LateUpdate()
        {
            float time = Time.time;
            int count = 0;
            void Add(Vector2 at, float radius, float strength, Color color)
            {
                if (count >= MaxLights) return;
                positions[count] = new Vector4(at.x, at.y, radius, strength);
                tints[count] = color;
                count++;
            }

            for (int i = 0; i < lamps.Length; i++)
            {
                float wave = Mathf.Sin(time * 5f + i * 1.7f);
                Add(lamps[i], lamps[i].z * (1f + 0.1f * wave), 0.9f, colors[i]);
                if (i < halos.Length && halos[i] != null) halos[i].color = new Color(1f, 1f, 1f, 0.75f + 0.25f * wave);
            }
            if (player != null) Add(player.position, playerRadius, 0.8f, new Color(0.55f, 0.85f, 1f));
            if (chest != null) Add((Vector2)chest.position + Vector2.up * 0.6f, 1.8f, 0.85f, new Color(1f, 0.8f, 0.47f));

            overlay.GetPropertyBlock(block);
            block.SetVectorArray("_Lights", positions);
            block.SetVectorArray("_LightColors", tints);
            block.SetInt("_LightCount", count);
            overlay.SetPropertyBlock(block);
        }
    }
}
