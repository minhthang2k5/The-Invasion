using System.Collections.Generic;
using Invasion.Core;
using Invasion.Data;
using Invasion.UI;
using Invasion.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Invasion.Player
{
    // UI-MAP-01: ghi nhớ người chơi đang ở khu nào và đã tới những mảng nào của khu.
    // Vừa bước vào một mảng là cả mảng đó sáng lên trên bản đồ, mảng chưa tới vẫn đen.
    public class PlayerMapExplorer : MonoBehaviour
    {
        [SerializeField] private MapConfig config;
        [Tooltip("Màn hình bản đồ, tự sinh khi scene chưa có.")]
        [SerializeField] private MapScreen screenPrefab;

        private Rigidbody2D body;
        private bool hasMap;

        /// <summary>Khu đang đứng; null = nơi này không có bản đồ.</summary>
        public MapConfig.Zone CurrentZone { get; private set; }
        /// <summary>Vị trí trên bản đồ. Đang ở trong trạm thì là chỗ cửa trạm.</summary>
        public Vector2 MapPosition { get; private set; }
        /// <summary>Hướng bơi gần nhất, để xoay mũi tên.</summary>
        public Vector2 Heading { get; private set; } = Vector2.right;

        private void Awake() => body = GetComponent<Rigidbody2D>();

        private void Start()
        {
            hasMap = config != null && SceneManager.GetActiveScene().name == config.sceneName;
            if (screenPrefab != null && FindAnyObjectByType<MapScreen>() == null)
                Instantiate(screenPrefab).name = screenPrefab.name;
        }

        private void Update()
        {
            if (!hasMap || Time.timeScale == 0f || StationInterior.PlayerInside) return;
            Vector2 at = transform.position;
            MapConfig.Zone zone = config.FindZone(at);
            if (zone == null) return; // khe giữa hai khu: giữ bản đồ của khu vừa ở
            CurrentZone = zone;
            MapPosition = at;
            if (body != null && body.linearVelocity.sqrMagnitude > 0.25f) Heading = body.linearVelocity.normalized;

            // Ghi thẳng vào GameProgress, lưu xuống đĩa cùng lúc với checkpoint.
            string section = zone.SectionAt(at);
            if (section != null && !IsOpened(zone, section)) Opened(zone).Add(section);
        }

        public bool IsOpened(MapConfig.Zone zone, string section) => Opened(zone).Contains(section);

        private static List<string> Opened(MapConfig.Zone zone)
        {
            List<MapExplored> maps = GameProgress.Data.maps;
            foreach (MapExplored map in maps)
                if (map.zone == zone.id) return map.sections;
            var added = new MapExplored { zone = zone.id };
            maps.Add(added);
            return added.sections;
        }
    }
}
