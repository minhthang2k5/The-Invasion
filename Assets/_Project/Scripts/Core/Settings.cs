using System;
using UnityEngine;

namespace Invasion.Core
{
    /// <summary>Kênh âm lượng. Mỗi nguồn âm thanh thuộc một kênh (AudioChannelVolume).</summary>
    public enum AudioChannel
    {
        Music,
        Sfx,
        Voice
    }

    public enum TextSize
    {
        Normal,
        Large
    }

    /// <summary>Giá trị cài đặt người chơi chọn (không phải số cân bằng game).</summary>
    [Serializable]
    public class SettingsData
    {
        public int version = 1;
        [Range(0f, 1f)] public float master = 1f;
        [Range(0f, 1f)] public float music = 0.8f;
        [Range(0f, 1f)] public float sfx = 1f;
        [Range(0f, 1f)] public float voice = 1f;
        public TextSize textSize = TextSize.Normal;
        public bool cameraShake = true;
    }

    /// <summary>
    /// UI-SET-01 (GDD 9.2, 11): cài đặt dùng chung cho menu chính và menu tạm dừng, lưu bằng PlayerPrefs (JSON),
    /// tách khỏi bản lưu tiến độ (chơi mới không xóa cài đặt).
    /// Đổi giá trị → áp ngay (Changed); Save() ghi xuống máy.
    /// </summary>
    public static class Settings
    {
        private const string PrefsKey = "invasion.settings";
        /// <summary>Hệ số cỡ chữ khi chọn "Lớn".</summary>
        public const float LargeTextScale = 1.2f;

        private static SettingsData data;

        public static event Action Changed;

        public static SettingsData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static float TextScale => Data.textSize == TextSize.Large ? LargeTextScale : 1f;
        public static bool CameraShake => Data.cameraShake;

        /// <summary>
        /// Âm lượng của kênh. Âm lượng tổng đã áp qua AudioListener.volume nên không nhân ở đây.
        /// Âm thanh phát rời (PlayClipAtPoint) truyền số này làm volume.
        /// </summary>
        public static float Volume(AudioChannel channel)
        {
            switch (channel)
            {
                case AudioChannel.Music: return Data.music;
                case AudioChannel.Voice: return Data.voice;
                default: return Data.sfx;
            }
        }

        /// <summary>Gọi sau khi sửa Data: áp ngay cho âm thanh và giao diện.</summary>
        public static void Apply()
        {
            AudioListener.volume = Mathf.Clamp01(Data.master);
            Changed?.Invoke();
        }

        public static void Save()
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        public static void ResetToDefaults()
        {
            data = new SettingsData();
            Apply();
        }

        private static void Load()
        {
            data = null;
            string json = PlayerPrefs.GetString(PrefsKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    data = JsonUtility.FromJson<SettingsData>(json);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[Settings] Cài đặt hỏng, dùng mặc định: {e.Message}");
                }
            }
            if (data == null) data = new SettingsData();
        }

        // Áp âm lượng tổng ngay khi game chạy (trước scene đầu tiên).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            Changed = null;
            Load();
            AudioListener.volume = Mathf.Clamp01(data.master);
        }
    }
}
