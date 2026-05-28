using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Managers
{
    /// <summary>
    /// Centralized object pooling manager.
    ///
    /// This system reuses GameObjects instead of constantly instantiating and destroying
    /// objects at runtime. It is especially important for mobile performance.
    /// </summary>
    public sealed class PoolManager : MonoBehaviour
    {
        public static PoolManager Instance { get; private set; }

        private readonly Dictionary<string, Queue<GameObject>> pools = new();
        private readonly Dictionary<string, GameObject> prefabRegistry = new();

        private Transform poolRoot;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (transform.parent != null)
            {
                transform.SetParent(null);
            }

            DontDestroyOnLoad(gameObject);

            poolRoot = new GameObject("[PoolRoot]").transform;
            poolRoot.SetParent(transform);
        }

        /// <summary>
        /// Registers a prefab with a pool key and optionally preloads instances.
        /// </summary>
        public void RegisterPool(string poolKey, GameObject prefab, int preloadCount = 0)
        {
            if (string.IsNullOrWhiteSpace(poolKey))
            {
                Debug.LogError("[PoolManager] Pool key is null or empty.");
                return;
            }

            if (prefab == null)
            {
                Debug.LogError($"[PoolManager] Prefab is null for key: {poolKey}");
                return;
            }

            if (!prefabRegistry.ContainsKey(poolKey))
            {
                prefabRegistry.Add(poolKey, prefab);
            }

            if (!pools.ContainsKey(poolKey))
            {
                pools.Add(poolKey, new Queue<GameObject>());
            }

            for (int i = 0; i < preloadCount; i++)
            {
                GameObject instance = CreateInstance(poolKey);
                ReturnToPool(poolKey, instance);
            }
        }

        /// <summary>
        /// Gets an object from the pool. If no object is available, a new one is created.
        /// </summary>
        public GameObject GetFromPool(string poolKey, Vector3 position, Quaternion rotation)
        {
            if (!prefabRegistry.ContainsKey(poolKey))
            {
                Debug.LogError($"[PoolManager] Pool key is not registered: {poolKey}");
                return null;
            }

            GameObject instance;

            if (pools.TryGetValue(poolKey, out Queue<GameObject> pool) && pool.Count > 0)
            {
                instance = pool.Dequeue();
            }
            else
            {
                instance = CreateInstance(poolKey);
            }

            instance.transform.SetPositionAndRotation(position, rotation);
            instance.SetActive(true);

            return instance;
        }

        /// <summary>
        /// Returns an object to its pool.
        /// </summary>
        public void ReturnToPool(string poolKey, GameObject instance)
        {
            if (instance == null)
                return;

            if (!pools.ContainsKey(poolKey))
            {
                Debug.LogWarning($"[PoolManager] Pool does not exist for key: {poolKey}. Destroying instance.");
                Destroy(instance);
                return;
            }

            instance.SetActive(false);
            instance.transform.SetParent(poolRoot);
            pools[poolKey].Enqueue(instance);
        }

        /// <summary>
        /// Clears all pooled objects.
        /// </summary>
        public void ClearPool(string poolKey)
        {
            if (!pools.TryGetValue(poolKey, out Queue<GameObject> pool))
                return;

            while (pool.Count > 0)
            {
                GameObject instance = pool.Dequeue();

                if (instance != null)
                {
                    Destroy(instance);
                }
            }

            pools.Remove(poolKey);
            prefabRegistry.Remove(poolKey);
        }

        /// <summary>
        /// Clears all pools managed by this system.
        /// </summary>
        public void ClearAllPools()
        {
            foreach (string key in new List<string>(pools.Keys))
            {
                ClearPool(key);
            }
        }

        private GameObject CreateInstance(string poolKey)
        {
            GameObject prefab = prefabRegistry[poolKey];
            GameObject instance = Instantiate(prefab, poolRoot);
            instance.SetActive(false);
            return instance;
        }

        private void OnApplicationQuit()
        {
            ClearAllPools();
            Instance = null;
        }
    }
}