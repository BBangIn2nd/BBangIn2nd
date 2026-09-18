using Key._01.Scripts.Animal;
using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.Plant {
    public enum PlantStateType {
        Passive,
        Attack
    }

    public class Plant : MonoBehaviour, IDamageable {
        [SerializeField] private PlantDataSO data;

        public PlantStateType CurrentState { get; private set; }

        internal PlantDataSO Data => data;
        internal Vector2 Position => transform.position;

        private SpriteRenderer _sr;
        private int _currentHealth;
        private bool _isDead;

        private PlantState _currentState;
        private PlantPassiveState _passiveState;
        private PlantAttackState _attackState;

        private void Awake() {
            _sr = GetComponentInChildren<SpriteRenderer>();
            _sr.sprite = data.sprite;

            _passiveState = new PlantPassiveState(this);
            _attackState = new PlantAttackState(this);
        }

        private void OnEnable() {
            _currentHealth = Mathf.Max(1, data.maxHealth);
            _isDead = false;

            GameManager.Instance.OnDayStart += EnterPassiveState;
            GameManager.Instance.OnNightStage2Start += EnterAttackState;

            if (GameManager.Instance.CurrentGameState == GameState.NightStage2
                || GameManager.Instance.CurrentGameState == GameState.NightStage3)
                ChangeState(_attackState);
            else
                ChangeState(_passiveState);
        }

        private void OnDisable() {
            _currentState?.Exit();
            _currentState = null;

            if (GameManager.Instance != null) {
                GameManager.Instance.OnDayStart -= EnterPassiveState;
                GameManager.Instance.OnNightStage2Start -= EnterAttackState;
            }
        }

        private void FixedUpdate() {
            if (!_isDead) _currentState?.FixedUpdate();
        }

        public void TakeDamage(int damage) {
            if (_isDead || damage <= 0) return;

            _currentHealth = Mathf.Max(0, _currentHealth - damage);
            if (_currentHealth == 0) Die();
        }

        internal Player.Player FindPlayer() {
            return FindFirstObjectByType<Player.Player>();
        }

        private void ChangeState(PlantState nextState) {
            _currentState?.Exit();
            _currentState = nextState;
            CurrentState = nextState.StateType;
            _currentState.Enter();
        }

        private void EnterPassiveState() {
            ChangeState(_passiveState);
        }

        private void EnterAttackState() {
            ChangeState(_attackState);
        }

        private void OnDrawGizmosSelected() {
            if (data == null) return;

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, data.attackRange);
        }

        private void Die() {
            _currentState?.Exit();
            _isDead = true;
            PoolManager.Instance.Return(gameObject);
        }
    }
}
