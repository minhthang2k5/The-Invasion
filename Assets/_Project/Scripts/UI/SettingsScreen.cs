using System;
using Invasion.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>
    /// UI-SET-01 (GDD 9.2): màn cài đặt dùng chung cho menu chính và menu tạm dừng.
    /// Âm lượng Tổng / Nhạc / Hiệu ứng / Lồng tiếng, cỡ chữ Thường / Lớn, rung màn hình.
    /// Kéo là nghe đổi ngay; đóng màn thì ghi xuống máy.
    /// </summary>
    public class SettingsScreen : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Slider voiceSlider;
        [SerializeField] private TMP_Text masterValue;
        [SerializeField] private TMP_Text musicValue;
        [SerializeField] private TMP_Text sfxValue;
        [SerializeField] private TMP_Text voiceValue;
        [SerializeField] private Button textSizeButton;
        [SerializeField] private TMP_Text textSizeLabel;
        [SerializeField] private Button shakeButton;
        [SerializeField] private TMP_Text shakeLabel;
        [SerializeField] private Button defaultsButton;
        [SerializeField] private Button backButton;

        private bool refreshing;

        /// <summary>Màn vừa đóng (menu cha hiện lại).</summary>
        public event Action Closed;

        public bool IsOpen => root.activeSelf;

        private void Awake()
        {
            root.SetActive(false);
            Bind(masterSlider, v => Settings.Data.master = v);
            Bind(musicSlider, v => Settings.Data.music = v);
            Bind(sfxSlider, v => Settings.Data.sfx = v);
            Bind(voiceSlider, v => Settings.Data.voice = v);
            textSizeButton.onClick.AddListener(() =>
            {
                Settings.Data.textSize = Settings.Data.textSize == TextSize.Normal ? TextSize.Large : TextSize.Normal;
                Changed();
            });
            shakeButton.onClick.AddListener(() =>
            {
                Settings.Data.cameraShake = !Settings.Data.cameraShake;
                Changed();
            });
            defaultsButton.onClick.AddListener(() =>
            {
                Settings.ResetToDefaults();
                Refresh();
            });
            backButton.onClick.AddListener(Close);
        }

        public void Open()
        {
            root.SetActive(true);
            Refresh();
            UIHelpers.Select(masterSlider);
        }

        public void Close()
        {
            if (!IsOpen) return;
            Settings.Save();
            root.SetActive(false);
            Closed?.Invoke();
        }

        private void Bind(Slider slider, Action<float> set)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.onValueChanged.AddListener(v =>
            {
                if (refreshing) return;
                set(v);
                Changed();
            });
        }

        private void Changed()
        {
            Settings.Apply();
            Refresh();
        }

        private void Refresh()
        {
            refreshing = true;
            var d = Settings.Data;
            masterSlider.value = d.master;
            musicSlider.value = d.music;
            sfxSlider.value = d.sfx;
            voiceSlider.value = d.voice;
            refreshing = false;
            masterValue.text = Percent(d.master);
            musicValue.text = Percent(d.music);
            sfxValue.text = Percent(d.sfx);
            voiceValue.text = Percent(d.voice);
            textSizeLabel.text = d.textSize == TextSize.Large ? "Lớn" : "Thường";
            shakeLabel.text = d.cameraShake ? "Bật" : "Tắt";
        }

        private static string Percent(float v) => $"{Mathf.RoundToInt(v * 100f)}%";
    }
}
