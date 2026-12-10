using System.Collections.Generic;
using Castaway.Core;
using Castaway.Raft;
using UnityEngine;

namespace Castaway.World
{
    /// <summary>
    /// Spawns a procedural island every 45-60 seconds ahead of the raft and
    /// recycles it once it drifts behind. World movement is paused while the
    /// player explores an island, so excursions stay fair.
    /// </summary>
    public class IslandSpawner : MonoBehaviour
    {
        public static IslandSpawner Instance { get; private set; }

        [Header("Prefab")]
        [SerializeField] private GameObject islandPrefab;

        [Header("Timing")]
        [SerializeField] private float minInterval = 32f;
        [SerializeField] private float maxInterval = 46f;
        [SerializeField] private float firstIslandDelay = 0f;

        [Header("Placement")]
        [SerializeField] private float spawnDistance = 64f;
        [SerializeField] private float despawnDistance = 40f;
        [SerializeField] private float lateralRange = 14f;
        [SerializeField] private int maxActive = 4;

        private readonly List<ProceduralIsland> activeIslands = new List<ProceduralIsland>();
        private float timer;
        private float nextInterval;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            // firstIslandDelay == 0 means "no extra delay": do not let the
            // first Update fire a random island on top of the two hand-placed
            // starting landmasses.
            nextInterval = firstIslandDelay > 0f ? firstIslandDelay : Random.Range(minInterval, maxInterval);
        }

        private void Start()
        {
            // A large island grows ahead-right of the raft and a hazy second
            // silhouette sits further out to the left, so the first frame has
            // depth instead of an empty horizon. Fixed seeds keep the opening
            // composition identical from run to run.
            SpawnAt(new Vector3(26f, 0f, 32f), 20261208, 24f);
            SpawnAt(new Vector3(27f, 0f, 131f), 7717, 208f);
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
                TrySpawn();
            }

            DespawnPassedIslands();
        }

        private void TrySpawn()
        {
            if (activeIslands.Count >= maxActive || islandPrefab == null)
            {
                return;
            }

            Transform raft = RaftController.Instance != null ? RaftController.Instance.transform : null;
            Vector3 origin = raft != null ? raft.position : Vector3.zero;
            Vector3 forward = raft != null ? raft.forward : Vector3.forward;
            Vector3 right = raft != null ? raft.right : Vector3.right;
            Vector3 position = origin + forward * spawnDistance + right * Random.Range(-lateralRange, lateralRange);
            position.y = 0f;
            SpawnAt(position);
        }

        private void SpawnAt(Vector3 position)
        {
            SpawnAt(position, Random.Range(1, int.MaxValue), Random.Range(0f, 360f));
        }

        private void SpawnAt(Vector3 position, int seed, float yaw)
        {
            if (activeIslands.Count >= maxActive || islandPrefab == null)
            {
                return;
            }

            GameObject instance = Instantiate(islandPrefab, position, Quaternion.Euler(0f, yaw, 0f));
            ProceduralIsland island = instance.GetComponent<ProceduralIsland>();
            if (island == null)
            {
                Destroy(instance);
                return;
            }
            island.Generate(seed);
            activeIslands.Add(island);
            if (WorldMover.Instance != null)
            {
                WorldMover.Instance.Register(island.transform);
            }
        }

        private void DespawnPassedIslands()
        {
            for (int i = activeIslands.Count - 1; i >= 0; i--)
            {
                ProceduralIsland island = activeIslands[i];
                if (island == null)
                {
                    activeIslands.RemoveAt(i);
                    continue;
                }
                Transform raft = RaftController.Instance != null ? RaftController.Instance.transform : null;
                Vector3 origin = raft != null ? raft.position : Vector3.zero;
                Vector3 delta = island.transform.position - origin;
                float behind = raft != null ? Vector3.Dot(delta, raft.forward) : delta.z;
                if (!island.Explored && behind < -despawnDistance)
                {
                    if (WorldMover.Instance != null)
                    {
                        WorldMover.Instance.Unregister(island.transform);
                    }
                    activeIslands.RemoveAt(i);
                    Destroy(island.gameObject);
                }
            }
        }

        public ProceduralIsland FindNearestIsland(Vector3 position, float maxDistance)
        {
            ProceduralIsland best = null;
            float bestDistance = maxDistance * maxDistance;
            for (int i = 0; i < activeIslands.Count; i++)
            {
                ProceduralIsland island = activeIslands[i];
                if (island == null)
                {
                    continue;
                }
                Vector3 delta = island.transform.position - position;
                delta.y = 0f;
                float distance = delta.sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = island;
                }
            }
            return best;
        }

        /// <summary>
        /// Marks held islands as driftable again after a respawn or death, so
        /// they despawn normally once behind the raft.
        /// </summary>
        public void ReleaseExploredIslands()
        {
            for (int i = 0; i < activeIslands.Count; i++)
            {
                if (activeIslands[i] != null)
                {
                    activeIslands[i].SetExplored(false);
                }
            }
        }

        private void OnDestroy()
        {
            if (WorldMover.Instance != null)
            {
                for (int i = 0; i < activeIslands.Count; i++)
                {
                    if (activeIslands[i] != null)
                    {
                        WorldMover.Instance.Unregister(activeIslands[i].transform);
                    }
                }
            }
        }
    }
}
