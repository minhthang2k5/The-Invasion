using System;
using UnityEngine;

namespace Invasion.Data
{
    // UI-MAP-01: bản đồ từng khu (phím M). Asset Data/MapConfig.asset, danh sách khu do menu Invasion/Màn chơi/Dựng bản đồ sinh ra.
    [CreateAssetMenu(menuName = "Invasion/Map Config", fileName = "MapConfig")]
    public class MapConfig : ScriptableObject
    {
        [Serializable]
        public class Zone
        {
            [Tooltip("Id duy nhất, dùng trong bản lưu.")]
            public string id;
            public string title;
            public string subtitle;
            [Tooltip("Vùng của khu trong scene (unit).")]
            public Rect area;
            [Tooltip("Kéo cao hình khi vẽ (hành lang dài và thấp).")]
            [Min(1f)] public float heightScale = 1f;
            public Sprite picture;

            [Header("Mảng (vùng đen mở theo từng mảng)")]
            [Tooltip("Id các mảng, dùng trong bản lưu.")]
            public string[] sections = new string[0];
            [Tooltip("Ảnh chia mảng: kênh đỏ của mỗi điểm = số thứ tự trong danh sách trên.")]
            public Texture2D sectionMap;

            [NonSerialized] private Color32[] sectionPixels;

            /// <summary>Số thứ tự mảng của từng điểm ảnh trong sectionMap, từ dưới lên.</summary>
            public Color32[] SectionPixels
            {
                get
                {
                    if (sectionPixels == null || sectionPixels.Length == 0) sectionPixels = sectionMap.GetPixels32();
                    return sectionPixels;
                }
            }

            /// <summary>Id mảng chứa vị trí này; null = ngoài khu hoặc khu chưa chia mảng.</summary>
            public string SectionAt(Vector2 position)
            {
                if (sectionMap == null || !area.Contains(position)) return null;
                Vector2 uv = Rect.PointToNormalized(area, position);
                int x = Mathf.Min((int)(uv.x * sectionMap.width), sectionMap.width - 1);
                int y = Mathf.Min((int)(uv.y * sectionMap.height), sectionMap.height - 1);
                int index = SectionPixels[y * sectionMap.width + x].r;
                return index < sections.Length ? sections[index] : null;
            }
        }

        [Tooltip("Scene có các khu này; scene khác (sandbox) không có bản đồ.")]
        public string sceneName = "Base1";
        public Zone[] zones = new Zone[0];

        public Zone FindZone(Vector2 position)
        {
            foreach (Zone zone in zones)
                if (zone.area.Contains(position)) return zone;
            return null;
        }
    }
}
