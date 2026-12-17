using UnityEngine;

namespace Invasion.Data
{
    // LVL-B1-01: bẫy hơi nóng phun theo nhịp.
    [CreateAssetMenu(menuName = "Invasion/Steam Vent Config", fileName = "SteamVentConfig")]
    public class SteamVentConfig : ScriptableObject
    {
        [Header("Nhịp (giây)")]
        [Tooltip("Nghỉ: người chơi bơi qua trong lúc này.")]
        public float restTime = 1.8f;
        [Tooltip("Báo trước: miệng phun phồng lên, xì bọt.")]
        public float warnTime = 0.8f;
        public float fireTime = 1.2f;
        [Tooltip("Phát lúc bắt đầu phun (có thể để trống).")]
        public AudioClip fireSound;

        [Header("Trúng hơi nóng")]
        public float damage = 12f;
        [Tooltip("Vận tốc bật người chơi ra khỏi luồng hơi (unit/giây).")]
        public float pushSpeed = 14f;
    }
}
