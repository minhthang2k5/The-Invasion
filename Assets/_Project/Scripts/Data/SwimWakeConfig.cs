using System;
using UnityEngine;

namespace Invasion.Data
{
    // MEC-01: hiệu ứng nước động quanh nhân vật khi bơi (dải nước, gợn sóng, bọt khí). Chỉ là hình, không ảnh hưởng di chuyển.
    [CreateAssetMenu(menuName = "Invasion/Swim Wake Config", fileName = "SwimWakeConfig")]
    public class SwimWakeConfig : ScriptableObject
    {
        [Serializable]
        public class Layer
        {
            public Sprite sprite;
            [Tooltip("Bơi được chừng này unit thì sinh một hình. Nhỏ = dày hơn.")]
            [Min(0.05f)] public float spacing = 0.5f;
            [Tooltip("Thời gian tồn tại (giây).")]
            [Min(0.05f)] public float life = 0.7f;
            [Tooltip("Bề ngang lúc sinh, ngẫu nhiên trong khoảng (unit).")]
            public Vector2 size = new Vector2(0.5f, 1f);
            [Tooltip("Lúc tan thì to gấp mấy lần lúc sinh.")]
            public float grow = 1.2f;
            [Range(0f, 1f)] public float alpha = 0.4f;
            [Tooltip("Vị trí dọc thân, ngẫu nhiên trong khoảng (unit, + là phía đầu).")]
            public Vector2 along = new Vector2(-0.7f, 0.35f);
            [Tooltip("Khoảng cách ra hai bên thân, ngẫu nhiên trong khoảng (unit).")]
            public Vector2 side = new Vector2(0.2f, 0.5f);
            [Tooltip("Tốc độ loang ra hai bên (unit/giây).")]
            public float spread = 0.3f;
            [Tooltip("Tốc độ nổi lên (unit/giây), dùng cho bọt khí.")]
            public float rise;
            [Tooltip("Góc lệch ngẫu nhiên so với hướng bơi (độ).")]
            public float tilt;
            [Tooltip("Thứ tự vẽ: thân người = 10, nhỏ hơn là nằm sau người.")]
            public int sortingOrder = 9;
        }

        // Dải nước mảnh kéo theo người bơi, uốn theo đường bơi và lượn theo dòng nước rồi tan.
        [Serializable]
        public class Strand
        {
            public Material material;
            [Tooltip("Bơi được chừng này unit thì bắt đầu một dải mới. Nhỏ = dày hơn.")]
            [Min(0.05f)] public float spacing = 0.55f;
            [Tooltip("Độ dài một dải, ngẫu nhiên trong khoảng (unit).")]
            public Vector2 length = new Vector2(1.1f, 2.4f);
            [Tooltip("Bề dày dải, ngẫu nhiên trong khoảng (unit).")]
            public Vector2 width = new Vector2(0.09f, 0.2f);
            [Tooltip("Lúc tan thì dày gấp mấy lần.")]
            public float grow = 1.8f;
            [Range(0f, 1f)] public float alpha = 0.42f;
            [Tooltip("Thời gian tan sau khi dải đã đủ dài (giây).")]
            [Min(0.05f)] public float fadeTime = 0.75f;
            [Tooltip("Vị trí dọc thân, ngẫu nhiên trong khoảng (unit, + là phía đầu).")]
            public Vector2 along = new Vector2(-0.6f, 0.3f);
            [Tooltip("Khoảng cách ra hai bên thân, ngẫu nhiên trong khoảng (unit).")]
            public Vector2 side = new Vector2(0.12f, 0.46f);
            [Tooltip("Độ lượn sóng của dải (unit). 0 = thẳng theo đường bơi.")]
            public Vector2 waveHeight = new Vector2(0.03f, 0.08f);
            [Tooltip("Khoảng cách giữa hai lượn sóng (unit).")]
            public Vector2 waveLength = new Vector2(1.1f, 1.9f);
            [Tooltip("Dòng nước làm dải uốn mạnh cỡ nào (unit/giây).")]
            public float flow = 0.16f;
            [Tooltip("Số dải tối đa cùng lúc.")]
            [Min(1)] public int max = 20;
            public int sortingOrder = 9;
        }

        [Tooltip("Màu nước (độ đậm nhạt chỉnh ở Alpha từng lớp).")]
        public Color tint = new Color(0.78f, 0.94f, 1f, 1f);
        [Tooltip("Bơi chậm hơn mức này thì không có hiệu ứng (unit/giây).")]
        public float minSpeed = 0.8f;
        [Tooltip("Nước bị kéo theo bao nhiêu phần tốc độ người bơi, rồi chậm dần.")]
        [Range(0f, 1f)] public float drag = 0.18f;
        [Tooltip("Dash thì hiệu ứng đậm gấp mấy lần.")]
        public float dashBoost = 1.6f;
        [Tooltip("Số bọt khí bung ra lúc bắt đầu dash.")]
        [Min(0)] public int dashBubbles = 7;
        [Tooltip("Số gợn sóng + bọt khí tối đa cùng lúc.")]
        [Min(8)] public int maxSprites = 96;

        [Header("Dải nước mềm dọc thân")]
        public Strand strand = new Strand();

        [Header("Gợn sóng phía sau")]
        public Layer ripple = new Layer
        {
            spacing = 0.7f, life = 0.6f, size = new Vector2(0.38f, 0.8f), grow = 1.7f, alpha = 0.2f,
            along = new Vector2(-0.45f, -0.25f), side = new Vector2(0f, 0.22f), spread = 0.25f, tilt = 25f,
        };

        [Header("Bọt khí")]
        public Layer bubble = new Layer
        {
            spacing = 0.9f, life = 1.1f, size = new Vector2(0.06f, 0.14f), grow = 1.1f, alpha = 0.65f,
            along = new Vector2(-0.85f, -0.6f), side = new Vector2(0f, 0.35f), spread = 0.1f, rise = 0.5f, sortingOrder = 14,
        };
    }
}
