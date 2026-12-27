using System.Collections.Generic;
using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using Invasion.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    // UI-MAP-01: bản đồ khu hiện tại. M mở/đóng, Esc cũng đóng; mở thì game tạm dừng.
    // Hiện cả khu, phần chưa khám phá là mảng đen; chỉ ghi trạm, điểm hồi oxy và vị trí nhân vật.
    public class MapScreen : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text subtitle;
        [Tooltip("Khung chứa bản đồ, tự co theo tỉ lệ của khu.")]
        [SerializeField] private RectTransform frame;
        [SerializeField] private Image picture;
        [SerializeField] private RawImage fog;
        [SerializeField] private RectTransform icons;
        [SerializeField] private Image iconTemplate;
        [SerializeField] private Sprite stationIcon;
        [SerializeField] private Sprite oxygenIcon;
        [SerializeField] private RectTransform player;
        [SerializeField] private RectTransform playerArrow;
        [Tooltip("Kích thước lớn nhất của bản đồ trên màn hình 1920x1080.")]
        [SerializeField] private Vector2 maxSize = new Vector2(1720f, 790f);
        [SerializeField] private Color fogColor = new Color(0.008f, 0.012f, 0.024f);

        private readonly List<Image> spawned = new List<Image>();
        private PlayerInputReader input;
        private PlayerHealth health;
        private PlayerMapExplorer explorer;
        private Texture2D fogTexture;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            root.SetActive(false);
            iconTemplate.gameObject.SetActive(false);
        }

        private void Start()
        {
            explorer = FindAnyObjectByType<PlayerMapExplorer>();
            if (explorer == null) return;
            input = explorer.GetComponent<PlayerInputReader>();
            health = explorer.GetComponent<PlayerHealth>();
        }

        private void OnEnable() => GameEvents.PauseChanged += OnPauseChanged;
        private void OnDisable() => GameEvents.PauseChanged -= OnPauseChanged;

        private void OnDestroy()
        {
            if (fogTexture != null) Destroy(fogTexture);
        }

        private void Update()
        {
            if (input != null && input.MapPressed)
            {
                if (IsOpen) Close();
                else Open();
            }
            if (IsOpen) player.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f));
        }

        public void Open()
        {
            var gm = GameManager.Instance;
            // timeScale 0 mà chưa tạm dừng = đang chuyển khu hoặc ra vào trạm.
            if (IsOpen || explorer == null || gm == null || gm.IsPaused || Time.timeScale == 0f) return;
            if (health != null && health.IsDead) return;
            if (explorer.CurrentZone == null)
            {
                GameEvents.RaiseToast("Nơi này chưa có bản đồ", ToastKind.Warning);
                return;
            }
            IsOpen = true;
            root.SetActive(true);
            Show(explorer.CurrentZone);
            gm.SetPaused(true, showPauseMenu: false);
        }

        public void Close()
        {
            if (!IsOpen) return;
            if (GameManager.Instance != null) GameManager.Instance.SetPaused(false); // → OnPauseChanged(false) ẩn màn
            else Hide();
        }

        private void OnPauseChanged(bool paused)
        {
            if (!paused) Hide();
        }

        private void Hide()
        {
            IsOpen = false;
            root.SetActive(false);
        }

        private void Show(MapConfig.Zone zone)
        {
            title.text = zone.title;
            subtitle.text = zone.subtitle;
            picture.sprite = zone.picture;
            var shape = new Vector2(zone.area.width, zone.area.height * zone.heightScale);
            frame.sizeDelta = shape * Mathf.Min(maxSize.x / shape.x, maxSize.y / shape.y);

            DrawFog(explorer.GetExplored(zone));
            foreach (Image icon in spawned) Destroy(icon.gameObject);
            spawned.Clear();
            foreach (var station in FindObjectsByType<SafeZone>()) AddIcon(zone, station.transform.position, stationIcon);
            foreach (var oxygen in FindObjectsByType<OxygenPoint>()) AddIcon(zone, oxygen.transform.position, oxygenIcon);

            PlaceAt(player, zone, explorer.MapPosition);
            Vector2 heading = explorer.Heading;
            playerArrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg - 90f);
        }

        // Trạm, điểm oxy ở phần chưa khám phá thì chưa hiện.
        private void AddIcon(MapConfig.Zone zone, Vector2 position, Sprite sprite)
        {
            if (!zone.area.Contains(position) || !explorer.IsExplored(zone, position)) return;
            Image icon = Instantiate(iconTemplate, icons);
            icon.sprite = sprite;
            icon.gameObject.SetActive(true);
            PlaceAt(icon.rectTransform, zone, position);
            spawned.Add(icon);
        }

        private static void PlaceAt(RectTransform rect, MapConfig.Zone zone, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = Rect.PointToNormalized(zone.area, position);
            rect.anchoredPosition = Vector2.zero;
        }

        // Mỗi ô một điểm ảnh, làm mờ với các ô bên cạnh để mép vùng đen mềm.
        private void DrawFog(PlayerMapExplorer.Explored map)
        {
            if (fogTexture == null || fogTexture.width != map.columns || fogTexture.height != map.rows)
            {
                if (fogTexture != null) Destroy(fogTexture);
                fogTexture = new Texture2D(map.columns, map.rows, TextureFormat.RGBA32, false)
                    { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            }
            var pixels = new Color[map.columns * map.rows];
            for (int y = 0; y < map.rows; y++)
                for (int x = 0; x < map.columns; x++)
                {
                    int seen = 0, total = 0;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= map.columns || ny >= map.rows) continue;
                            total++;
                            if (map.Get(nx, ny)) seen++;
                        }
                    Color color = fogColor;
                    color.a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.75f, seen / (float)total));
                    pixels[y * map.columns + x] = color;
                }
            fogTexture.SetPixels(pixels);
            fogTexture.Apply();
            fog.texture = fogTexture;
            // Lưới làm tròn lên nên có thể rộng hơn khu một chút.
            float cell = explorer.Config.cellSize;
            fog.uvRect = new Rect(0f, 0f, map.zone.area.width / (map.columns * cell), map.zone.area.height / (map.rows * cell));
        }
    }
}
