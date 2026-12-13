using Invasion.Core;
using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // MEC-06: điểm hồi sinh. Người chơi chạm vào → thành checkpoint hiện hành + lưu game.
    // Khi scene bắt đầu, checkpoint có id trùng bản lưu sẽ tự thành checkpoint hiện hành.
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        [Tooltip("Id duy nhất, vd \"b1_station_a\". Dùng để lưu/tải.")]
        [SerializeField] private string id = "checkpoint";
        [Tooltip("Vị trí xuất hiện khi hồi sinh. Để trống = tâm checkpoint.")]
        [SerializeField] private Transform respawnPoint;
        [Tooltip("Checkpoint mặc định khi chơi mới (vd trạm A).")]
        [SerializeField] private bool isStartCheckpoint;

        public static Checkpoint Active { get; private set; }

        public string Id => id;
        public Vector2 RespawnPosition => respawnPoint != null ? respawnPoint.position : transform.position;

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void Start()
        {
            string savedId = GameProgress.Data.checkpointId;
            bool restore = !string.IsNullOrEmpty(savedId) && savedId == id;
            if (restore || (Active == null && string.IsNullOrEmpty(savedId) && isStartCheckpoint))
            {
                Active = this;
                if (restore) MovePlayerHere();
            }
        }

        private void MovePlayerHere()
        {
            var player = FindAnyObjectByType<PlayerMovement>();
            if (player != null) player.Teleport(RespawnPosition);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (PlayerLookup.Get<PlayerHealth>(other) == null) return;
            if (Active == this) return;
            Activate();
        }

        public void Activate()
        {
            Active = this;
            GameProgress.Data.checkpointId = id;
            bool saved = GameProgress.SaveToDisk();
            GameEvents.RaiseCheckpointReached(id);
            if (saved) GameEvents.RaiseToast("Đã lưu checkpoint", ToastKind.Success);
            // TODO (B): phát SFX-CHK-01 + đổi đèn trạm.
        }

        private void OnDestroy()
        {
            if (Active == this) Active = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active = null;
    }
}
