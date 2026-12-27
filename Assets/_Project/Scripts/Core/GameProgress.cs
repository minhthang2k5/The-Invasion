using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Invasion.Core
{
    /// <summary>
    /// Trạng thái tiến độ của phiên chơi hiện tại (dữ liệu sẽ được lưu).
    /// Dùng flag cho mọi thứ "đã xảy ra": "switch_b1_03_a", "boss_b1_shark", "chest_b1_01_a"...
    /// </summary>
    public static class GameProgress
    {
        public static SaveData Data { get; private set; } = new SaveData();

        /// <summary>Sắp ghi bản lưu: nơi nào còn giữ dữ liệu riêng thì chép vào Data.</summary>
        public static event Action Saving;

        public static bool HasFlag(string id) => !string.IsNullOrEmpty(id) && Data.flags.Contains(id);

        public static void SetFlag(string id)
        {
            if (string.IsNullOrEmpty(id) || Data.flags.Contains(id)) return;
            Data.flags.Add(id);
        }

        public static void NewGame()
        {
            Data = new SaveData();
            SaveSystem.Delete();
        }

        /// <summary>Đọc bản lưu vào bộ nhớ. Trả false nếu không có/không đọc được.</summary>
        public static bool LoadFromDisk()
        {
            if (!SaveSystem.TryLoad(out var data)) return false;
            Data = data;
            return true;
        }

        public static bool SaveToDisk()
        {
            Saving?.Invoke();
            Data.sceneName = SceneManager.GetActiveScene().name;
            return SaveSystem.Save(Data);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Data = new SaveData();
            Saving = null;
        }
    }
}
