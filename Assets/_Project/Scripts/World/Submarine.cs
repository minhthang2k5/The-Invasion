using Invasion.Core;
using UnityEngine;

namespace Invasion.World
{
    // UI-TRAVEL-01: thân tàu ngầm (đậu ở bãi đáp hoặc tới rước người chơi): lửa đẩy, đèn pha và tiếng động cơ.
    public class Submarine : MonoBehaviour
    {
        [Tooltip("Lửa đẩy và đèn pha, chỉ sáng khi tàu chạy.")]
        [SerializeField] private SpriteRenderer engineGlow;
        [SerializeField] private AudioSource sfx;
        [Tooltip("Tâm cửa tàu so với gốc (góc trái trên của ảnh).")]
        [SerializeField] private Vector2 doorOffset;

        public Vector2 DoorOffset => doorOffset;

        private void Awake() => SetGlow(0f);

        public void SetGlow(float alpha)
        {
            if (engineGlow != null) engineGlow.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
        }

        /// <summary>Lửa chập chờn lúc đang chạy (chạy cả khi timeScale = 0).</summary>
        public void Flicker() => SetGlow(0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 30f));

        public void PlayEngine(AudioClip clip)
        {
            if (sfx != null && clip != null) sfx.PlayOneShot(clip, Settings.Volume(AudioChannel.Sfx));
        }
    }
}
