using UnityEngine;

namespace Invasion.World
{
    // MEC-05: thứ gì trúng đạn/dao thì implement (bia tập, quái, boss).
    public interface IDamageable
    {
        void TakeDamage(float amount, Vector2 hitPoint);
    }
}
