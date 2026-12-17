using Invasion.Player;
using Invasion.UI;
using UnityEngine;

namespace Invasion.World
{
    // MEC-08 / UI-BASE-01: máy nâng cấp trong trạm. Bấm E mở UpgradeScreen (kỹ năng, giáp, súng, đá đột biến).
    public class UpgradeBench : InteractableBase
    {
        [SerializeField] private UpgradeScreen screen;
        [Tooltip("Màn hình phát sáng của máy, nhấp nháy nhẹ cho sống động.")]
        [SerializeField] private SpriteRenderer screenGlow;
        [SerializeField] private float pulseSpeed = 2.2f;

        public override string Prompt => "[E] Dùng máy nâng cấp";

        public override void Interact(PlayerInteractor player)
        {
            if (screen != null) screen.Open();
        }

        private void Update()
        {
            if (screenGlow == null) return;
            Color c = screenGlow.color;
            c.a = 0.65f + 0.35f * Mathf.Sin(Time.time * pulseSpeed);
            screenGlow.color = c;
        }
    }
}
