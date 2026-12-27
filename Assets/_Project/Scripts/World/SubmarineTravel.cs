using System.Collections;
using System.Collections.Generic;
using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using Invasion.UI;
using TMPro;
using UnityEngine;
using CameraFollow = Invasion.CameraSystem.CameraFollow2D;

namespace Invasion.World
{
    // UI-TRAVEL-01: di chuyển nhanh bằng tàu ngầm, gắn trên Player. Đi từ bãi đáp (SubmarineDock) hoặc gọi tàu tới rước
    // tại chỗ (tab Tàu ngầm trong hành trang). Trong cảnh tàu chạy game đứng yên (timeScale = 0).
    public class SubmarineTravel : MonoBehaviour
    {
        public enum State { Ready, Here, Locked, Future }

        [SerializeField] private SubmarineConfig config;
        [SerializeField] private Submarine submarinePrefab;
        [SerializeField] private TMP_FontAsset font;

        private PlayerMovement movement;
        private PlayerMapExplorer explorer;
        private ScreenFader fader;

        public SubmarineConfig Config => config;
        public bool IsTravelling { get; private set; }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            explorer = GetComponent<PlayerMapExplorer>();
        }

        public State StateOf(SubmarineConfig.Destination destination)
        {
            if (string.IsNullOrEmpty(destination.zoneId)) return State.Future;
            if (explorer.CurrentZone != null && explorer.CurrentZone.id == destination.zoneId) return State.Here;
            if (destination.openFromStart) return State.Ready;
            foreach (MapExplored map in GameProgress.Data.maps)
                if (map.zone == destination.zoneId && map.sections.Count > 0) return State.Ready;
            return State.Locked;
        }

        /// <summary>Lý do không gọi tàu tới đây được; null = gọi được. Tàu chỉ vào được những khu có trong danh sách nơi đến.</summary>
        public string PickupProblem()
        {
            if (StationInterior.PlayerInside) return "Ra khỏi trạm rồi hãy gọi tàu";
            if (explorer.CurrentZone != null)
                foreach (SubmarineConfig.Destination destination in config.destinations)
                    if (destination.zoneId == explorer.CurrentZone.id) return null;
            return config.noPickupMessage;
        }

        /// <summary>Báo lý do khi chọn nơi chưa đi được. Trả true nếu đi được.</summary>
        public bool CheckDestination(SubmarineConfig.Destination destination)
        {
            string problem = StateOf(destination) switch
            {
                State.Future => "Vùng biển này chưa mở",
                State.Here => $"Bạn đang ở {destination.title}",
                State.Locked => $"Bơi tới {destination.title} một lần rồi mới đi tàu được",
                _ => null,
            };
            if (problem != null) GameEvents.RaiseToast(problem, ToastKind.Warning);
            return problem == null;
        }

        /// <summary>Đi từ bãi đáp bằng chính con tàu đang đậu, tàu trở về chỗ cũ sau khi màn tối.</summary>
        public void DepartFromDock(SubmarineConfig.Destination destination, Submarine parked)
        {
            if (TryBegin(destination, out Checkpoint arrival)) StartCoroutine(DockRoutine(destination, arrival, parked));
        }

        /// <summary>Gọi tàu tới rước ngay tại chỗ.</summary>
        public void CallPickup(SubmarineConfig.Destination destination)
        {
            string problem = PickupProblem();
            if (problem != null)
            {
                GameEvents.RaiseToast(problem, ToastKind.Warning);
                return;
            }
            if (TryBegin(destination, out Checkpoint arrival)) StartCoroutine(PickupRoutine(destination, arrival));
        }

        private bool TryBegin(SubmarineConfig.Destination destination, out Checkpoint arrival)
        {
            arrival = null;
            if (IsTravelling || Time.timeScale == 0f || !CheckDestination(destination)) return false;
            foreach (var checkpoint in FindObjectsByType<Checkpoint>())
                if (checkpoint.Id == destination.checkpointId) arrival = checkpoint;
            if (arrival != null) return true;
            Debug.LogWarning($"[SubmarineTravel] Không có checkpoint '{destination.checkpointId}' trong scene.");
            GameEvents.RaiseToast("Tàu chưa đi được tới khu này", ToastKind.Warning);
            return false;
        }

