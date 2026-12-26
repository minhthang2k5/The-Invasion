using UnityEngine;

namespace Invasion.Data
{
    // BOSS-01: chỉ số Nữ vương Hải Triều (pha 1). Mọi số cân bằng nằm ở đây, không nằm trong code.
    [CreateAssetMenu(menuName = "Invasion/Boss Config")]
    public class BossConfig : ScriptableObject
    {
        public string id = "mermaid_queen";
        public string displayName = "Nữ vương Hải Triều";
        public float maxHealth = 1500f;

        [Header("Nhịp đánh")]
        [Tooltip("Người chơi vào trong khoảng ngang này (unit) thì boss bắt đầu đánh.")]
        public float activateRange = 14f;
        [Tooltip("Nghỉ trước đòn đầu tiên (giây).")]
        public float firstDelay = 1.4f;
        [Tooltip("Nghỉ giữa hai đòn (giây).")]
        public float restTime = 1.3f;
        public float restVariance = 0.5f;
        [Tooltip("Trọng số chọn đòn. Không bao giờ lặp một đòn hai lần liền.")]
        public float thrustWeight = 1f;
        public float slashWeight = 1.2f;
        public float rainWeight = 0.8f;

        [Header("Đâm đinh ba (Trident Thrust)")]
        [Tooltip("Chỉ chọn đòn này khi người chơi cách boss ngang không quá mức này.")]
        public float thrustMaxRange = 5f;
        [Tooltip("Cửa sổ trúng đòn theo số thứ tự frame của clip.")]
        public int thrustHitFrom = 21;
        public int thrustHitTo = 26;
        [Tooltip("Frame nước bắt đầu xoáy tụ lại quanh boss (báo trước).")]
        public int thrustGatherFrame = 6;
        [Tooltip("Frame khoá hướng đâm (người chơi còn kịp đổi chỗ sau frame này).")]
        public int thrustLockFrame = 15;
        [Tooltip("Frame đinh ba nước phóng ra.")]
        public int thrustFireFrame = 20;
        [Tooltip("Đâm chếch lên/xuống tối đa chừng này độ so với phương ngang.")]
        public float thrustMaxAngle = 45f;
        [Tooltip("Tay cầm đinh ba cao hơn tâm sprite boss chừng này (unit): gốc của cú đâm.")]
        public float thrustGripHeight = 0.55f;
        [Tooltip("Tầm đâm tính từ tay cầm; mũi đinh ba nước dừng đúng ở đây.")]
        public float thrustReach = 5.5f;
        public float thrustWidth = 1.4f;
        public float thrustDamage = 25f;

        [Header("Chém xuống + lưỡi liềm (Slash)")]
        [Tooltip("Frame khoá hướng nhắm (người chơi còn kịp đổi chỗ sau frame này).")]
        public int slashLockFrame = 18;
        [Tooltip("Frame đáy cung chém: lưỡi liềm sinh ra.")]
        public int slashFireFrame = 28;
        [Tooltip("Vị trí sinh lưỡi liềm so với gốc boss (x = hướng đang nhìn, y = lên).")]
        public Vector2 slashOrigin = new Vector2(2.4f, 2.0f);
        public float slashSpeed = 11f;
        public float slashRange = 34f;
        public float slashRadius = 0.7f;
        public float slashDamage = 20f;

