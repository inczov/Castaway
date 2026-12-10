using System.Collections.Generic;
using Castaway.Core;
using UnityEngine;

namespace Castaway.Enemies
{
    /// <summary>
    /// Night-time spawner. The fog shadows appear around the raft at night and
    /// dissolve at dawn. Difficulty grows with the day counter.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [Header("Prefab")]
        [SerializeField] private GameObject enemyPrefab;

        [Header("Waves")]
        [SerializeField] private int baseMaxAlive = 3;
        [SerializeField] private int maxAlivePerDay = 1;
        [SerializeField] private float spawnInterval = 7f;
        [SerializeField] private float minSpawnRadius = 18f;
        [SerializeField] private float maxSpawnRadius = 24f;

        private readonly List<EnemyAI> alive = new List<EnemyAI>();
        private DayNightCycle dayNight;
        private float timer;
        private bool spawning;

        private void Awake()
        {
            dayNight = Object.FindFirstObjectByType<DayNightCycle>();
        }

        private void Start()
        {
            if (dayNight != null)
            {
                dayNight.OnNightStarted += HandleNight;
                dayNight.OnDayStarted += HandleDay;
                if (dayNight.IsNight)
                {
                    HandleNight();
                }
            }
        }

        private void OnDestroy()
        {
            if (dayNight != null)
            {
                dayNight.OnNightStarted -= HandleNight;
                dayNight.OnDayStarted -= HandleDay;
            }
        }

        private void HandleNight()
        {
            spawning = true;
            timer = 1f;
        }

        private void HandleDay()
        {
            spawning = false;
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                if (alive[i] != null)
                {
                    alive[i].Despawn();
                }
            }
            alive.Clear();
        }

        private void Update()
        {
            if (!spawning || enemyPrefab == null || Time.timeScale <= 0f)
            {
                return;
            }

            timer -= Time.deltaTime;
            if (timer > 0f)
            {
                return;
            }
            timer = spawnInterval;

            int day = dayNight != null ? dayNight.DayCount : 1;
            int maxAlive = baseMaxAlive + (day - 1) * maxAlivePerDay;
            if (alive.Count >= maxAlive)
            {
                return;
            }

            Spawn();
        }

        private void Spawn()
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float radius = Random.Range(minSpawnRadius, maxSpawnRadius);
            // The raft sails through a fixed world, so the ring has to follow
            // it; a ring around the world origin would be left far behind.
            Vector3 center = Vector3.zero;
            Castaway.Raft.RaftController raftController = Castaway.Raft.RaftController.Instance;
            if (raftController != null)
            {
                center = raftController.transform.position;
            }
            Vector3 position = new Vector3(center.x + Mathf.Cos(angle) * radius, 0.25f, center.z + Mathf.Sin(angle) * radius);
            GameObject instance;
            if (ObjectPooler.Instance != null)
            {
                instance = ObjectPooler.Instance.Spawn(enemyPrefab, position, Quaternion.identity);
            }
            else
            {
                instance = Instantiate(enemyPrefab, position, Quaternion.identity);
            }
            if (instance == null)
            {
                return;
            }
            EnemyAI enemy = instance.GetComponent<EnemyAI>();
            if (enemy == null)
            {
                enemy = instance.AddComponent<EnemyAI>();
            }
            enemy.Initialize(this);
            alive.Add(enemy);
        }

        public void NotifyDeath(EnemyAI enemy)
        {
            alive.Remove(enemy);
        }
    }
}
