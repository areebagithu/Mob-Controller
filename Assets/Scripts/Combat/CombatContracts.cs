using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Lifecycle callbacks invoked automatically by ObjectPool on retrieval and return.
    /// </summary>
    public interface IPoolable
    {
        void OnSpawnedFromPool();
        void OnReturnedToPool();
    }

    /// <summary>
    /// Shared damage contract for enemies, bases, breakable obstacles, and future combat targets.
    /// </summary>
    public interface IDamageable
    {
        bool ApplyDamage(int amount, Vector3 hitPoint, GameObject source);
    }
}
