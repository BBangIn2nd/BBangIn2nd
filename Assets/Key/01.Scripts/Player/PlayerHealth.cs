using System;
using System.Collections;
using Key._01.Scripts.Animal;
using UnityEngine;

namespace Key._01.Scripts.Player {
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerHealth : MonoBehaviour, IDamageable {
        [SerializeField] private int maxHealth = 100;
        [SerializeField] private float invincibilityDuration = 1f;
        [SerializeField] private float knockbackForce = 6f;
        [SerializeField] private float knockbackDuration = 0.2f;

        public int MaxHealth => maxHealth;
        public int CurrentHealth { get; private set; }
        public bool IsDead => CurrentHealth <= 0;
        public bool IsInvincible { get; private set; }

        public Action<int, int> OnHealthChanged;
        public Action OnDead;

        private PlayerMovement _playerMovement;
        private Coroutine _invincibilityCoroutine;

        private void Awake() {
            _playerMovement = GetComponent<PlayerMovement>();
            ResetHealth();
        }

        public void TakeDamage(int damage) {
            TakeDamage(damage, transform.position);
        }

        public void TakeDamage(int damage, Vector2 damageSourcePosition) {
            if (damage <= 0 || IsDead || IsInvincible) return;

            CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
            StartInvincibility();
            Vector2 knockbackDirection = (Vector2)transform.position - damageSourcePosition;
            _playerMovement.ApplyKnockback(knockbackDirection, knockbackForce, knockbackDuration);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            if (IsDead) 
                Die();
        }

        public void Heal(int amount) {
            if (amount <= 0 || IsDead) return;

            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void ResetHealth() {
            StopInvincibility();
            _playerMovement.StopKnockback();
            CurrentHealth = maxHealth;
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        private void StartInvincibility() {
            if (invincibilityDuration <= 0f) return;

            IsInvincible = true;
            _invincibilityCoroutine = StartCoroutine(InvincibilityCoroutine());
        }

        private IEnumerator InvincibilityCoroutine() {
            yield return new WaitForSeconds(invincibilityDuration);
            IsInvincible = false;
            _invincibilityCoroutine = null;
        }

        private void StopInvincibility() {
            if (_invincibilityCoroutine != null) StopCoroutine(_invincibilityCoroutine);
            _invincibilityCoroutine = null;
            IsInvincible = false;
        }

        private void OnDisable() {
            StopInvincibility();
            _playerMovement.StopKnockback();
        }
        
        private void  OnEnable() {
            StartInvincibility();
        }

        private void Die() {
            StopInvincibility();
            _playerMovement.StopKnockback();
            OnDead?.Invoke();
        }
    }
}
