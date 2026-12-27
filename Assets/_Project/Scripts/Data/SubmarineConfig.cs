using System;
using UnityEngine;

namespace Invasion.Data
{
    // UI-TRAVEL-01: tàu ngầm di chuyển nhanh. Asset Data/SubmarineConfig.asset.
    [CreateAssetMenu(menuName = "Invasion/Submarine Config", fileName = "SubmarineConfig")]
    public class SubmarineConfig : ScriptableObject
    {
        [Serializable]
        public class Destination
        {
            public string title;
            public string subtitle;
            [Tooltip("Id khu trong MapConfig: tới khu này một lần thì mới đi tàu được. Trống = chưa mở (map tương lai).")]
            public string zoneId;
            [Tooltip("Id checkpoint nơi tàu thả người chơi xuống.")]
            public string checkpointId;
            [Tooltip("Đi được ngay từ đầu, không cần khám phá trước (vd khu có trạm).")]
            public bool openFromStart;
        }

        [Tooltip("Cũng là danh sách khu mà tàu vào rước được: không có ở đây (vd trong lâu đài) thì không gọi tàu được.")]
        public Destination[] destinations = new Destination[0];
        [Tooltip("Báo khi gọi tàu ở nơi tàu không vào được.")]
        public string noPickupMessage = "Tàu ngầm không vào được nơi này";

        [Header("Cảnh tàu chạy (giây)")]
        [Min(0f)] public float boardTime = 0.6f;
        [Min(0.1f)] public float liftTime = 1.1f;
        [Min(0.1f)] public float cruiseTime = 1.5f;
        [Min(0.1f)] public float fadeTime = 0.6f;
        [Min(0f)] public float titleTime = 1.1f;

        [Tooltip("Tàu lướt tới chỗ người chơi khi được gọi.")]
        [Min(0.1f)] public float approachTime = 1.4f;

        [Header("Đường tàu chạy (unit)")]
        [Tooltip("Gọi tàu: tàu xuất phát cách người chơi bao xa về bên trái (ngoài màn hình).")]
        public float approachDistance = 18f;
        [Tooltip("Nhấc khỏi bãi bao cao.")]
        public float liftHeight = 0.9f;
        [Tooltip("Quãng phóng tới trước khi màn tối hẳn.")]
        public float cruiseDistance = 16f;

        [Header("Âm thanh")]
        public AudioClip engineSound;
    }
}
