using System.Collections.Generic;
using Invasion.Core;
using UnityEngine;

namespace Invasion.Audio
{
    /// <summary>
    /// UI-SET-01: gắn kênh âm lượng (Nhạc / Hiệu ứng / Lồng tiếng) cho mọi AudioSource trên object này.
    /// Nhớ volume gốc của từng nguồn rồi nhân với Settings.Volume(kênh); cài đặt đổi là áp ngay.
    /// Đọc nguồn ở Start để lấy cả AudioSource do script khác thêm trong Awake (vd PlayerAudio).
    /// </summary>
    public class AudioChannelVolume : MonoBehaviour
    {
        [SerializeField] private AudioChannel channel = AudioChannel.Sfx;
        [Tooltip("Lấy cả AudioSource ở object con.")]
        [SerializeField] private bool includeChildren = true;

        private readonly Dictionary<AudioSource, float> baseVolumes = new Dictionary<AudioSource, float>();

        public AudioChannel Channel => channel;

        private void Start()
        {
            Collect();
            Apply();
        }

        private void OnEnable() => Settings.Changed += Apply;
        private void OnDisable() => Settings.Changed -= Apply;

        /// <summary>Gọi lại nếu thêm AudioSource mới sau Start.</summary>
        public void Collect()
        {
            var sources = includeChildren ? GetComponentsInChildren<AudioSource>(true) : GetComponents<AudioSource>();
            foreach (var s in sources)
                if (!baseVolumes.ContainsKey(s)) baseVolumes[s] = s.volume;
        }

        private void Apply()
        {
            float v = Settings.Volume(channel);
            foreach (var pair in baseVolumes)
                if (pair.Key != null) pair.Key.volume = pair.Value * v;
        }
    }
}
