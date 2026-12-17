using System;
using UnityEngine;

namespace AdaptiveDuelArena.Combat
{
    /// <summary>
    /// Shared HP component for both Player and Adaptive AI with events for HUD and game state.
    /// </summary>
    public class Health : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;

        public float MaxHealth => maxHealth;
        public float CurrentHealth { get; private set; }
        public bool IsDead => CurrentHealth <= 0f;
        public bool IsInvulnerable { get; set; }
        public float DamageTakenMultiplier { get; set; } = 1f;

        public event Action<float, float> OnHealthChanged;
        public event Action<float> OnDamaged;
        public event Action<float> OnHealed;
        public event Action OnDied;

        private void Awake()
        {
            CurrentHealth = maxHealth;
        }

        // Restores health (optionally scaling max HP for higher boss levels).
        public void ResetHealth(float newMaxHealth = -1f)
        {
            if (newMaxHealth > 0f)
            {
                maxHealth = newMaxHealth;
            }

            CurrentHealth = maxHealth;
            IsInvulnerable = false;
            DamageTakenMultiplier = 1f;
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;

            float previous = CurrentHealth;
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            float healed = CurrentHealth - previous;
            if (healed > 0f)
            {
                OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
                OnHealed?.Invoke(healed);
            }
        }

        public void TakeDamage(float amount, bool ignoreShield = false)
        {
            if (IsDead || IsInvulnerable || amount <= 0f) return;

            float finalDamage = ignoreShield ? amount : amount * Mathf.Clamp(DamageTakenMultiplier, 0.1f, 3f);
            CurrentHealth = Mathf.Max(0f, CurrentHealth - finalDamage);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            OnDamaged?.Invoke(finalDamage);

            if (CurrentHealth <= 0f)
            {
                OnDied?.Invoke();
            }
        }
    }
}
