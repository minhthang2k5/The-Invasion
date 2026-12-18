using UnityEngine;

namespace Invasion.World
{
    /// <summary>
    /// UI-BASE-01: phòng trạm nhìn chéo từ trên – vật nào có chân thấp hơn (gần người xem) thì vẽ đè lên.
    /// Thứ tự vẽ = Base - y chân (tính trong hệ tọa độ của phòng) x Scale. Nền/tường dùng số âm nên luôn nằm dưới.
    /// </summary>
    public static class StationDepth
    {
        public const int Base = 1000;
        public const float Scale = 100f;
        /// <summary>Bong bóng thoại, luôn trên cùng.</summary>
        public const int Overlay = 2000;

        public static int Order(float localFeetY) => Base - Mathf.RoundToInt(localFeetY * Scale);

        /// <summary>Thứ tự vẽ cho điểm chân ở tọa độ thế giới, so với gốc phòng đang mở.</summary>
        public static int OrderAtWorld(float worldFeetY)
        {
            float origin = StationInterior.Current != null ? StationInterior.Current.transform.position.y : 0f;
            return Order(worldFeetY - origin);
        }
    }
}
