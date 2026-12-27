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
        }

        [Tooltip("Scene có các khu này; scene khác (sandbox) không có bản đồ.")]
        public string sceneName = "Base1";
        public Zone[] zones = new Zone[0];

        [Header("Khám phá")]
        [Tooltip("Người chơi thấy xa bao nhiêu (unit): phần này sáng lên trên bản đồ.")]
        [Min(1f)] public float revealRadius = 7f;
        [Tooltip("Vách đá hiện dày bao nhiêu (unit) khi nhìn thấy.")]
        [Min(0f)] public float wallDepth = 1.5f;
        [Tooltip("Cạnh một ô ghi nhớ (unit). Đổi số này thì phần đã khám phá trong bản lưu cũ bị xóa.")]
        [Min(0.5f)] public float cellSize = 1f;

        public Zone FindZone(Vector2 position)
        {
            foreach (Zone zone in zones)
                if (zone.area.Contains(position)) return zone;
            return null;
        }
    }
}
