using UnityEngine;

namespace Key._01.Scripts.Animal {
    public enum AnimalStateType {
        Wander,
        Flee,
        Attack
    }

    [RequireComponent(typeof(Rigidbody2D))]
    public class Animal : MonoBehaviour, IDamageable {
        [SerializeField] private AnimalDataSO data;
        [SerializeField, Min(0f)] private float attackRange = 0.8f;
        [SerializeField] private SpriteRenderer attackRangeIndicator;

        public AnimalStateType CurrentState { get; private set; }

        internal AnimalDataSO Data => data;
        internal float AttackRange => attackRange;
        internal Vector2 Position => _rb.position;

        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private int _currentHealth;
        private bool _isDead;

        private AnimalState _currentState;
        private AnimalWanderState _wanderState;
        private AnimalFleeState _fleeState;
        private AnimalAttackState _attackState;

        private void Awake() {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _sr = GetComponentInChildren<SpriteRenderer>();
            _sr.sprite = data.sprite;
            SetAttackRangeIndicatorSize();
            HideAttackRangeIndicator();

            _wanderState = new AnimalWanderState(this);
            _fleeState = new AnimalFleeState(this);
            _attackState = new AnimalAttackState(this);
        }

        private void OnEnable() {
            _currentHealth = Mathf.Max(1, data.maxHealth);
            _isDead = false;
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            _rb.simulated = true;

            GameManager.Instance.OnDayStart += EnterDayState;
            GameManager.Instance.OnNightStage1Start += EnterNightState;

            if (GameManager.Instance.IsNight)
                ChangeState(_attackState);
            else
                ChangeState(_wanderState);
        }

        private void OnDisable() {
            _currentState?.Exit();
            _currentState = null;

            if (GameManager.Instance != null) {
                GameManager.Instance.OnDayStart -= EnterDayState;
                GameManager.Instance.OnNightStage1Start -= EnterNightState;
            }
        }

        private void FixedUpdate() {
            if (!_isDead) _currentState?.FixedUpdate();
        }

        public void TakeDamage(int damage, Transform attacker) {
            if (_isDead || damage <= 0) return;

            _currentHealth = Mathf.Max(0, _currentHealth - damage);
            if (_currentHealth == 0) {
                Die();
                return;
            }

            if (GameManager.Instance.IsNight)
                ChangeState(_attackState, attacker);
            else
                ChangeState(_fleeState, attacker);
        }

        public void TakeDamage(int damage) {
            TakeDamage(damage, null);
        }

        internal void ChangeToWander() {
            ChangeState(_wanderState);
        }

        internal Player.Player FindPlayer() {
            return FindFirstObjectByType<Player.Player>();
        }

        internal void Move(Vector2 direction, float speed) {
            if (direction.sqrMagnitude <= 0.001f) return;

            direction.Normalize();
            SetFacingDirection(direction);
            _rb.MovePosition(_rb.position + direction * (speed * Time.fixedDeltaTime));
        }

        internal void MoveTowards(Vector2 target, float speed) {
            Vector2 direction = target - _rb.position;
            if (direction.sqrMagnitude <= 0.001f) return;

            SetFacingDirection(direction);
            _rb.MovePosition(Vector2.MoveTowards(_rb.position, target, speed * Time.fixedDeltaTime));
        }

        internal void StopMoving() {
            _rb.linearVelocity = Vector2.zero;
        }

        internal void ShowAttackRangeIndicator() {
            SetAttackRangeIndicatorSize();
            attackRangeIndicator.enabled = true;
        }

        internal void HideAttackRangeIndicator() {
            attackRangeIndicator.enabled = false;
        }

        private void ChangeState(AnimalState nextState, Transform target = null) {
            _currentState?.Exit();
            _currentState = nextState;
            CurrentState = nextState.StateType;
            _currentState.Enter(target);
        }

        private void EnterDayState() {
            ChangeState(_wanderState);
        }

        private void EnterNightState() {
            ChangeState(_attackState);
        }

        private void SetFacingDirection(Vector2 direction) {
            if (Mathf.Abs(direction.x) > 0.01f)
                transform.rotation = Quaternion.Euler(0f, direction.x < 0f ? 180f : 0f, 0f);
        }

        private void SetAttackRangeIndicatorSize() {
            Vector3 lossyScale = transform.lossyScale;
            float diameter = attackRange * 2f;
            attackRangeIndicator.transform.localScale = new Vector3(
                diameter / Mathf.Abs(lossyScale.x),
                diameter / Mathf.Abs(lossyScale.y),
                1f
            );
        }

        private void OnDrawGizmosSelected() {
            if (data == null) return;

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, data.detectionRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }

        private void Die() {
            _currentState?.Exit();
            _isDead = true;
            _rb.linearVelocity = Vector2.zero;
            _rb.simulated = false;

            if (data.dropItem != null && data.dropItem.prefab != null) {
                for (int i = 0; i < data.dropCount; i++) {
                    Vector2 offset = Random.insideUnitCircle * 0.3f;
                    PoolManager.Instance.Spawn(data.dropItem.prefab, transform.position + (Vector3)offset);
                }
            }

            PoolManager.Instance.Return(gameObject);
        }
    }
}
