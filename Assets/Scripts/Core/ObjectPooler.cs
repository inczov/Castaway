using System.Collections.Generic;
using UnityEngine;

namespace Castaway.Core
{
    /// <summary>
    /// Lightweight prefab pool used by enemies, islands and ocean debris.
    /// </summary>
    public class ObjectPooler : MonoBehaviour
    {
        public static ObjectPooler Instance { get; private set; }

        private readonly Dictionary<GameObject, Queue<GameObject>> pools =
            new Dictionary<GameObject, Queue<GameObject>>();

        private readonly Dictionary<GameObject, GameObject> origins =
            new Dictionary<GameObject, GameObject>();

        private Transform poolRoot;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            poolRoot = new GameObject("Pooled Objects").transform;
            poolRoot.SetParent(transform, false);
        }

        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (prefab == null)
            {
                return null;
            }

            Queue<GameObject> pool;
            if (!pools.TryGetValue(prefab, out pool))
            {
                pool = new Queue<GameObject>();
                pools.Add(prefab, pool);
            }

            GameObject instance = null;
            while (pool.Count > 0 && instance == null)
            {
                instance = pool.Dequeue();
            }

            if (instance == null)
            {
                instance = Instantiate(prefab);
                origins[instance] = prefab;
            }

            instance.transform.SetParent(parent, false);
            instance.transform.position = position;
            instance.transform.rotation = rotation;
            instance.SetActive(true);
            return instance;
        }

        public void Despawn(GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            GameObject prefab;
            if (!origins.TryGetValue(instance, out prefab))
            {
                Destroy(instance);
                return;
            }

            instance.SetActive(false);
            instance.transform.SetParent(poolRoot, false);

            Queue<GameObject> pool;
            if (!pools.TryGetValue(prefab, out pool))
            {
                pool = new Queue<GameObject>();
                pools.Add(prefab, pool);
            }
            pool.Enqueue(instance);
        }
    }
}
