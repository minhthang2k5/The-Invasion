using Invasion.Player;
using Invasion.UI;
using UnityEngine;

namespace Invasion.World
{
    // MEC-08 / UI-BASE-01: một trong hai máy trong trạm (máy súng / máy giáp). Bấm E mở UpgradeScreen với các tab của máy đó.
    public class UpgradeBench : InteractableBase
    {
        [Tooltip("Máy này làm gì: súng (súng, đá đỏ, đá vàng) hay giáp (giáp, đá xanh dương, đá xanh lá).")]
        [SerializeField] private UpgradeMachine machine;
        [SerializeField] private UpgradeScreen screen;
        [Tooltip("Màn hình phát sáng của máy, nhấp nháy nhẹ cho sống động.")]
        [SerializeField] private SpriteRenderer screenGlow;
        [SerializeField] private float pulseSpeed = 2.2f;

        public override string Prompt => machine == UpgradeMachine.Gun ? "[E] Dùng máy súng" : "[E] Dùng máy giáp";

        public override void Interact(PlayerInteractor player)
        {
            if (screen != null) screen.Open(machine);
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
