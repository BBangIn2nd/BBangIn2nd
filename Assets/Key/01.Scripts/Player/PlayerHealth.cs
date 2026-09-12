using System;
using Key._01.Scripts.Animal;
using UnityEngine;

namespace Key._01.Scripts.Player {
    public class PlayerHealth : MonoBehaviour, IDamageable {
        [SerializeField, Min(1)] private int maxHealth = 100;

        public int MaxHealth => maxHealth;
        public int CurrentHealth { get; private set; }
        public bool IsDead => CurrentHealth <= 0;

        public Action<int, int> OnHealthChanged;
        public Action OnDead;

        private void Awake() {
            ResetHealth();
        }

        public void TakeDamage(int damage) {
            if (damage <= 0 || IsDead) return;

            CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            if (IsDead) OnDead?.Invoke();
        }

        public void Heal(int amount) {
            if (amount <= 0 || IsDead) return;

            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void ResetHealth() {
            CurrentHealth = maxHealth;
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }
    }
}
