using UnityEngine;

namespace Invasion.Data
{
    // UI-BASE-01: bên trong trạm (đi bộ, chuyển cảnh, kho đồ). Asset Data/StationConfig.asset.
    [CreateAssetMenu(menuName = "Invasion/Station Config", fileName = "StationConfig")]
    public class StationConfig : ScriptableObject
    {
        [Header("Đi lại trong phòng trạm (nhìn chéo từ trên, WASD 8 hướng)")]
        [Tooltip("Tốc độ đi bộ (unit/giây).")]
        public float walkSpeed = 3.6f;
        [Tooltip("Độ bám tốc độ: cao = dừng/chạy gần như tức thì.")]
        public float walkAcceleration = 30f;
        [Tooltip("Khung hình mỗi giây của hoạt ảnh đi bộ.")]
        public float walkFps = 10f;
        public float idleFps = 5f;
        [Tooltip("Va chạm ở bàn chân (rộng x dày, unit): chỉ phần chân chạm đồ vật, thân người vẽ đè lên được.")]
        public Vector2 walkColliderSize = new Vector2(0.7f, 0.3f);
        [Tooltip("Tâm va chạm so với tâm sprite (đáy = đế giày).")]
        public Vector2 walkColliderOffset = new Vector2(0f, -0.66f);

        [Header("Chuyển cảnh")]
        [Tooltip("Giây tối màn khi vào/ra trạm.")]
        public float fadeTime = 0.45f;
        [Tooltip("Giây giữ màn tối và hiện tên trạm.")]
        public float holdTime = 0.35f;
        [Tooltip("Vào trạm thì hồi đầy máu.")]
        public bool healOnEnter = true;
        [Tooltip("Vị trí đặt nội thất trạm trong scene (xa khu chơi).")]
        public Vector2 interiorOrigin = new Vector2(0f, -400f);

        [Header("Kho đồ")]
        [Tooltip("Số ô kho đồ chung của mọi trạm.")]
        [Min(10)] public int storageSlots = 100;

        [Header("Âm thanh")]
        public AudioClip doorSound;
        public AudioClip upgradeSound;
        public AudioClip storeSound;
    }
}
