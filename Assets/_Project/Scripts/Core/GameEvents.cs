using System;
using UnityEngine;

namespace Invasion.Core
{
    /// <summary>Loại thông báo ngắn: quyết định màu và biểu tượng trên HUD.</summary>
    public enum ToastKind
    {
        Info,    // thông tin trung tính
        Success, // nhận được gì đó (vật phẩm, oxy, đã lưu)
        Warning  // thao tác thất bại / không làm được
    }

    /// <summary>
    /// Sự kiện rời rạc dùng chung giữa gameplay, UI và âm thanh.
    /// Giá trị liên tục (máu, oxy, dash) thì UI đọc trực tiếp từ component của Player.
    /// </summary>
    public static class GameEvents
    {
        public static event Action PlayerHit;
        public static event Action PlayerDied;
        public static event Action PlayerRespawned;
        public static event Action<string, Vector2> EnemyKilled; // id loại quái, vị trí
        public static event Action<string, string, Vector2> EnemyKilledAt; // id loại quái, khóa chỗ spawn (chống farm XP), vị trí
        public static event Action<bool> SafeZoneChanged;     // true = vào trạm
        public static event Action<string> CheckpointReached; // id checkpoint
        public static event Action<string> Toast;             // thông báo ngắn trên HUD
        public static event Action<string, ToastKind> ToastShown; // như Toast, kèm loại để HUD tô màu
        public static event Action<bool> PauseChanged;
        public static event Action<string, int> ItemPicked;   // id vật phẩm, số lượng (HUD nhặt đồ, SFX-LOOT-01)
        public static event Action<int, Vector2> XpGained;    // lượng XP, vị trí nguồn
        public static event Action<int> LeveledUp;            // cấp mới
        public static event Action<bool> StationChanged;      // true = vừa vào bên trong trạm (UI-BASE-01)

        public static void RaisePlayerHit() => PlayerHit?.Invoke();
        public static void RaisePlayerDied() => PlayerDied?.Invoke();
        public static void RaisePlayerRespawned() => PlayerRespawned?.Invoke();
        public static void RaiseEnemyKilled(string id, Vector2 position, string spawnKey = null)
        {
            EnemyKilled?.Invoke(id, position);
            EnemyKilledAt?.Invoke(id, spawnKey, position);
        }
        public static void RaiseSafeZoneChanged(bool inside) => SafeZoneChanged?.Invoke(inside);
        public static void RaiseCheckpointReached(string id) => CheckpointReached?.Invoke(id);
        public static void RaiseToast(string message, ToastKind kind = ToastKind.Info)
        {
            Toast?.Invoke(message);
            ToastShown?.Invoke(message, kind);
        }
        public static void RaisePauseChanged(bool paused) => PauseChanged?.Invoke(paused);
        public static void RaiseItemPicked(string id, int count) => ItemPicked?.Invoke(id, count);
        public static void RaiseXpGained(int amount, Vector2 position) => XpGained?.Invoke(amount, position);
        public static void RaiseLeveledUp(int level) => LeveledUp?.Invoke(level);
        public static void RaiseStationChanged(bool inside) => StationChanged?.Invoke(inside);

        // Xóa listener cũ khi tắt "Domain Reload" trong Enter Play Mode Options.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            PlayerHit = null;
            PlayerDied = null;
            PlayerRespawned = null;
            EnemyKilled = null;
            EnemyKilledAt = null;
            XpGained = null;
            LeveledUp = null;
            StationChanged = null;
            SafeZoneChanged = null;
            CheckpointReached = null;
            Toast = null;
            ToastShown = null;
            PauseChanged = null;
            ItemPicked = null;
        }
    }
}
