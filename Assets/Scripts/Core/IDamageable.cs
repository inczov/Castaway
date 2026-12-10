using UnityEngine;

namespace Castaway.Core
{
    /// <summary>
    /// Shared damage contract used by enemies, structures and the player.
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        void TakeDamage(float amount, GameObject source);
    }
}
