using System.Collections;
using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using Invasion.UI;
using TMPro;
using UnityEngine;
using CameraFollow = Invasion.CameraSystem.CameraFollow2D;

namespace Invasion.World
{
    /// <summary>
    /// UI-BASE-01: bên trong trạm – một căn phòng khô có NPC, hòm đồ (StorageLocker), máy nâng cấp (UpgradeBench) và cửa ra.
    /// Dùng chung cho mọi trạm: StationDoor tự sinh prefab này ở StationConfig.interiorOrigin (xa khu chơi) lần đầu
    /// người chơi bấm E, nên không cần đặt sẵn vào scene. Vào trạm: màn tối → dịch người chơi vào, chuyển sang
    /// đi bộ, máy quay khóa trong phòng; ra: ngược lại, trở về đúng cửa đã vào.
    /// Kho đồ (Storage) dùng chung mọi trạm, lưu ở GameProgress.Data.storage.
    /// </summary>
    public class StationInterior : MonoBehaviour
    {
        [SerializeField] private StationConfig config;
        [SerializeField] private ItemDatabase database;
        [SerializeField] private TMP_FontAsset font;
        [Tooltip("Chỗ người chơi đứng khi vừa vào (cạnh cửa trong).")]
        [SerializeField] private Transform entryPoint;
        [Tooltip("Khung máy quay, tọa độ so với gốc phòng.")]
        [SerializeField] private Rect cameraRoom = new Rect(0f, 0f, 30f, 9f);
        [SerializeField] private AudioSource sfx;

        private static StationInterior instance;
        private ItemContainer storage;
        private ScreenFader fader;
        private bool busy;
        private Vector2 returnPosition;
        private PlayerMovement movement;
        private PlayerWalkMode walk;
        private PlayerOxygen oxygen;
        private PlayerHealth health;
        private PlayerEquipment equipment;
        private PlayerProgression progression;
        private MarineSnow[] hiddenSnow;

        /// <summary>Người chơi đang ở bên trong trạm.</summary>
        public static bool PlayerInside { get; private set; }
        public static StationInterior Current => instance;
        public ItemContainer Storage => storage;
        public StationConfig Config => config;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            PlayerInside = false;
        }

        /// <summary>Lấy phòng trạm trong scene, chưa có thì sinh từ prefab.</summary>
        public static StationInterior GetOrCreate(StationInterior prefab)
        {
            if (instance != null && instance.IsValid) return instance;
            instance = null;
            // Phòng đặt sẵn trong scene chỉ dùng khi đã cấu hình đủ (bỏ qua object dựng dở).
            foreach (var found in FindObjectsByType<StationInterior>())
                if (found.IsValid) { instance = found; return instance; }
            if (prefab == null) return null;
            Vector2 origin = prefab.config != null ? prefab.config.interiorOrigin : new Vector2(0f, -400f);
            instance = Instantiate(prefab, origin, Quaternion.identity);
            instance.name = prefab.name;
            return instance;
        }

        private void Awake()
        {
            if (instance == null && IsValid) instance = this;
            int slots = config != null ? config.storageSlots : 100;
            storage = new ItemContainer(slots, database, () => GameProgress.Data.storage, "StationStorage");
        }

        private void Start() => storage.LoadFromProgress();

        private void OnEnable() => GameEvents.PlayerRespawned += OnRespawned;