        private IEnumerator DockRoutine(SubmarineConfig.Destination destination, Checkpoint arrival, Submarine ship)
        {
            float timeScale = Begin(destination);
            Vector3 parked = ship.transform.position;
            ship.PlayEngine(config.engineSound);
            List<Renderer> hidden = HidePlayer();
            yield return Move(ship, parked, parked, config.boardTime);
            Vector3 lifted = parked + Vector3.up * config.liftHeight;
            yield return Move(ship, parked, lifted, config.liftTime);
            yield return Cruise(ship, lifted);

            Arrive(arrival, hidden);
            ship.transform.position = parked;
            ship.SetGlow(0f);
            yield return Finish(timeScale);
        }

        private IEnumerator PickupRoutine(SubmarineConfig.Destination destination, Checkpoint arrival)
        {
            float timeScale = Begin(destination);
            // Cửa tàu dừng đúng chỗ người chơi; tàu lướt vào từ ngoài mép trái màn hình.
            Vector3 stop = (Vector2)movement.transform.position - submarinePrefab.DoorOffset;
            Vector3 far = stop + Vector3.left * config.approachDistance;
            Submarine ship = Instantiate(submarinePrefab, far, Quaternion.identity);
            ship.PlayEngine(config.engineSound);
            for (float t = 0f; t < config.approachTime; t += Time.unscaledDeltaTime)
            {
                float left = 1f - t / config.approachTime;
                ship.transform.position = Vector3.Lerp(stop, far, left * left * left); // hãm dần rồi dừng
                ship.Flicker();
                yield return null;
            }
            List<Renderer> hidden = HidePlayer();
            yield return Move(ship, stop, stop, config.boardTime);
            yield return Cruise(ship, stop);

            Arrive(arrival, hidden);
            Destroy(ship.gameObject);
            yield return Finish(timeScale);
        }

        private float Begin(SubmarineConfig.Destination destination)
        {
            IsTravelling = true;
            float timeScale = Time.timeScale;
            Time.timeScale = 0f;
            if (fader == null) fader = ScreenFader.Create(font);
            fader.SetTitle(destination.title, destination.subtitle);
            return timeScale;
        }

        private static IEnumerator Move(Submarine ship, Vector3 from, Vector3 to, float duration)
        {
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                ship.transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration));
                ship.Flicker();
                yield return null;
            }
        }

        // Phóng đi, màn tối dần ở đoạn cuối.
        private IEnumerator Cruise(Submarine ship, Vector3 from)
        {
            Coroutine fade = null;
            for (float t = 0f; t < config.cruiseTime; t += Time.unscaledDeltaTime)
            {
                float u = t / config.cruiseTime;
                ship.transform.position = from + Vector3.right * (config.cruiseDistance * u * u);
                ship.Flicker();
                if (fade == null && t >= config.cruiseTime - config.fadeTime) fade = StartCoroutine(fader.Fade(1f, config.fadeTime));
                yield return null;
            }
            if (fade != null) yield return fade;
            else yield return fader.Fade(1f, config.fadeTime);
        }

        // Màn đã tối: đổi chỗ, máy quay nhảy thẳng tới.
        private void Arrive(Checkpoint arrival, List<Renderer> hidden)
        {
            movement.Teleport(arrival.RespawnPosition);
            var follow = FindAnyObjectByType<CameraFollow>();
            if (follow != null) follow.Snap();
            arrival.Activate();
            foreach (Renderer part in hidden) if (part != null) part.forceRenderingOff = false;
        }

        private IEnumerator Finish(float timeScale)
        {
            yield return fader.Hold(config.titleTime);
            Time.timeScale = timeScale;
            IsTravelling = false;
            yield return fader.Fade(0f, config.fadeTime);
        }

        // forceRenderingOff không đụng tới enabled, nên không giẫm lên hoạt ảnh của người chơi.
        private List<Renderer> HidePlayer()
        {
            var hidden = new List<Renderer>();
            foreach (Renderer part in GetComponentsInChildren<Renderer>())
            {
                if (part.forceRenderingOff) continue;
                part.forceRenderingOff = true;
                hidden.Add(part);
            }
            return hidden;
        }
    }
}
