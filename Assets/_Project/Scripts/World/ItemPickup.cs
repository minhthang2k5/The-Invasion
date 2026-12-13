using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    /// <summary>
    /// MEC-02: vật phẩm nằm trong nước, trôi nhấp nhô. E để nhặt vào túi.
    /// Túi không đủ chỗ → không nhặt gì, vật phẩm nằm lại tại chỗ, báo "Túi đã đầy" (GDD 9.6).
    /// persistentId (tùy chọn): đã nhặt thì flag được lưu, tải lại game không sinh lại.
    /// </summary>
    public class ItemPickup : InteractableBase
    {
        [SerializeField] private ItemConfig item;
        [SerializeField, Min(1)] private int count = 1;
        [Tooltip("Id duy nhất nếu vật phẩm phải nhớ là đã nhặt (vật phẩm đặt sẵn trong màn, đồ trong rương). Để trống = không lưu.")]
        [SerializeField] private string persistentId;

        [Header("Hình")]
        [SerializeField] private SpriteRenderer icon;
        [SerializeField] private float bobHeight = 0.12f;
        [SerializeField] private float bobSpeed = 2.2f;
        [Tooltip("Thời gian bay từ rương ra chỗ nằm.")]
        [SerializeField] private float launchTime = 0.45f;
        [SerializeField] private float launchArc = 0.6f;

        private float time;
        private Vector3 iconHome;
        private Vector3 launchFrom, restPosition;
        private float launchTimer = -1f;

        public ItemConfig Item => item;
        public int Count => count;

        public override string Prompt
        {
            get
            {
                if (item == null) return null;
                return count > 1 ? $"[E] Nhặt {item.displayName} x{count}" : $"[E] Nhặt {item.displayName}";
            }
        }

        public override bool IsAvailable => item != null && launchTimer < 0f;

        /// <summary>Sinh vật phẩm (rương, quái rơi đồ). from != null: bay từ điểm đó ra vị trí position.</summary>
        public static ItemPickup Spawn(ItemPickup prefab, ItemConfig item, int count, Vector3 position,
            string persistentId = null, Vector3? from = null)
        {
            if (prefab == null || item == null) return null;
            var pickup = Instantiate(prefab, position, Quaternion.identity);
            pickup.item = item;
            pickup.count = Mathf.Max(1, count);
            pickup.persistentId = persistentId;
            pickup.name = $"Pickup_{item.id}";
            if (from.HasValue)
            {
                pickup.launchFrom = from.Value;
                pickup.restPosition = position;
                pickup.launchTimer = 0f;
                pickup.transform.position = from.Value;
            }
            pickup.RefreshIcon();
            return pickup;
        }

        private void Awake()
        {
            if (icon != null) iconHome = icon.transform.localPosition;
            time = Random.value * 10f; // các vật phẩm cạnh nhau không nhấp nhô cùng nhịp
        }

        private void Start()
        {
            if (!string.IsNullOrEmpty(persistentId) && GameProgress.HasFlag(persistentId))
            {
                Destroy(gameObject);
                return;
            }
            RefreshIcon();
        }

        private void Update()
        {
            float dt = Time.deltaTime; // pause thì đứng yên
            time += dt;
            if (launchTimer >= 0f)
            {
                launchTimer += dt;
                float t = launchTime <= 0f ? 1f : Mathf.Clamp01(launchTimer / launchTime);
                float ease = 1f - (1f - t) * (1f - t);
                transform.position = Vector3.Lerp(launchFrom, restPosition, ease) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * launchArc);
                if (t >= 1f) launchTimer = -1f;
            }
            if (icon != null)
                icon.transform.localPosition = iconHome + Vector3.up * (Mathf.Sin(time * bobSpeed) * bobHeight);
        }

        public override void Interact(PlayerInteractor player)
        {
            var inventory = player.GetComponent<Inventory>();
            if (inventory == null || item == null) return;
            if (!inventory.TryAdd(item, count))
            {
                GameEvents.RaiseToast("Túi đã đầy – không nhặt được", ToastKind.Warning);
                return;
            }
            if (!string.IsNullOrEmpty(persistentId)) GameProgress.SetFlag(persistentId);
            GameEvents.RaiseItemPicked(item.id, count);
            GameEvents.RaiseToast(count > 1 ? $"+{count} {item.displayName}" : $"+1 {item.displayName}", ToastKind.Success);
            Destroy(gameObject);
        }

        private void RefreshIcon()
        {
            if (icon != null && item != null) icon.sprite = item.icon;
        }

        private void OnValidate() => RefreshIcon();
    }
}
