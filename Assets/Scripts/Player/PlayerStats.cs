using System;
using UnityEngine;

namespace Castaway.Player
{
    /// <summary>
    /// Health, hunger and stamina. Hunger falls over time, stamina powers
    /// sprinting and attacks, and starvation drains health.
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        public static PlayerStats Instance { get; private set; }

        [Header("Health")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float health = 100f;

        [Header("Hunger")]
        [SerializeField] private float maxHunger = 100f;
        [SerializeField] private float hunger = 100f;
        [SerializeField] private float hungerDrainPerSecond = 0.45f;
        [SerializeField] private float starvationDamagePerSecond = 2f;

        [Header("Stamina")]
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float stamina = 100f;
        [SerializeField] private float staminaRegenPerSecond = 14f;
        [SerializeField] private float staminaRegenDelay = 0.9f;

        private float regenCooldown;

        public event Action OnStatsChanged;
        public event Action OnDied;

        public bool IsDead { get; private set; }

        public float Health { get { return health; } }
        public float MaxHealth { get { return maxHealth; } }
        public float Hunger { get { return hunger; } }
        public float MaxHunger { get { return maxHunger; } }
        public float Stamina { get { return stamina; } }
        public float MaxStamina { get { return maxStamina; } }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Update()
        {
            if (IsDead || Time.timeScale <= 0f)
            {
                return;
            }

            float delta = Time.deltaTime;
            hunger = Mathf.Max(0f, hunger - hungerDrainPerSecond * delta);

            if (hunger <= 0f)
            {
                health = Mathf.Max(0f, health - starvationDamagePerSecond * delta);
                if (health <= 0f)
                {
                    Die();
                    return;
                }
            }
            else if (hunger > maxHunger * 0.6f && health < maxHealth)
            {
                health = Mathf.Min(maxHealth, health + 0.8f * delta);
            }

            regenCooldown = Mathf.Max(0f, regenCooldown - delta);
            if (regenCooldown <= 0f)
            {
                stamina = Mathf.Min(maxStamina, stamina + staminaRegenPerSecond * delta);
            }
            OnStatsChanged?.Invoke();
        }

        public bool HasStamina(float amount)
        {
            return stamina >= amount;
        }

        public bool ConsumeStamina(float amount)
        {
            if (amount <= 0f)
            {
                return true;
            }
            if (stamina < amount)
            {
                return false;
            }
            stamina -= amount;
            regenCooldown = staminaRegenDelay;
            OnStatsChanged?.Invoke();
            return true;
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f)
            {
                return;
            }
            health = Mathf.Max(0f, health - amount);
            OnStatsChanged?.Invoke();
            if (health <= 0f)
            {
                Die();
            }
        }

        public void Heal(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }
            health = Mathf.Min(maxHealth, health + amount);
            OnStatsChanged?.Invoke();
        }

        public void RestoreHunger(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }
            hunger = Mathf.Min(maxHunger, hunger + amount);
            OnStatsChanged?.Invoke();
        }

        public void RestoreStamina(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }
            stamina = Mathf.Min(maxStamina, stamina + amount);
            OnStatsChanged?.Invoke();
        }

        private void Die()
        {
            if (IsDead)
            {
                return;
            }
            IsDead = true;
            health = 0f;
            OnStatsChanged?.Invoke();
            OnDied?.Invoke();
        }

        public void ResetAfterRespawn()
        {
            IsDead = false;
            health = maxHealth * 0.6f;
            hunger = Mathf.Max(40f, maxHunger * 0.5f);
            stamina = maxStamina;
            OnStatsChanged?.Invoke();
        }

        public void ApplySaveData(float savedHealth, float savedHunger, float savedStamina)
        {
            IsDead = false;
            health = Mathf.Clamp(savedHealth, 1f, maxHealth);
            hunger = Mathf.Clamp(savedHunger, 1f, maxHunger);
            stamina = Mathf.Clamp(savedStamina, 0f, maxStamina);
            OnStatsChanged?.Invoke();
        }
    }
}
