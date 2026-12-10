using System.Collections.Generic;
using Castaway.Core;
using Castaway.Raft;
using UnityEngine;

namespace Castaway.World
{
    /// <summary>
    /// Spawns drifting barrels and planks ahead of the raft. The auto-net
    /// catches them; anything that passes behind the raft is recycled.
    /// </summary>
    public class OceanDebrisSpawner : MonoBehaviour
    {
        [SerializeField] private List<GameObject> debrisPrefabs = new List<GameObject>();
        [SerializeField] private float minInterval = 7f;
        [SerializeField] private float maxInterval = 14f;
        [SerializeField] private float spawnDistance = 42f;
        [SerializeField] private float lateralRange = 16f;
        [SerializeField] private float despawnDistance = 35f;

        private readonly List<FloatingDebris> active = new List<FloatingDebris>();
        private float timer;
        private float nextInterval;

        private void Awake()
        {
            nextInterval = Random.Range(minInterval, maxInterval);
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || WorldMover.Instance == null || WorldMover.Instance.IsHeld)
            {
                return;
            }

            timer += Time.deltaTime;
            if (timer >= nextInterval)
            {
                timer = 0f;
                nextInterval = Random.Range(minInterval, maxInterval);
                Spawn();
            }

            for (int i = active.Count - 1; i >= 0; i--)
            {
                FloatingDebris debris = active[i];
                if (debris == null)
                {
                    active.RemoveAt(i);
                    continue;
                }
                Transform raft = RaftController.Instance != null ? RaftController.Instance.transform : null;
                Vector3 origin = raft != null ? raft.position : Vector3.zero;
                Vector3 delta = debris.transform.position - origin;
                float behind = raft != null ? Vector3.Dot(delta, raft.forward) : delta.z;
                if (behind < -despawnDistance)
                {
                    Recycle(debris);
                }
            }
        }

        private void Spawn()
        {
            if (debrisPrefabs.Count == 0)
            {
                return;
            }
            GameObject prefab = debrisPrefabs[Random.Range(0, debrisPrefabs.Count)];
            Transform raft = RaftController.Instance != null ? RaftController.Instance.transform : null;
            Vector3 origin = raft != null ? raft.position : Vector3.zero;
            Vector3 forward = raft != null ? raft.forward : Vector3.forward;
            Vector3 right = raft != null ? raft.right : Vector3.right;
            Vector3 position = origin + forward * spawnDistance + right * Random.Range(-lateralRange, lateralRange);
            position.y = 0.15f;
            GameObject instance;
            if (ObjectPooler.Instance != null)
            {
                instance = ObjectPooler.Instance.Spawn(prefab, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            }
            else
            {
                instance = Instantiate(prefab, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            }
            if (instance == null)
            {
                return;
            }

            FloatingDebris debris = instance.GetComponent<FloatingDebris>();
            if (debris == null)
            {
                debris = instance.AddComponent<FloatingDebris>();
            }
            debris.ResetDebris();
            debris.Caught += HandleCaught;
            active.Add(debris);
            WorldMover.Instance.Register(instance.transform);
        }

        private void HandleCaught(FloatingDebris debris)
        {
            Recycle(debris);
        }

        private void Recycle(FloatingDebris debris)
        {
            if (debris == null)
            {
                return;
            }
            debris.Caught -= HandleCaught;
            active.Remove(debris);
            if (WorldMover.Instance != null)
            {
                WorldMover.Instance.Unregister(debris.transform);
            }
            if (ObjectPooler.Instance != null)
            {
                ObjectPooler.Instance.Despawn(debris.gameObject);
            }
            else
            {
                Destroy(debris.gameObject);
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i] != null && WorldMover.Instance != null)
                {
                    WorldMover.Instance.Unregister(active[i].transform);
                }
            }
        }
    }
}
