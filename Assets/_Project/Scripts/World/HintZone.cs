using Invasion.Core;
using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    // GDD 8 (hướng dẫn): đi tới đâu thì gợi ý thao tác ở đó, mỗi chỗ một lần.
    [RequireComponent(typeof(Collider2D))]
    public class HintZone : MonoBehaviour
    {
        [SerializeField] private string message;

        private bool shown;

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (shown || PlayerLookup.Get<PlayerMovement>(other) == null) return;
            shown = true;
            GameEvents.RaiseToast(message);
        }
    }
}
