using System.Collections.Generic;
using Invasion.World;
using UnityEngine;

namespace Invasion.Player
{
    // MEC-02: tương tác bằng phím E với vật thể gần nhất trong tầm (trạm, điểm oxy, rương, công tắc...).
    public class PlayerInteractor : MonoBehaviour
    {
        private readonly List<InteractableBase> inRange = new List<InteractableBase>();
        private PlayerInputReader input;
        private PlayerHealth health;

        /// <summary>Vật thể gần nhất đang có thể hiện gợi ý (null nếu không có).</summary>
        public InteractableBase Current { get; private set; }
        /// <summary>Chuỗi gợi ý cho HUD, vd "[E] Nạp oxy".</summary>
        public string CurrentPrompt => Current != null ? Current.Prompt : null;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            health = GetComponent<PlayerHealth>();
        }

        public void Register(InteractableBase interactable)
        {
            if (!inRange.Contains(interactable)) inRange.Add(interactable);
        }

        public void Unregister(InteractableBase interactable) => inRange.Remove(interactable);

        private void Update()
        {
            Current = FindNearest();
            if (Time.timeScale == 0f || Current == null) return;
            if (health != null && health.IsDead) return;
            if (TryGetComponent(out PlayerStun stun) && stun.IsStunned) return;

            if (input.InteractPressed) Current.Interact(this);
        }

        private InteractableBase FindNearest()
        {
            InteractableBase best = null;
            float bestDist = float.MaxValue;
            Vector2 pos = transform.position;
            for (int i = inRange.Count - 1; i >= 0; i--)
            {
                var it = inRange[i];
                if (it == null || !it.isActiveAndEnabled) { inRange.RemoveAt(i); continue; }
                if (!it.IsAvailable) continue;
                float d = ((Vector2)it.transform.position - pos).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = it; }
            }
            return best;
        }
    }
}
