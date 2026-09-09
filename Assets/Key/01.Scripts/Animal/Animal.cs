using Key._01.Scripts.Item;
using UnityEngine;

namespace Key._01.Scripts.Animal {
    [RequireComponent(typeof(Rigidbody2D))]
    public class Animal : MonoBehaviour, IDamageable {
        [SerializeField, Min(0f)] private float moveSpeed = 2f;
        [SerializeField, Min(0f)] private float moveDistance = 5f;
        [SerializeField, Min(1)] private int maxHealth = 10;
        [SerializeField, Min(0f)] private float fleeSpeed = 6f;
        [SerializeField, Min(0.1f)] private float fleeDuration = 3f;
        [SerializeField, Min(0.1f)] private float wanderInterval = 2f;
        [SerializeField] private Transform player;
        [SerializeField] private ItemSO dropItem;
        [SerializeField, Min(1)] private int dropCount = 1;

        private Rigidbody2D _rb;
        private int _currentHealth;
        private Vector2 _wanderCenter;
        private Vector2 _wanderTarget;
        private Vector2 _fleeDirection;
        private float _wanderTimer;
        private float _fleeTimer;
        private bool _isDead;

        private void Awake() {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _currentHealth = Mathf.Max(1, maxHealth);
            _wanderCenter = _rb.position;
            ChooseWanderTarget();
        }

        private void FixedUpdate() {
            if (_isDead) return;

            if (_fleeTimer > 0f) {
                _fleeTimer -= Time.fixedDeltaTime;
                if (player != null) {
                    Vector2 away = _rb.position - (Vector2)player.position;
                    if (away.sqrMagnitude > 0.001f)
                        _fleeDirection = away.normalized;
                }

                _rb.MovePosition(_rb.position + _fleeDirection *
                    (Mathf.Max(fleeSpeed, moveSpeed + 0.1f) * Time.fixedDeltaTime));
                if (_fleeTimer <= 0f) {
                    // Resume wandering here instead of returning toward the attacker.
                    _wanderCenter = _rb.position;
                    ChooseWanderTarget();
                }
                return;
            }

            _wanderTimer -= Time.fixedDeltaTime;
            if (_wanderTimer <= 0f) ChooseWanderTarget();
            _rb.MovePosition(Vector2.MoveTowards(_rb.position, _wanderTarget,
                moveSpeed * Time.fixedDeltaTime));
        }

        private void ChooseWanderTarget() {
            _wanderTarget = _wanderCenter + Random.insideUnitCircle * moveDistance;
            _wanderTimer = Mathf.Max(0.1f, wanderInterval);
        }

        public void TakeDamage(int damage) {
            TakeDamage(damage, null);
        }

        // Pass the attacker when available so fleeing also works with multiple players.
        public void TakeDamage(int damage, Transform attacker) {
            if (_isDead || damage <= 0) return;

            _currentHealth = Mathf.Max(0, _currentHealth - damage);
            if (_currentHealth == 0) {
                Die();
                return;
            }

            if (attacker != null) player = attacker;
            if (player == null) {
                var target = FindFirstObjectByType<Key._01.Scripts.Player.Player>();
                if (target != null) player = target.transform;
            }

            Vector2 away = player != null
                ? _rb.position - (Vector2)player.position
                : Random.insideUnitCircle;
            _fleeDirection = away.sqrMagnitude > 0.001f ? away.normalized : Vector2.right;
            _fleeTimer = Mathf.Max(0.1f, fleeDuration);
        }

        private void Die() {
            // Destroy is deferred, so reject further hits before spawning drops.
            _isDead = true;
            _rb.linearVelocity = Vector2.zero;
            _rb.simulated = false;
            if (dropItem != null && dropItem.prefab != null) {
                for (int i = 0; i < dropCount; i++) {
                    Vector2 offset = Random.insideUnitCircle * 0.3f;
                    Instantiate(dropItem.prefab, transform.position + (Vector3)offset,
                        Quaternion.identity);
                }
            }
            Destroy(gameObject);
        }
    }
}
