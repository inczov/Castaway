using System;
using UnityEngine;

namespace Castaway.Enemies
{
    /// <summary>
    /// Reusable health container for enemies, raft structures and resources.
    /// </summary>
    public class HealthComponent : MonoBehaviour, Castaway.Core.IDamageable
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private bool destroyOnDeath;
        [SerializeField] private float destroyDelay = 0.1f;

        public event Action<HealthComponent> OnHealthChanged;
        public event Action<HealthComponent, GameObject> OnDied;

        public float MaxHealth
        {
            get { return maxHealth; }
        }

        public float CurrentHealth { get; private set; }

        public float Normalized
        {
            get { return maxHealth <= 0f ? 0f : Mathf.Clamp01(CurrentHealth / maxHealth); }
        }

        public bool IsAlive
        {
            get { return CurrentHealth > 0f; }
        }

        private void Awake()
        {
            if (CurrentHealth <= 0f)
            {
                CurrentHealth = maxHealth;
            }
        }

        public void Initialize(float newMaxHealth)
        {
            maxHealth = Mathf.Max(1f, newMaxHealth);
            CurrentHealth = maxHealth;
            OnHealthChanged?.Invoke(this);
        }

        public void TakeDamage(float amount, GameObject source)
        {
            if (!IsAlive || amount <= 0f)
            {
                return;
            }

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            OnHealthChanged?.Invoke(this);

            if (CurrentHealth <= 0f)
            {
                OnDied?.Invoke(this, source);
                if (destroyOnDeath)
                {
                    Destroy(gameObject, destroyDelay);
                }
            }
        }

        public void Heal(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            OnHealthChanged?.Invoke(this);
        }

        public void SetCurrentHealth(float value)
        {
            CurrentHealth = Mathf.Clamp(value, 0f, maxHealth);
            OnHealthChanged?.Invoke(this);
        }

        public void ResetHealth()
        {
            CurrentHealth = maxHealth;
            OnHealthChanged?.Invoke(this);
        }
    }
}
