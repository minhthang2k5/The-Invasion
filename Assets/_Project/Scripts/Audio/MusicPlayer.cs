using Invasion.Boss;
using Invasion.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Invasion.Audio
{
    /// <summary>
    /// GDD 10.2: nhạc nền chạy xuyên suốt các scene. Menu chính phát ở mức bình thường, trong màn chơi nhỏ lại.
    /// Boss giao chiến thì chuyển mờ sang nhạc boss; boss gục, người chơi hồi sinh hoặc rời scene thì về lại nhạc nền.
    /// Tự tạo khi game chạy nên không cần đặt vào scene; vẫn theo thanh âm lượng Nhạc trong Cài đặt.
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        private const string ClipPath = "theme_cuu_ho"; // trong Audio/Music/Resources
        private const string BossClipPath = "theme_boss_nu_vuong";
        private const string MenuScene = "MainMenu";
        private const float MenuLevel = 1f;
        private const float GameLevel = 0.28f;
        private const float BossLevel = 0.5f;   // file nhạc boss nhỏ hơn nhạc nền ~3,7 dB nên mức cao hơn
        private const float FadeSeconds = 1.5f;
        private const float BossSearchSeconds = 1f;

        private AudioSource source, bossSource;
        private MermaidBossP1 boss;
        private float level, bossBlend, searchTimer; // bossBlend: 0 = nhạc nền, 1 = nhạc boss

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
            player.source = AddSource(go, clip);
            var bossClip = Resources.Load<AudioClip>(BossClipPath);
            if (bossClip != null)
            {
                bossClip.LoadAudioData(); // nạp nền từ đầu để không khựng khi vào trận
                player.bossSource = AddSource(go, bossClip);
                player.bossSource.volume = 0f;
            }
            else Debug.LogWarning($"[MusicPlayer] Không tìm thấy nhạc \"{BossClipPath}\" trong thư mục Resources.");
            player.level = TargetLevel();
            player.source.volume = player.level * Settings.Volume(AudioChannel.Music);
            player.source.Play();
        }

        private static AudioSource AddSource(GameObject go, AudioClip clip)
        {
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.clip = clip;
            s.loop = true;
            s.spatialBlend = 0f;
            s.priority = 0; // không để tiếng quái, đạn chiếm mất kênh của nhạc
            return s;
        }

        private static float TargetLevel() =>
            SceneManager.GetActiveScene().name == MenuScene ? MenuLevel : GameLevel;

        private void Update()
        {
            // unscaled: vẫn chuyển mức khi đang tạm dừng (timeScale = 0).
            float step = Time.unscaledDeltaTime / FadeSeconds;
            float music = Settings.Volume(AudioChannel.Music);
            level = Mathf.MoveTowards(level, TargetLevel(), step);

            if (bossSource != null)
            {
                bool fighting = BossFighting();
                if (fighting && !bossSource.isPlaying) bossSource.Play(); // mỗi trận phát lại từ đầu bài
                bossBlend = Mathf.MoveTowards(bossBlend, fighting ? 1f : 0f, step);
                if (!fighting && bossBlend <= 0f && bossSource.isPlaying) bossSource.Stop();
                // sin/cos: tổng độ to giữ đều trong lúc chuyển mờ
                bossSource.volume = Mathf.Sin(bossBlend * Mathf.PI * 0.5f) * BossLevel * music;
            }
            source.volume = Mathf.Cos(bossBlend * Mathf.PI * 0.5f) * level * music;
        }

        private bool BossFighting()
        {
            if (boss == null)
            {
                searchTimer -= Time.unscaledDeltaTime;
                if (searchTimer > 0f) return false;
                searchTimer = BossSearchSeconds;
                boss = FindAnyObjectByType<MermaidBossP1>(FindObjectsInactive.Include);
            }
            return boss != null && boss.isActiveAndEnabled && boss.IsEngaged;
        }
    }
}
