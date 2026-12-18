using System;
using System.Collections.Generic;
using UnityEngine;

namespace Invasion.Data
{
    /// <summary>
    /// MEC-08: bảng đổi sprite cho một bộ giáp: frame gốc (giáp cơ bản) -> frame cùng tư thế của giáp này.
    /// Animator và PlayerWalkMode vẫn chạy frame gốc; PlayerGearLook đổi sang frame trong bảng mỗi khung hình.
    /// Menu Invasion/B/8 tạo tự động từ Art/Characters/PlayerArmor/&lt;id giáp&gt;/ (sinh bởi Docs/ArtPreview/gen_gear_looks.py).
    /// </summary>
    [CreateAssetMenu(menuName = "Invasion/Sprite Swap Set", fileName = "Look_")]
    public class SpriteSwapSet : ScriptableObject
    {
        [Serializable]
        public class Pair
        {
            public Sprite from;
            public Sprite to;
        }

        public List<Pair> pairs = new List<Pair>();

        private Dictionary<Sprite, Sprite> map;
        private Dictionary<Sprite, Sprite> reverse;

        /// <summary>Frame của bộ này ứng với frame gốc; không có trong bảng thì trả lại chính frame gốc.</summary>
        public Sprite Get(Sprite from)
        {
            if (from == null) return null;
            if (map == null) Build();
            return map.TryGetValue(from, out Sprite to) && to != null ? to : from;
        }

        /// <summary>Frame trong bảng này có phải frame đã đổi không (từ frame đổi tìm lại frame gốc).</summary>
        public bool TryGetBase(Sprite to, out Sprite from)
        {
            from = null;
            if (to == null) return false;
            if (map == null) Build();
            return reverse.TryGetValue(to, out from);
        }

        private void Build()
        {
            map = new Dictionary<Sprite, Sprite>();
            reverse = new Dictionary<Sprite, Sprite>();
            foreach (var p in pairs)
            {
                if (p == null || p.from == null) continue;
                map[p.from] = p.to;
                if (p.to != null) reverse[p.to] = p.from;
            }
        }

        private void OnValidate() => map = null;
        private void OnEnable() => map = null;
    }
}
