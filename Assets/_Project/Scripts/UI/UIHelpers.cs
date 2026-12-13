using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>Tiện ích dùng chung cho các màn uGUI.</summary>
    public static class UIHelpers
    {
        /// <summary>Tạo EventSystem (Input System) nếu scene chưa có, để bấm chuột / phím mũi tên / tay cầm được.</summary>
        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        /// <summary>Đặt nút đang chọn (điều hướng bằng bàn phím / tay cầm).</summary>
        public static void Select(Selectable selectable)
        {
            if (selectable != null) Select(selectable.gameObject);
        }

        public static void Select(GameObject go)
        {
            EnsureEventSystem();
            var es = EventSystem.current;
            if (es == null || go == null) return;
            es.SetSelectedGameObject(null);
            es.SetSelectedGameObject(go);
        }
    }
}
