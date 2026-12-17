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

        public event Action<float, float> OnHealthChanged;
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
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || IsInvulnerable || amount <= 0f) return;

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

            if (CurrentHealth <= 0f)
            {
                OnDied?.Invoke();
            }
        }
    }
}
