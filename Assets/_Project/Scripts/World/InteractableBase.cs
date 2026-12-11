using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    /// <summary>
    /// Lớp cha cho mọi vật thể tương tác bằng E (MEC-02). Cần một Collider2D đặt Is Trigger = tầm tương tác.
    /// Lớp con override Prompt (chuỗi gợi ý) và Interact (hành động).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public abstract class InteractableBase : MonoBehaviour
    {
        private PlayerInteractor registeredWith;

        /// <summary>Chuỗi gợi ý hiển thị trên HUD, vd "[E] Mở rương".</summary>
        public abstract string Prompt { get; }

        /// <summary>false = tạm thời không hiện gợi ý (vd rương đã mở).</summary>
        public virtual bool IsAvailable => true;

        public abstract void Interact(PlayerInteractor player);

        protected virtual void Reset() => GetComponent<Collider2D>().isTrigger = true;

        protected virtual void OnTriggerEnter2D(Collider2D other)
        {
            var interactor = PlayerLookup.Get<PlayerInteractor>(other);
            if (interactor == null) return;
            registeredWith = interactor;
            interactor.Register(this);
        }

        protected virtual void OnTriggerExit2D(Collider2D other)
        {
            var interactor = PlayerLookup.Get<PlayerInteractor>(other);
            if (interactor == null) return;
            interactor.Unregister(this);
            if (registeredWith == interactor) registeredWith = null;
        }

        protected virtual void OnDisable()
        {
            if (registeredWith != null) registeredWith.Unregister(this);
            registeredWith = null;
        }
    }

    /// <summary>Tìm component của Player từ collider chạm vào trigger.</summary>
    public static class PlayerLookup
    {
        public static T Get<T>(Collider2D other) where T : Component
        {
            if (other.attachedRigidbody != null)
                return other.attachedRigidbody.GetComponent<T>();
            return other.GetComponentInParent<T>();
        }
    }
}
