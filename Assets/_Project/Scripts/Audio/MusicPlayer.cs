using Invasion.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Invasion.Audio
{
    /// <summary>
    /// GDD 10.2: nhạc nền chạy xuyên suốt các scene. Menu chính phát ở mức bình thường, trong màn chơi nhỏ lại.
    /// Tự tạo khi game chạy nên không cần đặt vào scene; vẫn theo thanh âm lượng Nhạc trong Cài đặt.
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        private const string ClipPath = "theme_cuu_ho"; // trong Audio/Music/Resources
        private const string MenuScene = "MainMenu";
        private const float MenuLevel = 1f;
        private const float GameLevel = 0.28f;
        private const float FadeSeconds = 1.5f;

        private AudioSource source;
        private float level;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var clip = Resources.Load<AudioClip>(ClipPath);
            if (clip == null)
            {
                Debug.LogWarning($"[MusicPlayer] Không tìm thấy nhạc \"{ClipPath}\" trong thư mục Resources.");
                return;
            }

            var go = new GameObject("MusicPlayer");
            DontDestroyOnLoad(go);
            var player = go.AddComponent<MusicPlayer>();
            player.source = go.AddComponent<AudioSource>();
            player.source.clip = clip;
            player.source.loop = true;
            player.source.spatialBlend = 0f;
            player.source.priority = 0; // không để tiếng quái, đạn chiếm mất kênh của nhạc
            player.level = TargetLevel();
            player.source.volume = player.level * Settings.Volume(AudioChannel.Music);
            player.source.Play();
        }

        private static float TargetLevel() =>
            SceneManager.GetActiveScene().name == MenuScene ? MenuLevel : GameLevel;

        private void Update()
        {
            // unscaled: vẫn chuyển mức khi đang tạm dừng (timeScale = 0).
            level = Mathf.MoveTowards(level, TargetLevel(), Time.unscaledDeltaTime / FadeSeconds);
            source.volume = level * Settings.Volume(AudioChannel.Music);
        }
    }
}
