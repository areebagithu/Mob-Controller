using System.Collections.Generic;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Central registry tracking active ObjectPools for one-call match cleanup and swarm telemetry.
    /// </summary>
    public static class PoolRegistry
    {
        private static readonly HashSet<ObjectPool> _pools = new HashSet<ObjectPool>();

        public static void Register(ObjectPool pool)
        {
            if (pool != null) _pools.Add(pool);
        }

        public static void Unregister(ObjectPool pool)
        {
            if (pool != null) _pools.Remove(pool);
        }

        public static void ReturnAllActivePools()
        {
            if (_pools.Count == 0) return;

            var snapshot = new List<ObjectPool>(_pools);
            for (int i = 0; i < snapshot.Count; i++)
            {
                if (snapshot[i] != null)
                {
                    snapshot[i].ReturnAllActive();
                }
            }
        }

        public static int GetTotalActivePooledObjects()
        {
            int total = 0;
            foreach (ObjectPool pool in _pools)
            {
                if (pool != null) total += pool.ActiveCount;
            }
            return total;
        }
    }
}
