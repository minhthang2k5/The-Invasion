using UnityEngine;
using UnityEngine.InputSystem;

namespace Invasion.Player
{
    /// <summary>
    /// Đọc input người chơi (GDD 9.3). Tạo InputAction trong code để không phụ thuộc file .inputactions.
    /// WASD/mũi tên bơi · chuột ngắm · chuột trái bắn · chuột phải dao · R nạp đạn · Q kỹ năng súng · Space dash · E tương tác · Tab hành trang · M bản đồ.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class PlayerInputReader : MonoBehaviour
    {
        private InputAction move, dash, fire, melee, reload, skill, interact, inventory, map;
        private Camera cam;

        /// <summary>Hướng bơi, độ dài tối đa 1.</summary>
        public Vector2 Move { get; private set; }
        /// <summary>Cắt cảnh (vd bơi vào cổng lâu đài): khác null thì dùng làm hướng bơi thay cho phím.</summary>
        public Vector2? ForcedMove { get; set; }
        /// <summary>Vị trí con trỏ chuột trong world space.</summary>
        public Vector2 AimWorld { get; private set; }

        public bool DashPressed => dash.WasPressedThisFrame();
        public bool FireHeld => fire.IsPressed();
        public bool FirePressed => fire.WasPressedThisFrame();
        public bool MeleePressed => melee.WasPressedThisFrame();
        public bool ReloadPressed => reload.WasPressedThisFrame();
        public bool SkillPressed => skill.WasPressedThisFrame();
        public bool InteractPressed => interact.WasPressedThisFrame();
        public bool InventoryPressed => inventory.WasPressedThisFrame();
        public bool MapPressed => map.WasPressedThisFrame();

        private void Awake()
        {
            move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");

            dash = new InputAction("Dash", InputActionType.Button, "<Keyboard>/space");
            fire = new InputAction("Fire", InputActionType.Button, "<Mouse>/leftButton");
            melee = new InputAction("Melee", InputActionType.Button, "<Mouse>/rightButton");
            reload = new InputAction("Reload", InputActionType.Button, "<Keyboard>/r");
            skill = new InputAction("Skill", InputActionType.Button, "<Keyboard>/q");
            interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            inventory = new InputAction("Inventory", InputActionType.Button, "<Keyboard>/tab");
            map = new InputAction("Map", InputActionType.Button, "<Keyboard>/m");
        }

        private void OnEnable()
        {
            move.Enable(); dash.Enable(); fire.Enable(); melee.Enable(); reload.Enable(); skill.Enable(); interact.Enable(); inventory.Enable(); map.Enable();
        }

        private void OnDisable()
        {
            move.Disable(); dash.Disable(); fire.Disable(); melee.Disable(); reload.Disable(); skill.Disable(); interact.Disable(); inventory.Disable(); map.Disable();
        }

        private void OnDestroy()
        {
            move.Dispose(); dash.Dispose(); fire.Dispose(); melee.Dispose(); reload.Dispose(); skill.Dispose(); interact.Dispose(); inventory.Dispose(); map.Dispose();
        }

        private void Update()
        {
            Move = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
            if (ForcedMove.HasValue) Move = Vector2.ClampMagnitude(ForcedMove.Value, 1f);

            if (cam == null) cam = Camera.main;
            if (cam != null && Mouse.current != null)
            {
                Vector3 screen = Mouse.current.position.ReadValue();
                screen.z = -cam.transform.position.z;
                AimWorld = cam.ScreenToWorldPoint(screen);
            }
        }
    }
}
