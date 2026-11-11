using Key._01.Scripts.Animal;
using UnityEngine;

namespace Key._01.Scripts.Plant {
    public enum PlantStateType {
        Passive,
        Attack
    }

    public class Plant : MonoBehaviour, IDamageable {
        [SerializeField] private PlantDataSO data;
        [SerializeField, Min(0f)] private float attackRange = 3f;
        [SerializeField] private SpriteRenderer attackRangeIndicator;

        public PlantStateType CurrentState { get; private set; }

        internal PlantDataSO Data => data;
        internal float AttackRange => attackRange;
        internal Vector2 Position => transform.position;

        private SpriteRenderer _sr;
        private int _currentHealth;
        private bool _isDead;

        private PlantState _currentState;
        private PlantPassiveState _passiveState;
        private PlantAttackState _attackState;

        private void Awake() {
            _sr = GetComponentInChildren<SpriteRenderer>();
            if (_sr != null && data != null) _sr.sprite = data.sprite;
            SetAttackRangeIndicatorSize();
            HideAttackRangeIndicator();

            _passiveState = new PlantPassiveState(this);
            _attackState = new PlantAttackState(this);
        }

        private void OnEnable() {
            if (data == null) {
                Debug.LogError($"{name}: PlantDataSO를 연결해 주세요.", this);
                enabled = false;
                return;
            }
            _currentHealth = Mathf.Max(1, data.maxHealth);
            _isDead = false;

            if (GameManager.Instance != null) {
                GameManager.Instance.OnDayStart += EnterPassiveState;
                GameManager.Instance.OnNightStage2Start += EnterAttackState;
            }

            if (GameManager.Instance != null && (GameManager.Instance.CurrentGameState == GameState.NightStage2
                || GameManager.Instance.CurrentGameState == GameState.NightStage3))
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

        internal void ShowAttackRangeIndicator() {
            if (attackRangeIndicator == null) return;
            SetAttackRangeIndicatorSize();
            attackRangeIndicator.enabled = true;
        }

        internal void HideAttackRangeIndicator() {
            if (attackRangeIndicator != null) attackRangeIndicator.enabled = false;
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

        private void SetAttackRangeIndicatorSize() {
            if (attackRangeIndicator == null) return;
            Vector3 lossyScale = transform.lossyScale;
            float diameter = attackRange * 2f;
            attackRangeIndicator.transform.localScale = new Vector3(
                diameter / Mathf.Max(0.0001f, Mathf.Abs(lossyScale.x)),
                diameter / Mathf.Max(0.0001f, Mathf.Abs(lossyScale.y)),
                1f
            );
        }

        private void OnDrawGizmosSelected() {
            if (data == null) return;

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }

        private void Die() {
            _currentState?.Exit();
            _isDead = true;
            if (PoolManager.Instance != null) PoolManager.Instance.Return(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
