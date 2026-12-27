using System;
using System.Collections.Generic;
using Invasion.Core;
using Invasion.Data;
using Invasion.UI;
using Invasion.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Invasion.Player
{
    // UI-MAP-01: ghi nhớ người chơi đang ở khu nào và đã thấy những phần nào của khu (phần chưa thấy là mảng đen trên bản đồ).
    // Mỗi khu là một lưới ô. Ô sáng khi nằm trong tầm nhìn và không bị vách đá che, nên hang bên kia vách không tự lộ ra.
    public class PlayerMapExplorer : MonoBehaviour
    {
        [SerializeField] private MapConfig config;
        [Tooltip("Màn hình bản đồ, tự sinh khi scene chưa có.")]
        [SerializeField] private MapScreen screenPrefab;

        /// <summary>Phần đã khám phá của một khu.</summary>
        public class Explored
        {
            public MapConfig.Zone zone;
            public int columns, rows;
            public byte[] bits;

            public bool Get(int x, int y)
            {
                if (x < 0 || y < 0 || x >= columns || y >= rows) return false;
                int i = y * columns + x;
                return (bits[i >> 3] & (1 << (i & 7))) != 0;
            }

            public void Set(int x, int y)
            {
                int i = y * columns + x;
                bits[i >> 3] |= (byte)(1 << (i & 7));
            }
        }

        private readonly Dictionary<string, Explored> maps = new Dictionary<string, Explored>();
        private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
        private Rigidbody2D body;
        private SaveData source;
        private bool hasMap;
        private Vector2Int lastCell;
        private MapConfig.Zone lastZone;

        public MapConfig Config => config;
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

        private void OnEnable() => GameProgress.Saving += WriteToProgress;
        private void OnDisable() => GameProgress.Saving -= WriteToProgress;

        private void Update()
        {
            if (!hasMap || Time.timeScale == 0f || StationInterior.PlayerInside) return;
            Vector2 at = transform.position;
            MapConfig.Zone zone = config.FindZone(at);
            if (zone == null) return; // khe giữa hai khu: giữ bản đồ của khu vừa ở
            CurrentZone = zone;
            MapPosition = at;
            if (body != null && body.linearVelocity.sqrMagnitude > 0.25f) Heading = body.linearVelocity.normalized;

            Explored map = GetExplored(zone);
            Vector2Int cell = CellAt(zone, at);
            if (zone == lastZone && cell == lastCell) return;
            lastZone = zone;
            lastCell = cell;
            Reveal(map, at, cell);
        }

        public Explored GetExplored(MapConfig.Zone zone)
        {
            if (source != GameProgress.Data) // vừa nạp bản lưu hoặc chơi mới
            {
                source = GameProgress.Data;
                maps.Clear();
                lastZone = null;
            }
            if (maps.TryGetValue(zone.id, out Explored map)) return map;

            map = new Explored
            {
                zone = zone,
                columns = Mathf.CeilToInt(zone.area.width / config.cellSize),
                rows = Mathf.CeilToInt(zone.area.height / config.cellSize),
            };
            int size = (map.columns * map.rows + 7) / 8;
            map.bits = ReadBits(zone.id, size) ?? new byte[size];
            maps[zone.id] = map;
            return map;
        }

        public bool IsExplored(MapConfig.Zone zone, Vector2 position)
        {
            Vector2Int cell = CellAt(zone, position);
            return GetExplored(zone).Get(cell.x, cell.y);
        }

        private Vector2Int CellAt(MapConfig.Zone zone, Vector2 position) => new Vector2Int(
            Mathf.FloorToInt((position.x - zone.area.xMin) / config.cellSize),
            Mathf.FloorToInt((position.y - zone.area.yMin) / config.cellSize));

        private void Reveal(Explored map, Vector2 eye, Vector2Int center)
        {
            int reach = Mathf.CeilToInt(config.revealRadius / config.cellSize);
            for (int y = Mathf.Max(0, center.y - reach); y <= Mathf.Min(map.rows - 1, center.y + reach); y++)
                for (int x = Mathf.Max(0, center.x - reach); x <= Mathf.Min(map.columns - 1, center.x + reach); x++)
                {
                    if (map.Get(x, y)) continue;
                    Vector2 target = map.zone.area.min + new Vector2(x + 0.5f, y + 0.5f) * config.cellSize;
                    float distance = Vector2.Distance(eye, target);
                    if (distance <= config.revealRadius && distance - ClearDistance(eye, target) <= config.wallDepth) map.Set(x, y);
                }
        }

        // Khoảng nhìn thông từ mắt tới đích. Chỉ vật đứng yên (vách, đá chắn) mới che, quái và người chơi thì không.
        private float ClearDistance(Vector2 from, Vector2 to)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            float clear = Vector2.Distance(from, to);
            int count = Physics2D.Linecast(from, to, filter, hits);
            for (int i = 0; i < count; i++)
                if (hits[i].collider.attachedRigidbody == null) clear = Mathf.Min(clear, hits[i].distance);
            return clear;
        }

        // ------------------------------------------------------------ bản lưu

        private static byte[] ReadBits(string id, int size)
        {
            MapExplored saved = GameProgress.Data.maps.Find(m => m.zone == id);
            if (saved == null || string.IsNullOrEmpty(saved.cells)) return null;
            try
            {
                byte[] bits = Convert.FromBase64String(saved.cells);
                return bits.Length == size ? bits : null; // khu đã đổi kích thước: khám phá lại
            }
            catch (FormatException)
            {
                return null;
            }
        }

        private void WriteToProgress()
        {
            if (source != GameProgress.Data) return; // chưa ghi nhận gì trên bản lưu này
            foreach (Explored map in maps.Values)
            {
                MapExplored saved = GameProgress.Data.maps.Find(m => m.zone == map.zone.id);
                if (saved == null) GameProgress.Data.maps.Add(saved = new MapExplored { zone = map.zone.id });
                saved.cells = Convert.ToBase64String(map.bits);
            }
        }
    }
}