        private void OnDisable() => GameEvents.PlayerRespawned -= OnRespawned;

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            if (PlayerInside) PlayerInside = false;
        }

        private bool IsValid => config != null && entryPoint != null;

        private Rect WorldRoom => new Rect(cameraRoom.position + (Vector2)transform.position, cameraRoom.size);

        // ------------------------------------------------------------ vào / ra

        public void Enter(PlayerInteractor player, Vector2 exitPosition, string title, string subtitle)
        {
            if (busy || PlayerInside || player == null) return;
            Bind(player);
            if (walk == null)
            {
                Debug.LogWarning("[StationInterior] Player chưa có PlayerWalkMode – chạy menu Invasion/B/7.");
                return;
            }
            returnPosition = exitPosition;
            StartCoroutine(EnterRoutine(title, subtitle));
        }

        public void Exit()
        {
            if (busy || !PlayerInside) return;
            StartCoroutine(ExitRoutine());
        }

        private void Bind(PlayerInteractor player)
        {
            movement = player.GetComponent<PlayerMovement>();
            walk = player.GetComponent<PlayerWalkMode>();
            oxygen = player.GetComponent<PlayerOxygen>();
            health = player.GetComponent<PlayerHealth>();
            equipment = player.GetComponent<PlayerEquipment>();
            progression = player.GetComponent<PlayerProgression>();
        }

        private IEnumerator EnterRoutine(string title, string subtitle)
        {
            busy = true;
            float timeScale = Time.timeScale;
            Time.timeScale = 0f;
            PlaySound(config != null ? config.doorSound : null);
            EnsureFader();
            fader.SetTitle(title, subtitle);
            yield return fader.Fade(1f, FadeTime);

            // Màn đã tối: tính như đang ở vùng an toàn suốt lúc ở trong (oxy không giảm, không nháy HUD).
            if (oxygen != null) oxygen.EnterSafeZone();
            movement.Teleport(entryPoint != null ? (Vector2)entryPoint.position : (Vector2)transform.position);
            walk.Enter();
            SetInside(true);
            if (oxygen != null) oxygen.Refill();
            if (health != null && config != null && config.healOnEnter) health.Heal(health.Max);

            yield return fader.Hold(config != null ? config.holdTime : 0.35f);
            Time.timeScale = timeScale;
            yield return fader.Fade(0f, FadeTime);
            busy = false;
        }

        private IEnumerator ExitRoutine()
        {
            busy = true;
            float timeScale = Time.timeScale;
            Time.timeScale = 0f;
            PlaySound(config != null ? config.doorSound : null);
            EnsureFader();
            fader.SetTitle(null, null);
            yield return fader.Fade(1f, FadeTime);

            walk.Exit();
            movement.Teleport(returnPosition);
            SetInside(false);
            GameProgress.SaveToDisk(); // nâng cấp, kho đồ vừa đổi phải được ghi lại

            yield return fader.Hold(0.15f);
            Time.timeScale = timeScale;
            // Chờ vài bước vật lý để trigger vùng an toàn ngoài cửa kịp nhận người chơi rồi mới bỏ phần "an toàn" của trạm.
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            if (oxygen != null) oxygen.ExitSafeZone();
            yield return fader.Fade(0f, FadeTime);
            busy = false;
        }

        private void SetInside(bool inside)
        {
            PlayerInside = inside;
            if (equipment != null)
            {
                equipment.InStation = inside;
                equipment.Storage = inside ? storage : null;
                equipment.Refresh();
            }
            if (progression != null) progression.InStation = inside;

            var follow = FindAnyObjectByType<CameraFollow>();
            if (follow != null)
            {
                follow.SetOverrideRoom(inside ? WorldRoom : (Rect?)null);
                follow.Snap();
            }
            HideOutdoorEffects(inside);
            GameEvents.RaiseStationChanged(inside);
        }

        // Tuyết biển bám theo máy quay: tắt khi ở trong phòng khô.
        private void HideOutdoorEffects(bool inside)
        {
            if (inside)
            {
                hiddenSnow = FindObjectsByType<MarineSnow>();
                foreach (var snow in hiddenSnow) snow.gameObject.SetActive(false);
            }
            else if (hiddenSnow != null)
            {
                foreach (var snow in hiddenSnow) if (snow != null) snow.gameObject.SetActive(true);
                hiddenSnow = null;
            }
        }

        // Hồi sinh (debug) khi đang trong trạm: trở lại bơi ở chỗ hồi sinh, không cần màn tối.
        private void OnRespawned()
        {
            if (!PlayerInside || walk == null) return;
            StopAllCoroutines();
            walk.Exit();
            SetInside(false);
            if (oxygen != null) oxygen.ExitSafeZone();
            if (fader != null) StartCoroutine(fader.Fade(0f, 0.01f));
            busy = false;
        }

        private float FadeTime => config != null ? config.fadeTime : 0.45f;

        private void EnsureFader()
        {
            if (fader == null) fader = ScreenFader.Create(font);
        }

        public void PlaySound(AudioClip clip)
        {
            if (clip == null) return;
            if (sfx != null)
            {
                sfx.PlayOneShot(clip, Settings.Volume(AudioChannel.Sfx));
                return;
            }
            var cam = Camera.main;
            if (cam != null) AudioSource.PlayClipAtPoint(clip, cam.transform.position, Settings.Volume(AudioChannel.Sfx));
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.8f);
            Rect r = WorldRoom;
            Gizmos.DrawWireCube(r.center, r.size);
        }
#endif
    }
}
