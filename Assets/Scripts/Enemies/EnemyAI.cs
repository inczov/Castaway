using System.Collections.Generic;
using Castaway.Player;
using Castaway.Raft;
using UnityEngine;

namespace Castaway.Enemies
{
    /// <summary>
    /// Fog shadow: swims to the raft, breaks the nearest structure or attacks
    /// the player. Campfire light slows it down.
    /// </summary>
    public class EnemyAI : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 1.35f;
        [SerializeField] private float attackRange = 1.7f;
        [SerializeField] private float attackDamage = 9f;
        [SerializeField] private float attackCooldown = 1.6f;
        [SerializeField] private float waterLevel = 0.25f;

        private HealthComponent health;
        private EnemySpawner spawner;
        private RaftGridSystem raft;
        private Transform target;
        private HealthComponent targetStructure;
        private PlayerStats targetPlayer;
        private float attackTimer;
        private float retargetTimer;
        private float bobPhase;

        public void Initialize(EnemySpawner owner)
        {
            spawner = owner;
            health = GetComponent<HealthComponent>();
            if (health == null)
            {
                health = gameObject.AddComponent<HealthComponent>();
            }
            health.OnDied -= HandleDied;
            health.OnDied += HandleDied;
            raft = Object.FindFirstObjectByType<RaftGridSystem>();
            bobPhase = Random.Range(0f, 10f);
            retargetTimer = 0f;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                return;
            }

            if (health == null || !health.IsAlive)
            {
                return;
            }

            retargetTimer -= Time.deltaTime;
            if (retargetTimer <= 0f || target == null)
            {
                retargetTimer = 0.5f;
                PickTarget();
            }

            if (target == null)
            {
                return;
            }

            float slow = Campfire.IsInLight(transform.position) ? 0.35f : 1f;
            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;

            if (distance > attackRange)
            {
                Vector3 step = toTarget.normalized * moveSpeed * slow * Time.deltaTime;
                transform.position += step;
                if (step.sqrMagnitude > 0.0001f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(step), Time.deltaTime * 6f);
                }
            }
            else
            {
                attackTimer -= Time.deltaTime * slow;
                if (attackTimer <= 0f)
                {
                    attackTimer = attackCooldown;
                    Attack();
                }
            }

            float y = waterLevel + Mathf.Sin(Time.time * 1.6f + bobPhase) * 0.08f;
            transform.position = new Vector3(transform.position.x, y, transform.position.z);
        }

        private void PickTarget()
        {
            target = null;
            targetStructure = null;
            targetPlayer = null;

            float bestDistance = float.MaxValue;
            PlayerController playerController = PlayerController.Instance;
            bool playerOnRaft = playerController != null && playerController.IsAboardRaft;
            PlayerStats player = PlayerStats.Instance;
            if (playerOnRaft && player != null && !player.IsDead)
            {
                float distance = (player.transform.position - transform.position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    target = player.transform;
                    targetPlayer = player;
                }
            }

            if (raft != null)
            {
                List<RaftStructure> structures = raft.GetAllStructures();
                for (int i = 0; i < structures.Count; i++)
                {
                    RaftStructure structure = structures[i];
                    if (structure == null)
                    {
                        continue;
                    }
                    HealthComponent structureHealth = structure.GetComponent<HealthComponent>();
                    if (structureHealth == null || !structureHealth.IsAlive)
                    {
                        continue;
                    }
                    float distance = (structure.transform.position - transform.position).sqrMagnitude;
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        target = structure.transform;
                        targetStructure = structureHealth;
                        targetPlayer = null;
                    }
                }
            }

            if (target == null && player != null && !player.IsDead)
            {
                target = player.transform;
                targetPlayer = player;
            }
        }

        private void Attack()
        {
            if (targetPlayer != null && targetPlayer.gameObject != null)
            {
                targetPlayer.TakeDamage(attackDamage);
            }
            else if (targetStructure != null)
            {
                targetStructure.TakeDamage(attackDamage, gameObject);
            }
        }

        private void HandleDied(HealthComponent source, GameObject killer)
        {
            if (spawner != null)
            {
                spawner.NotifyDeath(this);
            }
            Destroy(gameObject, 0.5f);
        }

        public void Despawn()
        {
            if (spawner != null)
            {
                spawner.NotifyDeath(this);
            }
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnDied -= HandleDied;
            }
        }
    }
}
