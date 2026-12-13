using System;
using UnityEngine;

namespace Invasion.Core
{
    /// <summary>
    /// Sự kiện rời rạc dùng chung giữa gameplay, UI và âm thanh.
    /// Giá trị liên tục (máu, oxy, dash) thì UI đọc trực tiếp từ component của Player.
    /// </summary>
    public static class GameEvents
    {
        public static event Action PlayerHit;
        public static event Action PlayerDied;
        public static event Action PlayerRespawned;
        public static event Action<string, Vector2> EnemyKilled; // id loại quái, vị trí (rơi đồ, XP)
        public static event Action<bool> SafeZoneChanged;     // true = vào trạm
        public static event Action<string> CheckpointReached; // id checkpoint
        public static event Action<string> Toast;             // thông báo ngắn trên HUD
        public static event Action<bool> PauseChanged;

        public static void RaisePlayerHit() => PlayerHit?.Invoke();
        public static void RaisePlayerDied() => PlayerDied?.Invoke();
        public static void RaisePlayerRespawned() => PlayerRespawned?.Invoke();
        public static void RaiseEnemyKilled(string id, Vector2 position) => EnemyKilled?.Invoke(id, position);
        public static void RaiseSafeZoneChanged(bool inside) => SafeZoneChanged?.Invoke(inside);
        public static void RaiseCheckpointReached(string id) => CheckpointReached?.Invoke(id);
        public static void RaiseToast(string message) => Toast?.Invoke(message);
        public static void RaisePauseChanged(bool paused) => PauseChanged?.Invoke(paused);

        // Xóa listener cũ khi tắt "Domain Reload" trong Enter Play Mode Options.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            PlayerHit = null;
            PlayerDied = null;
            PlayerRespawned = null;
            EnemyKilled = null;
            SafeZoneChanged = null;
            CheckpointReached = null;
            Toast = null;
            PauseChanged = null;
        }
    }
}