        [Header("Mưa đinh ba (Trident Rain)")]
        [Tooltip("Frame của clip cast mà tại đó vòng cảnh báo hiện (ngọc sáng nhất).")]
        public int rainCastFrame = 24;
        public int rainCount = 3;
        [Tooltip("Từ lúc cảnh báo hiện tới khi cây đó rơi (giây). Vòng cảnh báo bám theo người chơi, tới rainLockTime cuối mới đứng yên.")]
        public float rainWarn = 0.8f;
        [Tooltip("Vòng cảnh báo khoá vị trí trước khi rơi chừng này giây. Thời gian né = rainLockTime + rainFall; càng nhỏ càng khó.")]
        public float rainLockTime = 0.25f;
        [Tooltip("Đón đầu hướng bơi của người chơi: 0 = nhắm đúng chỗ đang đứng, 1 = nhắm đúng chỗ sẽ tới nếu cứ bơi thẳng.")]
        [Range(0f, 1f)] public float rainLead = 0.7f;
        [Tooltip("Đón đầu xa nhất chừng này unit (để lúc dash vòng cảnh báo không vọt đi xa).")]
        public float rainMaxLead = 2.5f;
        [Tooltip("Tốc độ vòng cảnh báo đuổi theo người chơi (unit/giây).")]
        public float rainTrackSpeed = 16f;
        [Tooltip("Cứ chừng này giây lại có một cây mới nhắm vào chỗ người chơi đang đứng (giây).")]
        public float rainInterval = 0.6f;
        public float rainFall = 0.25f;
        public float rainSpawnHeight = 10f;
        public float rainWidth = 1.8f;
        public float rainHeight = 7f;
        public float rainDamage = 30f;
        public float rainLinger = 0.9f;

        [Header("Bơi lao cận chiến (Swim Charge)")]
        [Tooltip("Chỉ chọn đòn này khi người chơi cách boss ngang trong khoảng [dashMinRange, dashMaxRange].")]
        public float dashMinRange = 3f;
        public float dashMaxRange = 10f;
        public float dashWeight = 1.1f;
        [Tooltip("Frame khoá điểm đến (người chơi còn kịp đổi chỗ sau frame này).")]
        public int dashLockFrame = 12;
        [Tooltip("Cửa sổ bơi tới điểm đến theo số thứ tự frame.")]
        public int dashMoveFrom = 16;
        public int dashMoveTo = 50;
        [Tooltip("Cửa sổ trúng đòn (một lần) theo số thứ tự frame.")]
        public int dashHitFrom = 18;
        public int dashHitTo = 50;
        [Tooltip("Frame bắt đầu đoạn thu chiêu. Chạm mép đấu trường thì clip nhảy thẳng tới frame này.")]
        public int dashRecoverFrame = 53;
        public float dashSpeed = 9f;
        [Tooltip("Hộp trúng đòn quanh thân boss lúc lao (rộng, cao).")]
        public Vector2 dashHitSize = new Vector2(4.5f, 1.8f);
        public float dashDamage = 30f;
        [Tooltip("Nhích thân boss lên/xuống thêm chừng này so với tầm người chơi.")]
        public float dashAimYOffset = 0.4f;
        [Tooltip("Boss không bay cao quá mức này so với sàn khi lao.")]
        public float dashMaxLift = 2.5f;

        [Header("Di chuyển (khi không ra chiêu)")]
        [Tooltip("Tốc độ bơi ngang áp sát người chơi (unit/giây).")]
        public float chaseSpeed = 3.5f;
        [Tooltip("Boss dừng lại khi cách người chơi ngang chừng này (đủ tầm đâm và lao).")]
        public float chaseDistance = 3.5f;
        [Tooltip("Tốc độ nâng/hạ độ cao theo người chơi (unit/giây).")]
        public float verticalSpeed = 2f;
        [Tooltip("Nhích thân boss lên so với tầm người chơi khi bơi áp sát.")]
        public float chaseAimYOffset = 1.0f;

        [Header("Âm thanh (gán bằng menu Invasion/Boss/Nữ vương P1/1)")]
        public AudioClip thrustSound;
        public AudioClip slashSound;
        public AudioClip castSound;
        public AudioClip rainImpactSound;
        public AudioClip dashSound;
        public AudioClip hurtSound;
        public AudioClip defeatSound;
        [Range(0f, 1f)] public float sfxVolume = 0.9f;
        [Tooltip("Frame của từng clip mà tại đó tiếng đòn bắt đầu phát (tiếng vút phải đi trước cú trúng).")]
        public int thrustSoundFrame = 17;
        public int slashSoundFrame = 24;
        public int castSoundFrame = 8;
        public int dashSoundFrame = 14;

        [Header("Hiển thị")]
        public float bobAmplitude = 0.15f;
        public float bobSpeed = 1.4f;
        public float barWidth = 3.2f;
        public float barHeight = 5.6f;
    }
}
