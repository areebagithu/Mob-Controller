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
        private bool _initialized;

        public GameObject Prefab => prefab;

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
            if (prefab != null && !_initialized)
            {
                Initialize(prefab, defaultCapacity);
            }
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
            return instance;
        }
    }
}
