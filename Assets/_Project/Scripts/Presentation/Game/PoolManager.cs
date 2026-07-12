using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Governs recycling pools of GameObjects (particles, blocks, numbers)
    /// to avoid frame stutter and GC overhead.
    /// </summary>
    public class PoolManager : MonoBehaviour
    {
        private static PoolManager? _instance;
        private readonly Dictionary<GameObject, Queue<GameObject>> _pools = new();
        private readonly Dictionary<GameObject, GameObject> _instanceToPrefabMap = new();

        // Sprint 14: a second, string-keyed pool family for procedurally-built GameObjects that
        // have no prefab asset to key off (floating text, toast cards, preset particle bursts) -
        // separate dictionary so it never touches the prefab-based Spawn/Despawn pools above.
        private readonly Dictionary<string, Queue<GameObject>> _keyedPools = new();

        /// <summary>
        /// Gets the singleton instance.
        /// </summary>
        public static PoolManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("PoolManager");
                    _instance = go.AddComponent<PoolManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// Retrieves a recycled GameObject instance of the specified prefab.
        /// Instantiates one if the pool is currently depleted.
        /// </summary>
        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform? parent = null)
        {
            if (prefab == null) return null!;

            if (!_pools.TryGetValue(prefab, out var queue))
            {
                queue = new Queue<GameObject>();
                _pools[prefab] = queue;
            }

            GameObject instance;
            if (queue.Count > 0)
            {
                instance = queue.Dequeue();
                instance.transform.position = position;
                instance.transform.rotation = rotation;
                instance.transform.SetParent(parent);
                instance.SetActive(true);
            }
            else
            {
                instance = Instantiate(prefab, position, rotation, parent);
                _instanceToPrefabMap[instance] = prefab;
            }

            return instance;
        }

        /// <summary>
        /// Returns a spawned GameObject back to its recycling pool.
        /// </summary>
        public void Despawn(GameObject instance)
        {
            if (instance == null) return;

            if (_instanceToPrefabMap.TryGetValue(instance, out var prefab))
            {
                instance.SetActive(false);
                instance.transform.SetParent(transform); // Orphan and nest inside manager
                
                if (!_pools.TryGetValue(prefab, out var queue))
                {
                    queue = new Queue<GameObject>();
                    _pools[prefab] = queue;
                }
                
                if (!queue.Contains(instance))
                {
                    queue.Enqueue(instance);
                }
            }
            else
            {
                // Fallback destroy if it wasn't tracked by the pool mapping
                Destroy(instance);
            }
        }

        /// <summary>
        /// Clears all stored pools and destroys inactive GameObjects.
        /// </summary>
        public void Clear()
        {
            foreach (var queue in _pools.Values)
            {
                while (queue.Count > 0)
                {
                    Destroy(queue.Dequeue());
                }
            }
            _pools.Clear();
            _instanceToPrefabMap.Clear();

            foreach (var queue in _keyedPools.Values)
            {
                while (queue.Count > 0)
                {
                    Destroy(queue.Dequeue());
                }
            }
            _keyedPools.Clear();
        }

        /// <summary>
        /// Retrieves a recycled GameObject for a procedurally-built object type identified by
        /// <paramref name="poolKey"/> (e.g. "FloatingText", "ToastCard") - calls
        /// <paramref name="createFunc"/> to build a fresh instance only when the pool is empty.
        /// Reparents to <paramref name="parent"/> with worldPositionStays:false, which is the
        /// correct semantics for UI RectTransform children (avoids the world-space
        /// position/rotation mismatch Instantiate(prefab, pos, rot, parent) would cause for UI).
        /// </summary>
        public GameObject SpawnFromFactory(string poolKey, Func<GameObject> createFunc, Transform? parent = null)
        {
            if (!_keyedPools.TryGetValue(poolKey, out var queue))
            {
                queue = new Queue<GameObject>();
                _keyedPools[poolKey] = queue;
            }

            GameObject instance;
            if (queue.Count > 0)
            {
                instance = queue.Dequeue();
                instance.SetActive(true);
            }
            else
            {
                instance = createFunc();
            }

            if (parent != null)
            {
                instance.transform.SetParent(parent, false);
            }
            return instance;
        }

        /// <summary>
        /// Returns an instance created via <see cref="SpawnFromFactory"/> back to its pool.
        /// </summary>
        public void DespawnToFactory(string poolKey, GameObject instance)
        {
            if (instance == null) return;

            instance.SetActive(false);
            instance.transform.SetParent(transform, false);

            if (!_keyedPools.TryGetValue(poolKey, out var queue))
            {
                queue = new Queue<GameObject>();
                _keyedPools[poolKey] = queue;
            }
            if (!queue.Contains(instance))
            {
                queue.Enqueue(instance);
            }
        }

        /// <summary>Test/diagnostics-only: how many instances are currently idle in a given factory pool.</summary>
        public int GetFactoryPoolCount(string poolKey) => _keyedPools.TryGetValue(poolKey, out var q) ? q.Count : 0;
    }
}
