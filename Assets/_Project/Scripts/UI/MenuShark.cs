using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// UI-MENU-01: bóng cá mập bơi sau menu. Ảnh được chia thành nhiều cột và uốn theo sóng, đuôi quẫy mạnh hơn đầu
    /// (đầu cá quay sang trái).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class MenuShark : MaskableGraphic
    {
        private const int Columns = 48;

        [SerializeField] private Texture texture;
        [SerializeField] private float headSway = 6f;
        [SerializeField] private float tailSway = 48f;
        [SerializeField] private float waves = 0.67f;

        private float phase;

        public override Texture mainTexture => texture != null ? texture : s_WhiteTexture;

        public float Phase
        {
            set
            {
                phase = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            Color32 tint = color;
            for (int i = 0; i <= Columns; i++)
            {
                float u = i / (float)Columns;
                float tail = Mathf.Clamp01((u - 0.3f) / 0.7f);
                float offset = -(headSway + tailSway * tail * tail) * Mathf.Sin(phase - u * waves * 2f * Mathf.PI);
                float x = rect.xMin + u * rect.width;
                vh.AddVert(new Vector3(x, rect.yMin + offset), tint, new Vector2(u, 0f));
                vh.AddVert(new Vector3(x, rect.yMax + offset), tint, new Vector2(u, 1f));
                if (i == 0) continue;
                int v = i * 2;
                vh.AddTriangle(v - 2, v - 1, v + 1);
                vh.AddTriangle(v - 2, v + 1, v);
            }
        }
    }
}
