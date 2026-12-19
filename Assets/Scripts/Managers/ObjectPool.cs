using System.Collections.Generic;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Reusable GameObject pool to avoid runtime Instantiate/Destroy spikes during large swarm battles.
    /// </summary>
    public class ObjectPool : MonoBehaviour
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private int defaultCapacity = 80;

        private readonly Queue<GameObject> _inactive = new Queue<GameObject>();
        private readonly HashSet<GameObject> _active = new HashSet<GameObject>();
        private readonly Dictionary<GameObject, IPoolable[]> _poolableCache = new Dictionary<GameObject, IPoolable[]>();
        private bool _initialized;

        public GameObject Prefab => prefab;
        public int ActiveCount => _active.Count;
        public int InactiveCount => _inactive.Count;

        /// <summary>
        /// Pre-warms the pool with the configured prefab and initial count.
        /// </summary>
        public void Initialize(GameObject targetPrefab, int initialCount)
        {
            if (targetPrefab != null)
            {
                prefab = targetPrefab;
            }

            if (_initialized || prefab == null)
            {
                return;
            }

            _initialized = true;
            int count = initialCount > 0 ? initialCount : defaultCapacity;
            for (int i = 0; i < count; i++)
            {
                GameObject instance = CreateInstance();
                instance.SetActive(false);
                _inactive.Enqueue(instance);
            }
        }

        private void Awake()
        {
            PoolRegistry.Register(this);
            if (prefab != null && !_initialized)
            {
                Initialize(prefab, defaultCapacity);
            }
        }

        private void OnDestroy()
        {
            PoolRegistry.Unregister(this);
        }

        /// <summary>
        /// Retrieves an inactive object from the pool (or expands if needed) at the given pose.
        /// </summary>
        public GameObject Get(Vector3 position, Quaternion rotation)
        {
            if (!_initialized && prefab != null)
            {
                Initialize(prefab, defaultCapacity);
            }

            GameObject obj = _inactive.Count > 0 ? _inactive.Dequeue() : CreateInstance();
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
            _active.Add(obj);
            NotifyPoolables(obj, spawned: true);
            return obj;
        }

        /// <summary>
        /// Returns an active object to the pool safely (idempotent).
        /// </summary>
        public void Return(GameObject obj)
        {
            if (obj == null || !_active.Remove(obj))
            {
                return;
            }

            NotifyPoolables(obj, spawned: false);
            obj.SetActive(false);
            _inactive.Enqueue(obj);
        }

        /// <summary>
        /// Returns all currently active pooled objects (used when ending or resetting a match).
        /// </summary>
        public void ReturnAllActive()
        {
            if (_active.Count == 0)
            {
                return;
            }

            var snapshot = new List<GameObject>(_active);
            foreach (GameObject obj in snapshot)
            {
                Return(obj);
            }
        }

        private GameObject CreateInstance()
        {
            GameObject instance = Instantiate(prefab, transform);
            _poolableCache[instance] = instance.GetComponents<IPoolable>();
            return instance;
        }

        private void NotifyPoolables(GameObject obj, bool spawned)
        {
            if (!_poolableCache.TryGetValue(obj, out IPoolable[] listeners))
            {
                listeners = obj.GetComponents<IPoolable>();
                _poolableCache[obj] = listeners;
            }

            for (int i = 0; i < listeners.Length; i++)
            {
                if (spawned) listeners[i].OnSpawnedFromPool();
                else listeners[i].OnReturnedToPool();
            }
        }
    }
}
