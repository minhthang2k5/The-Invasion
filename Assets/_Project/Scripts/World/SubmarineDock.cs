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
    // UI-TRAVEL-01: tàu ngầm đậu ở bãi đáp cạnh trạm. Bấm E mở màn chọn khu (TravelScreen), chọn xong tàu nhấc lên,
    // phóng đi, màn tối rồi người chơi xuất hiện ở checkpoint của khu đó. Trong lúc chạy game đứng yên (timeScale = 0).
    public class SubmarineDock : InteractableBase
    {
        [SerializeField] private SubmarineConfig config;
        [SerializeField] private TravelScreen screenPrefab;
        [SerializeField] private TMP_FontAsset font;
        [Tooltip("Thân tàu, di chuyển khi khởi hành.")]
        [SerializeField] private Transform submarine;
        [Tooltip("Lửa đẩy và đèn pha, chỉ sáng khi tàu chạy.")]
        [SerializeField] private SpriteRenderer engineGlow;
        [SerializeField] private AudioSource sfx;

        private TravelScreen screen;
        private ScreenFader fader;
        private bool travelling;

        public SubmarineConfig Config => config;
        public override string Prompt => "[E] Lên tàu ngầm";
        public override bool IsAvailable => !travelling;

        private void Awake() => SetGlow(0f);

        public override void Interact(PlayerInteractor player)
        {
            if (travelling) return;
            if (screen == null)
            {
                screen = FindAnyObjectByType<TravelScreen>();
                if (screen == null) screen = Instantiate(screenPrefab);
            }
            screen.Open(this, player);
        }

        /// <summary>Khu đã tới ít nhất một lần (theo bản đồ đã mở).</summary>
        public bool IsUnlocked(SubmarineConfig.Destination destination)
        {
            if (string.IsNullOrEmpty(destination.zoneId)) return false;
            foreach (MapExplored map in GameProgress.Data.maps)
                if (map.zone == destination.zoneId) return map.sections.Count > 0;
            return false;
        }

        public void Travel(SubmarineConfig.Destination destination, PlayerInteractor player)
        {
            if (travelling || !IsUnlocked(destination)) return;
            Checkpoint arrival = null;
            foreach (var checkpoint in FindObjectsByType<Checkpoint>())
                if (checkpoint.Id == destination.checkpointId) arrival = checkpoint;
            if (arrival == null)
            {
                Debug.LogWarning($"[SubmarineDock] Không có checkpoint '{destination.checkpointId}' trong scene.");
                GameEvents.RaiseToast("Tàu chưa đi được tới khu này", ToastKind.Warning);
                return;
            }
            StartCoroutine(Run(destination, arrival, player.GetComponent<PlayerMovement>()));
        }

        private IEnumerator Run(SubmarineConfig.Destination destination, Checkpoint arrival, PlayerMovement movement)
        {
            travelling = true;
            float timeScale = Time.timeScale;
            Time.timeScale = 0f;
            if (fader == null) fader = ScreenFader.Create(font);
            fader.SetTitle(destination.title, destination.subtitle);
            Vector3 parked = submarine.localPosition;

            // Người chơi vào trong tàu.
            List<Renderer> hidden = HidePlayer(movement);
            if (sfx != null && config.engineSound != null) sfx.PlayOneShot(config.engineSound, Settings.Volume(AudioChannel.Sfx));
            for (float t = 0f; t < config.boardTime; t += Time.unscaledDeltaTime)
            {
                SetGlow(t / config.boardTime);
                yield return null;
            }

            for (float t = 0f; t < config.liftTime; t += Time.unscaledDeltaTime)
            {
                float u = Mathf.SmoothStep(0f, 1f, t / config.liftTime);
                submarine.localPosition = parked + Vector3.up * (config.liftHeight * u);
                SetGlow(0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 30f));
                yield return null;
            }

            // Phóng đi, màn tối dần ở đoạn cuối.
            Coroutine fade = null;
            for (float t = 0f; t < config.cruiseTime; t += Time.unscaledDeltaTime)
            {
                float u = t / config.cruiseTime;
                submarine.localPosition = parked + new Vector3(config.cruiseDistance * u * u, config.liftHeight, 0f);
                SetGlow(0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 30f));
                if (fade == null && t >= config.cruiseTime - config.fadeTime) fade = StartCoroutine(fader.Fade(1f, config.fadeTime));
                yield return null;
            }
            if (fade != null) yield return fade;
            else yield return fader.Fade(1f, config.fadeTime);

            // Màn đã tối: đổi chỗ, trả tàu về bãi.
            movement.Teleport(arrival.RespawnPosition);
            var follow = FindAnyObjectByType<CameraFollow>();
            if (follow != null) follow.Snap();
            arrival.Activate();
            submarine.localPosition = parked;
            SetGlow(0f);
            foreach (Renderer part in hidden) if (part != null) part.forceRenderingOff = false;

            yield return fader.Hold(config.titleTime);
            Time.timeScale = timeScale;
            travelling = false;
            yield return fader.Fade(0f, config.fadeTime);
        }

        // forceRenderingOff không đụng tới enabled, nên không giẫm lên hoạt ảnh của người chơi.
        private static List<Renderer> HidePlayer(PlayerMovement movement)
        {
            var hidden = new List<Renderer>();
            foreach (Renderer part in movement.GetComponentsInChildren<Renderer>())
            {
                if (part.forceRenderingOff) continue;
                part.forceRenderingOff = true;
                hidden.Add(part);
            }
            return hidden;
        }

        private void SetGlow(float alpha)
        {
            if (engineGlow != null) engineGlow.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
        }
    }
}
